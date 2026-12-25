# Azusa

**This is the modest edition:** in every clip she wears opaque deep mauve tights that cover legs and feet. It installs
beside the ordinary edition, under its own name ([README-modest.txt](README-modest.txt), Arabic).

A desktop pet for Windows: an animated character that lives on the screen, reacts to the mouse,
to Codex and Claude Code tasks, and to what happens on the computer.

- **Run it:** run the installer (`Azusa-Modest-Setup.exe`, for the current user, no administrator rights).
- **Build it:** the 35 clips (`assets\01.az` to `35.az`) are not in the repository. Copy the `assets` folder of an
  installed copy of the same version (`%LOCALAPPDATA%\Programs\Azusa Modest`; the ordinary edition has other clips) next to `build.ps1`, then run `build.ps1`
  (needs only the C# compiler that ships with Windows). `installer.iss` makes the installer (Inno Setup 6).
- **Privacy:** nothing leaves the computer; the only connection is to League of Legends on the same machine, during a
  match. She notices that you copy, cut or paste through a Windows keyboard hook that looks at five keys and drops every
  other one at once; what you type or copy is never read or kept. She reads the name and title of the window in front to
  tell a film, a game, a call or a document, looks for finished downloads by file name, and reads the kind of each new
  line in local Codex and Claude Code session files. Each of these has a switch in her settings, which are in Arabic.
- **How to use it (Arabic):** [README.txt](README.txt)
- **What comes next (Arabic):** [ROADMAP.md](ROADMAP.md)
