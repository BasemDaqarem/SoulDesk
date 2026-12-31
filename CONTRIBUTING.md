# Contributing

You are welcome: new lines, stories, feelings, films, corrections. This is what makes a change easy to accept.

## Before anything else

[ACCEPTABLE-USE.md](ACCEPTABLE-USE.md) holds for every contribution. Nothing sexual, suggestive or revealing; her legs always covered
by opaque tights. Her skirt may swing with an ordinary movement; it is never lifted for its own sake. Whatever you contribute comes under the [license](LICENSE) of the project, and it must be yours to give.

## A small change (a line, a story, a correction)

1. Fork, and make a branch.
2. Get the clips (see "Build and change her" in the [README](README.md)).
3. Make the change. [docs/MOODS.md](docs/MOODS.md) has a recipe for each kind.
4. Run `build.ps1`. All checks must pass. A bug gets a check of its own.
5. Watch her for a while with the change. Checks do not see whether something is sweet or annoying.
6. Open a pull request: what changes for the person who has her on the screen, and how you tried it.

## A new film

Open an issue first with the idea: which feeling, what she does, why it is missing. Films cost time, and not every one can be cut well.

- Write the prompt after [docs/PROMPTING.md](docs/PROMPTING.md), starting from a picture in [docs/reference](docs/reference).
- Check the film with the list there, and refuse it if her face, build or clothes changed.
- Cut and add it after [docs/CLIPS.md](docs/CLIPS.md).
- Clips are not in git. Put a link to the film, the `.az` file and the prompt into the pull request, and say which generator made it and that its terms
  allow this use. The clip comes in with the next release.

## What is not taken

- Anything against ACCEPTABLE-USE.md.
- Anything that sends data out of the computer, reads what people type or copy, or looks at something new without a switch for it.
- Lines that blame the user, nag, or beg for attention.
- New dependencies, and rewrites that change nothing for the user.
- C# newer than version 5: it does not compile with the compiler that ships with Windows.

## Working with an AI agent

Let it read [AGENTS.md](AGENTS.md). You answer for what it writes: read it, try it, and say in the pull request that an agent took part.

## Reporting a fault

Say what you did, what she did, what you expected, her version (Apps in the Windows settings) and your Windows version. `azusa.log` beside the program helps, if it
exists. Look through it first and take out what is private.
