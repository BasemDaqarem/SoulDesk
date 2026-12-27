# SoulDesk

**A companion who lives on your Windows desktop.** She sits and works beside you while you code, watches films and matches with
you, reacts to what happens on your computer, and has moods and little stories of her own.

![Azusa waves, watches a film with popcorn, smiles, drinks coffee and reads](docs/pictures/azusa.png)

Her name is Azusa until you give her another one.

## Install

1. Download `SoulDesk-Setup.exe` from the [latest release](../../releases/latest) (about 1.7 GB; she needs as much room on the disk).
2. Run it. Windows 10 or 11, 64-bit, no administrator rights.
3. Pick a language and a name for her. Her icon on the desktop gets that name.
   If you use Claude Code, leave the box for it ticked: it adds one line to Claude Code's settings, so that she calls you when it asks for permission.

The setup has no paid signature, so Windows may say "Windows protected your PC". If you downloaded it from this page: "More info",
then "Run anyway". The release page shows its SHA-256, so that you can compare.

Right-click her for her menu, and to close her. The guide: [README.txt](README.txt).

## What she does

- **Feelings.** Eight of them, seven natures, and a panel that always says why she feels as she does and what would help.
- **Your hand.** Click her, stroke her head, take her for a walk, carry her, throw her against the edge of the screen.
- **Your work.** She takes out her laptop while Codex or Claude Code is at work, is glad when a task is done, and waves when it waits for you.
- **Your computer.** Copy and paste, downloads, charger, headphones, films, full-screen games, League of Legends matches.
- **Languages.** Menu, settings and mood panel in English or Arabic; she speaks English.

## Privacy

Nothing leaves your computer: no account, no telemetry, no internet connection. She never reads what you type or copy. What she does
look at, why, and the switch for each: [docs/PRIVACY.md](docs/PRIVACY.md).

## Acceptable use

She is made to be seen by anybody, family included. **Sexual, revealing, illegal or harmful use is forbidden**, for people and for AI
agents, in this repository, in forks and with her clips. Her clothes stay as they are, her legs always covered.
The rules: [ACCEPTABLE-USE.md](ACCEPTABLE-USE.md). They are part of the [license](LICENSE).

## Build and change her

```powershell
git clone <this repository>
# The 40 clips are not in git. Install the same version, then copy its clips beside build.ps1:
Copy-Item "$env:LOCALAPPDATA\Programs\SoulDesk\assets" .\assets -Recurse
powershell -ExecutionPolicy Bypass -File .\build.ps1      # builds Azusa.exe and AzusaTest.exe, then runs all checks
```

It needs nothing but the C# compiler that ships with Windows. `installer.iss` makes the setup (Inno Setup 6).

| You want to | Read |
|---|---|
| understand the code | [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) |
| add a line, a story, a reaction or a whole feeling | [docs/MOODS.md](docs/MOODS.md) |
| make a new film of her and add it | [docs/PROMPTING.md](docs/PROMPTING.md), then [docs/CLIPS.md](docs/CLIPS.md) |
| see all prompts | [docs/prompts](docs/prompts/README.md) |
| check your change | [docs/TESTING.md](docs/TESTING.md) |
| know how this was made, and what went wrong | [docs/HOW-WE-WORKED.md](docs/HOW-WE-WORKED.md) |
| see what may come next | [docs/ROADMAP.md](docs/ROADMAP.md) |
| let an AI agent work on it | [AGENTS.md](AGENTS.md) |
| offer a change | [CONTRIBUTING.md](CONTRIBUTING.md) |

## License

The code and the clips are open for everybody to use, change and share, free of charge, but not for everything: the
[SoulDesk License](LICENSE) forbids sexual, illegal and harmful use. Because of these limits it is "source-available", not "open source" in the strict sense.

The clips and pictures of her were made with AI video generators: for non-commercial use, and not to train AI models.

SoulDesk isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or
managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.

Not made, endorsed or sponsored by Anthropic or OpenAI either. Claude Code and Codex are names of their owners.
