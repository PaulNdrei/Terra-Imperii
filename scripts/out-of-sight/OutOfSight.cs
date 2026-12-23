// Runs a program on a desktop of Windows that nobody sees, so its windows never cover the work of the person and never
// take the keyboard. The graphics card still draws everything. Use: OutOfSight.exe <program> [arguments]
// The program gives way to the programs of the person. Only a measure of the speed gets the normal share of the computer.
// The program ends when this one ends. TERRA_SHOW=1 shows the windows as usual.
// `bun run setup` builds it with the compiler of .NET Framework, which knows only C# 5.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

static class OutOfSight
{
    const string DesktopName = "TerraAgents";
    const uint Suspended = 0x4, NormalPriority = 0x20, BelowNormalPriority = 0x4000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct StartupInfo
    {
        public int Size; public string Reserved, Desktop, Title;
        public int X, Y, Width, Height, Columns, Rows, Fill, Flags; public short Show, More; public IntPtr MoreData, In, Out, Err;
    }
    [StructLayout(LayoutKind.Sequential)] struct ProcessInfo { public IntPtr Process, Thread; public int ProcessId, ThreadId; }
    [StructLayout(LayoutKind.Sequential)]
    struct JobLimits
    {
        public long A, B; public int Flags; public UIntPtr C, D; public int E; public UIntPtr F; public int G, H;
        public ulong I1, I2, I3, I4, I5, I6; public UIntPtr J, K, L, M;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcessW(string program, StringBuilder line, IntPtr a, IntPtr b, bool inherit, uint flags, IntPtr environment, string folder, ref StartupInfo start, out ProcessInfo made);
    [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int which);
    [DllImport("kernel32.dll")] static extern bool SetHandleInformation(IntPtr handle, int mask, int flags);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, uint time);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr process, out int code);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObjectW(IntPtr security, string name);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr job, int kind, ref JobLimits limits, int size);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    [DllImport("kernel32.dll")] static extern uint ResumeThread(IntPtr thread);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetCommandLineW();

    static int Main(string[] words)
    {
        if (words.Length == 0)
        {
            Console.Error.WriteLine("Use: OutOfSight.exe <program> [arguments]");
            return 2;
        }
        // The words of Windows as they are, so that no quote gets lost.
        string line = AfterFirst(Marshal.PtrToStringUni(GetCommandLineW()));
        var start = new StartupInfo { Flags = 0x100, In = GetStdHandle(-10), Out = GetStdHandle(-11), Err = GetStdHandle(-12) };
        start.Size = Marshal.SizeOf(typeof(StartupInfo));
        if (Environment.GetEnvironmentVariable("TERRA_SHOW") != "1")
        {
            if (CreateDesktopW(DesktopName, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero) == IntPtr.Zero)
            {
                // Never fall back to the screen of the person.
                Console.Error.WriteLine("ERROR: Windows made no hidden desktop: " + Marshal.GetLastWin32Error());
                return 3;
            }
            start.Desktop = "WinSta0\\" + DesktopName;
        }
        foreach (var handle in new[] { start.In, start.Out, start.Err }) SetHandleInformation(handle, 1, 1);

        // The program ends together with this one, also when a time limit stops this one.
        var job = CreateJobObjectW(IntPtr.Zero, null);
        var limits = new JobLimits { Flags = 0x2000 };
        SetInformationJobObject(job, 9, ref limits, Marshal.SizeOf(typeof(JobLimits)));
        bool isMeasure = Array.Exists(words, word => word.StartsWith("--measure=") || word.StartsWith("--benchmark="));
        uint flags = Suspended | (isMeasure ? NormalPriority : BelowNormalPriority);
        ProcessInfo made;
        if (!CreateProcessW(null, new StringBuilder(line), IntPtr.Zero, IntPtr.Zero, true, flags, IntPtr.Zero, null, ref start, out made))
        {
            Console.Error.WriteLine("ERROR: cannot start: " + line + " (" + Marshal.GetLastWin32Error() + ")");
            return 4;
        }
        if (!AssignProcessToJobObject(job, made.Process)) Console.Error.WriteLine("WARNING: no job: " + Marshal.GetLastWin32Error());
        ResumeThread(made.Thread);
        WaitForSingleObject(made.Process, 0xFFFFFFFF);
        int code;
        GetExitCodeProcess(made.Process, out code);
        return code;
    }

    // The command line with no first word, with all its quotes as they were.
    static string AfterFirst(string line)
    {
        int i = 0;
        if (line.StartsWith("\"")) { i = line.IndexOf('"', 1) + 1; }
        else { while (i < line.Length && line[i] != ' ') i++; }
        return line.Substring(i).TrimStart();
    }
}
