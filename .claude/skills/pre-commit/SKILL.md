---
name: pre-commit
description: Checklist to run before every git commit in the Ninia Unity project — updates CHANGELOG.md and docs, checks .meta files, Unity noise, debug leftovers, secrets and large files. Use whenever about to commit, or when the user says "commit", "save this", "push".
---

# Before committing in Ninia

Run every step. If a step finds a problem, fix it or tell the user before committing.
Commit only when the user asked for a commit.

## 1. See what is being committed
- `git status --short` and `git diff --stat` (plus `--cached` if anything is staged).
- Know exactly which files are part of this change. Stage files by name, never `git add -A` / `git add .`.

## 2. Documentation
- **CHANGELOG.md:** add an entry under `## [Unreleased]` in the right group
  (`Added`, `Changed`, `Fixed`, `Removed`), starting with today's date `YYYY-MM-DD — `.
  Describe what changed for the player or developer, in plain words. One entry per change, not per file.
- **CLAUDE.md:** update it if the change affects anything it describes: project structure, how to run
  or test, conventions, important decisions, or current focus.
- **README.md:** update it if the change affects how the game plays or how to install or build it.
- Code comments: if behaviour changed, the summary comments at the top of the touched classes must still be true.

## 3. Unity-specific checks
- **.meta files:** every new or moved asset or folder has its `.meta` committed with it; every deleted
  asset has its `.meta` deleted too. A missing `.meta` breaks references for everyone else.
- **Unity noise:** don't commit files Unity rewrote without a real change (line endings only,
  e.g. `ProjectSettings/GvhProjectSettings.xml`, reordered YAML). Check with `git diff -w --stat`.
- **Scenes and prefabs:** if a `.unity` or `.prefab` changed, make sure the change was intended,
  not just Unity re-saving it.
- **Never commit:** `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `*.apk`, `*.aab`.

## 4. Code quality
- **Does it compile and work?** Unity isn't installed where Claude runs, so it can't compile here.
  Ask the user whether they tested it in Unity (no console errors, tried it in Play mode).
  If not tested, say so in the commit message body ("Not yet tested in Unity").
- **Debug leftovers:** no new `Debug.Log` spam, temporary cheats, "add money" buttons or test values
  left in by accident. Commented-out code only with a reason.

## 5. Safety
- **Secrets:** no Android keystore (`*.keystore`, `*.jks`), passwords, API keys, ad SDK app keys
  meant to be private, or `google-services.json` with real credentials.
- **Large files:** warn about any file over 50 MB; GitHub rejects files over 100 MB.
  Suggest Git LFS for big audio, video or art source files.
- **Licences:** new third-party art, sound or code: note where it came from and its licence
  (in the CHANGELOG entry or a credits file).

## 6. Commit
- Message: short summary line in the imperative ("Add heavy strike cooldown"), blank line, then why
  if it isn't obvious. End with the attribution lines from the system reminder.
- After committing, show the user `git log --oneline -3`. Push only when asked.
