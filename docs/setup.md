# Prepare a computer or a cloud machine

You need Git, the GitHub CLI and [Bun](https://bun.sh) 1.4.5 or newer. The script installs the rest.

```sh
bun install
bun run setup            # .NET, Godot, the export templates and Blender: about 2 GB to download
bun run setup dotnet     # enough for the rules, the scripts and `bun run check`
```

The tools go in `~/.terra-imperii/tools`, and all copies of the repository share them. Set `TERRA_TOOLS` to use another folder. The script needs no administrator, and it checks the hash of each download. `scripts/tools.json` holds the versions.

## Music

Only `bun run music` needs this. The finished music is in the repository, so the game does not need it.

- **Python 3.10 or newer with numpy:** `python -m pip install -r art/music/requirements.txt`
- **ffmpeg with libvorbis:** `winget install Gyan.FFmpeg` on Windows, `sudo apt-get install -y ffmpeg` on Linux.

`bun run check` runs the tests of the music when it finds Python with numpy. If not, it says that it skips them.

## Cloud machine

A cloud session runs on Linux. Use this as the setup script of the environment:

```sh
sudo apt-get update
sudo apt-get install -y --no-install-recommends unzip zip xvfb mesa-vulkan-drivers clang zlib1g-dev
command -v bun || curl -fsSL https://bun.sh/install | bash
export PATH="$HOME/.bun/bin:$PATH"
bun install && bun run setup
```

- **Pictures:** the machine has no graphics card. Run `xvfb-run bun run capture`. The processor draws the picture, so it is slow.
- **Speed:** never measure FPS on a cloud machine. The number says nothing about the player's computer.
- **Network:** the environment must allow `github.com`, `builds.dotnet.microsoft.com`, `api.nuget.org` and `download.blender.org`.

## Windows

`bun run setup` also builds `OutOfSight.exe` in the tools folder, with the C# compiler of Windows. It starts a program on a hidden desktop, so the windows of the game never cover your work. `bun run play` shows its window. Set `TERRA_SHOW=1` to see the windows of the other commands too, for example to open the Godot editor with `bun run godot -e`.

The native launcher needs the C++ Build Tools of Visual Studio 2022. Only `bun run build` uses them.
