# Plan: the installer shows a moving frieze (#311)

- **Art:** `art/installer/frieze.txt` holds small pixel pictures. `bun run installer-art` writes it into both install scripts, because each script must stay one complete file.
- **Work and picture are separate.** Windows: a second runspace does the install. Linux: a background process does it. The picture only reads the progress.
- **A fault of the picture never stops the install.** The script then continues with plain lines.
- **No new download and no new program.** Linux draws with `awk`, which is part of each system. With no `awk`, the script prints plain lines.
- **Test:** `test/unit/scripts/installer.test.ts` runs the real script in a hidden terminal, with a small release and temporary folders.

## Gaps and decisions (all from an agent)

- **Direction:** the camera travels to the left. So all things move to the right, the near ones faster.
- **Size:** 10 lines for the picture and 3 for the bar and the text. The width follows the window, up to 120 columns.
- **Colors:** 24 bits when the terminal says that it can show them, 256 colors in other cases.
- **Unpack:** the script measures the size of the new folder. The unpacking itself does not change.
