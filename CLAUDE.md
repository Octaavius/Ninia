# Ninia

## Project
- Game: stickman ninja in the centre of the screen fights enemies coming from all sides (the prototype uses taps; the original game used swipes). Mobile, Android.
- Unity 2022.3.35f1 — do not upgrade Unity or change packages without asking (a Unity 6 upgrade is planned).
- Render pipeline: URP, 2D.
- Input: legacy Input Manager (`Input.touchCount`, `Input.GetMouseButton`). Not the new Input System.
- Language: C#.

## Rules
- For a review, or before committing a larger change, use the `reviewer` agent (`.claude/agents/reviewer.md`).
- **Before every commit, run the `pre-commit` skill** (`.claude/skills/pre-commit/SKILL.md`):
  update CHANGELOG.md and docs, check .meta files, Unity noise, leftovers, secrets.
- Keep answers to the user short.

## History
- June 2024 – January 2025: original version, kept on branch `archive/original-2024-2025`, tag `v0.1-original`.
- December 2026: development restarted. All changes since are in CHANGELOG.md.

## Current focus
Making combat fun, using the combat prototype, before any work on art, UI, monetization or events.
Features, the plan and the idea backlog: `docs/FEATURES.md`. Add new ideas from the user to its Ideas list;
when a feature is done, move it to Features. Wave patterns, enemies and their answers: `docs/PATTERNS.md`,
keep it in sync with `ProtoPatterns.cs` and the spawner's scaling values.

## Structure
- `Assets/Scripts/Prototype/` — combat prototype, self-contained (namespace `NiniaPrototype`).
  Scene `Assets/Scenes/CombatPrototype.unity`, created by the menu **Ninia → Create Combat Prototype Scene**.
  Everything is built from code; tuning values are public fields so they show in the Inspector.
  Phone test build: menu **Ninia → Build Prototype APK** (or **Build and Run Prototype on Phone**), output in `Builds/`.
  Progress between runs (coins, best wave): `ProtoSave.cs`, one versioned JSON file; menu **Ninia → Reset Prototype Save**.
- `Assets/Scripts/Game/`, `Main menu/`, `Global/`, `Animations/` — the original game
  (scenes `MainMenu`, `Monsters`, `Pillows`). Not yet changed since the restart.
- Third-party, do not modify: `Assets/LeanTween/`, `Assets/TextMesh Pro/`, `Assets/Plugins/`,
  `Assets/LevelPlay/`, `Assets/MobileDependencyResolver/`. The LevelPlay/IronSource ads SDK is not used in code yet.
  Android Resolver auto-resolution is off on purpose (it deleted `Assets/Plugins/Android` and hung Unity);
  if those libraries show as deleted in git, restore them with `git checkout -- Assets/Plugins/Android`.

## Rules for editing
- Do NOT edit `.unity`, `.prefab`, `.asset` or `.meta` YAML by hand unless asked — say what to change in the Editor
  instead, or generate it with an editor script (like the prototype's scene menu).
- Never delete or regenerate `.meta` files. When moving a script or asset, move its `.meta` with it.
- Never touch `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`.
- Renaming a serialized field breaks Inspector values — add `[FormerlySerializedAs("oldName")]`.
- Renaming a MonoBehaviour class requires renaming the file too.
- Don't add packages to `Packages/manifest.json` without asking.
- Unity is not installed where Claude runs: code can't be compiled or played here. After a change, tell the user
  what to test in the Editor and what Inspector wiring is needed (new fields, references, layers, tags).

## Target architecture (new code; the original game doesn't follow it)
Don't refactor the original game for its own sake. Apply these as the prototype grows into the real game,
and when moving parts of the original game (shop, items, saving) over one at a time.
- **Data in ScriptableObjects:** enemy types, weapons and strike shapes, items, buffs, waves, prices.
  No balance numbers hardcoded in code. A new enemy or weapon = a new data asset, not new code.
- **Events, not direct calls:** systems announce what happened (`OnEnemyKilled`, `OnScoreChanged`,
  `OnGameStateChanged`) through C# events; score, UI, audio, effects listen. Gameplay never references UI.
- **State machine for game flow:** one `GameState` (e.g. Menu, Playing, Paused, BossFight, GameOver)
  instead of bool flags. Game modes are separate classes behind one interface, never `sceneName == "..."` checks.
- **Composition over inheritance:** small components and data-driven effects. One `Pickup` component with an
  effect asset, not a subclass per pickup or buff.
- **Few singletons:** only for truly global services (audio, save, scene loading). Everything else gets its
  references through the Inspector or from whoever creates it. No DI framework.
- **Factory + pooling:** enemies, projectiles and effects are created by a factory from their data and reused
  with `UnityEngine.Pool.ObjectPool<T>`, not `Instantiate`/`Destroy` on every spawn.
- **Input separate from actions:** input code only produces intents (e.g. "strike, direction, heavy");
  gameplay carries them out. Enables buffering, tutorials, replays and tests.
- **Assembly definitions** for main code areas once the real game structure exists.
- **Save system:** one JSON file with a version number, so old saves keep loading after updates.

## Code style (new code; the original game doesn't follow it yet)
- `[SerializeField] private` fields with properties for public access. Exception: prototype tuning values.
- Cache components in `Awake`. No `GetComponent`, `Find*`, LINQ or allocations in `Update`.
- Unsubscribe from events in `OnDisable`/`OnDestroy` for every subscription.
- Naming: PascalCase for types, methods, properties; camelCase for private fields. One MonoBehaviour per file,
  file name = class name.
- Prefer small components over large inheritance trees. Keep pure logic (damage, combos, spawn tables) in plain
  C# classes so it can be tested without scenes.
- Use pooling (`ObjectPool<T>`) for frequently spawned objects once performance matters.

## Tests
- Unity Test Framework is installed; there are no tests yet. Add EditMode tests for pure logic when it moves out
  of the prototype.

## Git
- Asset serialization: Force Text. Meta files are committed.
- No Git LFS yet; set it up before adding large art or audio source files.

## Known issues in the original game (not fixed yet)
- Difficulty changes modify prefab assets instead of spawned objects.
- Projectile speed-up does nothing (and adds the bonus twice).
- Save system uses BinaryFormatter and is split between a file and PlayerPrefs.
- Test buttons (reset progress, add money) may ship in builds.
- Mode logic compares scene names (`"Monsters"`, `"Pillows"`) throughout the code.
