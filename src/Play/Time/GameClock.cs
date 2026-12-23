using System.Collections.Concurrent;
using System.Diagnostics;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Play.Time;

/// <summary>
/// Runs the rules at a steady speed beside the picture. The rules have their own world and their own thread. After each
/// tick, the picture gets a copy. It shows the time between the last two copies, so people move smoothly.
/// </summary>
public sealed class GameClock : IDisposable
{
    /// <summary>The ticks of a second at each speed, as a multiple of the normal one.</summary>
    public static readonly IReadOnlyList<int> Speeds = [1, 2, 4];

    // The picture stays this far behind the rules, in ticks. It hides a tick that comes a little late.
    private const double Behind = 1.2;
    private const double MostSecondsLate = 0.5;
    private const int MostTimes = 2_000;

    private readonly World _rules;
    private readonly bool _hasThread;
    private readonly ConcurrentQueue<Order> _orders = new();
    private readonly ConcurrentQueue<World> _copies = new();
    private readonly ConcurrentQueue<double> _times = new();
    private readonly AutoResetEvent _call = new(false);
    private readonly Thread? _thread;
    private volatile bool _closing;
    private volatile bool _paused;
    private volatile int _speed = 1;
    private volatile Exception? _failure;
    private long _newest;
    private double _shownAt;
    private double _waiting;

    /// <param name="shown">The world of the picture. The clock changes it only in <see cref="Update"/>.</param>
    /// <param name="systems">The rules.</param>
    /// <param name="hasThread">False runs the ticks inside <see cref="Update"/>, for a video or a test.</param>
    /// <param name="speed">The first speed. With 0, the game starts paused, and not one tick runs.</param>
    public GameClock(World shown, IReadOnlyList<ISystem> systems, bool hasThread = true, int speed = 1)
    {
        (_speed, _paused) = (Math.Max(1, speed), speed == 0);
        (Shown, Before, _hasThread) = (shown, shown.Copy([]), hasThread);
        _rules = shown.Copy(systems);
        _newest = shown.Now;
        _shownAt = shown.Now;
        if (hasThread)
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "Rules" };
            _thread.Start();
        }
    }

    /// <summary>The state that the picture moves to.</summary>
    public World Shown { get; }

    /// <summary>The state one tick earlier.</summary>
    public World Before { get; private set; }

    /// <summary>The place of the picture between the two states, from 0 to 1.</summary>
    public float Blend =>
        Shown.Now == Before.Now ? 1 : (float)Math.Clamp((_shownAt - Before.Now) / (Shown.Now - Before.Now), 0, 1);

    /// <summary>The error that stopped the rules, or null. The picture stays as it was.</summary>
    public Exception? Failure => _failure;

    public bool IsPaused
    {
        get => _paused;
        set
        {
            _paused = value;
            _call.Set();
        }
    }

    public int Speed
    {
        get => _speed;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _speed = value;
            _call.Set();
        }
    }

    public void Give(Order order)
    {
        _orders.Enqueue(order);
        _call.Set();
    }

    /// <summary>Moves the picture forward. It is true when the picture has a new state.</summary>
    public bool Update(double seconds)
    {
        if (_failure is not null)
        {
            return false;
        }
        if (!_hasThread)
        {
            RunHere(seconds);
        }
        var newest = Interlocked.Read(ref _newest);
        if (_paused)
        {
            // It goes to the end of the last tick, so that an order during a pause appears at once.
            _shownAt = Math.Min(newest, _shownAt + (seconds * World.TicksPerSecond * 2));
        }
        else
        {
            var rate = 1 + Math.Clamp((newest - _shownAt - Behind) * 0.1, -0.1, 0.25);
            _shownAt = Math.Min(newest, _shownAt + (seconds * World.TicksPerSecond * _speed * rate));
            _shownAt = Math.Max(_shownAt, newest - (MostSecondsLate * World.TicksPerSecond * _speed) - 2);
        }
        var isNew = false;
        while (_copies.TryPeek(out var next) && (Shown.Now < _shownAt || next.Now == Shown.Now))
        {
            _copies.TryDequeue(out _);
            if (next.Now != Shown.Now)
            {
                var before = new World(0, []);
                before.Become(Shown);
                Before = before;
            }
            Shown.Become(next);
            isNew = true;
        }
        return isNew;
    }

    public void Dispose()
    {
        _closing = true;
        _call.Set();
        _thread?.Join();
        _call.Dispose();
    }

    private void RunHere(double seconds)
    {
        try
        {
            TakeOrders();
            _waiting += _paused ? 0 : seconds * World.TicksPerSecond * _speed;
            for (; _waiting >= 1; _waiting--)
            {
                Tick();
            }
        }
        catch (Exception error)
        {
            _failure = error;
        }
    }

    private void Run()
    {
        var watch = Stopwatch.StartNew();
        var next = 0.0;
        try
        {
            while (!_closing)
            {
                TakeOrders();
                var now = watch.Elapsed.TotalSeconds;
                if (_paused)
                {
                    next = now;
                    _call.WaitOne();
                    continue;
                }
                if (now < next)
                {
                    _call.WaitOne(TimeSpan.FromSeconds(next - now));
                    continue;
                }
                Tick();

                // After a very slow tick, the game goes on from here. It does not run after the lost time.
                next = Math.Max(next, now - MostSecondsLate) + (1.0 / (World.TicksPerSecond * _speed));
            }
        }
        catch (Exception error)
        {
            _failure = error;
        }
    }

    /// <summary>The seconds of each tick since the last call, for the benchmark.</summary>
    public IReadOnlyList<double> TakeTimes()
    {
        List<double> times = [];
        while (_times.TryDequeue(out var time))
        {
            times.Add(time);
        }
        return times;
    }

    private void Tick()
    {
        var start = Stopwatch.GetTimestamp();
        _rules.Tick();
        _times.Enqueue(Stopwatch.GetElapsedTime(start).TotalSeconds);
        if (_times.Count > MostTimes)
        {
            _times.TryDequeue(out _);
        }
        Show();
    }

    private void TakeOrders()
    {
        var isNew = false;
        while (_orders.TryDequeue(out var order))
        {
            OrderSystem.Give(_rules, order);
            isNew = true;
        }
        if (isNew && _paused)
        {
            Show();
        }
    }

    private void Show()
    {
        _copies.Enqueue(_rules.Copy([]));
        Interlocked.Exchange(ref _newest, _rules.Now);
    }
}
