# Azusa

A desktop pet for Windows: an animated character that lives on the screen, reacts to the mouse,
to Codex and Claude Code tasks, and to what happens on the computer.

- **Run it:** run the installer, `Desktop-Buddy-Setup.exe`, [from the latest release](../../releases/latest). Windows 10 or 11,
  64-bit; the download is about 1.5 GB and she needs as much room on the disk. No administrator rights. The installer has no
  paid signature, so Windows may say "Windows protected your PC": if you downloaded it from this page, choose "More info",
  then "Run anyway". It asks what she is to be called, and her icon on the desktop gets that
  name. Right-click her for her menu, and to close her.
- **Build it:** the 40 clips (`assets\01.az` to `40.az`) are not in the repository. Copy the `assets` folder of an
  installed copy of the same version (`%LOCALAPPDATA%\Programs\Desktop Buddy`) next to `build.ps1`, then run `build.ps1`
  (needs only the C# compiler that ships with Windows). `installer.iss` makes the installer (Inno Setup 6).
- **Privacy:** nothing leaves the computer; the only connection is to League of Legends on the same machine, during a
  match. She notices that you copy, cut or paste through a Windows keyboard hook that looks at five keys and drops every
  other one at once; what you type or copy is never read or kept. She reads the name and title of the window in front to
  tell a film, a game, a call or a document, looks for finished downloads by file name, and reads the kind of each new
  line, and the name of the tool in use (such as Edit or Bash), in local Codex and Claude Code session files. Each of these has a switch in her settings.
- **Languages:** menu, settings and mood panel in Arabic or English; she speaks English. The user can name her.
- **How to use it:** [README-en.txt](README-en.txt), in Arabic [README.txt](README.txt)
- **What comes next (Arabic):** [ROADMAP.md](ROADMAP.md)

A free fan project, not made, endorsed or sponsored by Riot Games, Anthropic or OpenAI. League of Legends, Claude Code and
Codex are names of their owners.
