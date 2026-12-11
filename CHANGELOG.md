# Changelog

All notable changes to Ninia, newest first. Dates are YYYY-MM-DD.

The original version (June 2024 – January 2025) is kept unchanged on the branch
`archive/original-2024-2025` and tagged `v0.1-original`.

## [Unreleased]

### Added
- 2026-12-11 — `docs/FEATURES.md`: "Reference games": similar games to play and learn from (One Finger
  Death Punch, Archero, Vampire Survivors, Brotato, Hades, Fruit Ninja) and what to note for each.
- 2026-12-11 — `docs/FEATURES.md`: "Path to launch": test the prototype with friends, Reddit and an own
  Discord now; fix, polish, then the minimum to launch, a Google Play closed test, and later a soft launch in
  small countries to measure whether players come back.
- 2026-12-11 — `docs/FEATURES.md`: "Areas of a complete game", a table of the 14 areas a finished mobile
  release needs (gameplay, UI, saving, ads, analytics, security, performance, release and legal, …) with status.
- 2026-12-11 — `.claude/agents/reviewer.md`: a read-only review agent for Claude Code. Checks a change for bugs,
  Unity pitfalls, save safety, phone performance, security, design rules and docs before committing.
- 2026-12-11 — Prototype: coins and saving. Coins are kept between runs and come from progress, not from
  every kill: 2 for clearing wave 1 and 1 more for each later wave (`coinsFirstWave`, `coinsPerWaveGrowth`),
  20 for the boss, and a **coin rush** after each boss wave: 8 golden runners over 10 s cross the screen past
  the ninja without attacking; any damaging hit catches one for 4 coins (a Staff bolt only stops it), the rest escape (`coinRushRunners`,
  `coinRushTime`, `coinsPerGolden`; new `Runner` movement). Coins count even if you die. Shown in the HUD and,
  with the best wave, on the game over screen. One JSON save file with a version number (`ProtoSave.cs`,
  `persistentDataPath/ninia_save.json`), written safely through a temporary file after each wave, at game over
  and when the app goes to the background. An unreadable save is kept as `.bad`. Editor menu
  **Ninia → Reset Prototype Save** and **Show Prototype Save File**. Coins can't be spent yet.
- 2026-12-08 — Prototype: two ranged weapons that fire projectiles (`ProtoProjectile.cs`). A projectile flies
  at its own speed, so moving targets need leading. Ranged weapons have no heavy strike and no range ring.
  - Staff: 3 slow bolts (speed 5) that do no damage but put the enemy to sleep for 4 s: it stops moving and
    attacking until the time runs out or it takes damage. Reload 6 s.
  - Sniper: 1 fast shot (speed 28), 150 damage, breaks shields. Reload 30 s; switch weapons meanwhile.
- 2026-12-08 — `docs/FEATURES.md`: ideas to keep controls simple: a 2–3 weapon loadout per run, and only one
  throw method.
- 2026-12-06 — `docs/FEATURES.md`: what the prototype has, the planned features in order, and a backlog of
  ideas to filter, including a bestiary of defeated enemies.
- 2026-12-06 — Prototype: menu **Ninia → Build Prototype APK** and **Build and Run Prototype on Phone**:
  a development APK with only the prototype scene, in `Builds/` (not committed). It installs as a separate app,
  "Ninia Prototype" (`com.TheBestCompany.Ninia.prototype`), next to the original game. Project settings and the
  scene list are not changed. The screen no longer dims during play. Build and Run installs with adb itself,
  because Unity 2022.3.35's own Build and Run crashes (FormatException) on phones with newer Android versions.
- 2026-12-06 — Prototype: boss every 5th wave, alone (only the slimes it summons; `bossWaveEnemyFraction` adds normal enemies). Big, takes little knockback
  and stun, can't be thrown, has an HP bar at the top. Three phases by HP: charges like a heavy charger;
  below 60% digs like a mole and summons 2 slimes each time it comes up; below 30% enraged, with quick,
  fast charges and 3 more slimes. Uses `Boss png colorful.png` (assign "Boss Sprite" on the CombatPrototype
  object in existing scenes; otherwise it's a purple circle). Enemy types can now take less knockback/stun
  and be made unthrowable.
- 2026-12-06 — Prototype: enemies that move differently (`ProtoMovement.cs`; movement is part of the enemy
  data, so it combines with HP, speed and shield):
  - Wasp (wave 2+): weaves left and right on the way in, harder to aim at.
  - Mole (wave 3+): travels underground as a dirt mound and can't be hit, pops up next to the ninja after a
    short shaking warning, fights for 3 s, then digs again and comes up elsewhere.
  - Charger (wave 4+): tough; stops near the ninja, shows a red warning line, then dashes for a big hit.
    A stun or knockback during the warning or the dash cancels it.
  New enemies reuse the existing sprites with a colour tint.
- 2026-12-06 — Prototype, Editor only: press N to skip to the end of the current wave, for testing.
- 2026-12-06 — Prototype: a faint ring around the ninja shows the current weapon's reach.
- 2026-12-06 — Prototype: waves and buffs (roguelike core). The run is now a series of waves instead of
  endless spawning: each wave has more enemies (8, then +4 per wave), spawns faster, and enemies get +10% HP
  per wave. Skeletons join from wave 2, sharks from wave 3. After each cleared wave the game pauses and
  offers 3 random buffs out of 11 (damage, range, width, hits, reload speed, heavy cooldown, throw, knockback,
  max HP, heal, heal per kill); buffs stack for the rest of the run. The HUD shows the wave and enemies left;
  the help text only shows in wave 1.
- 2026-12-06 — Prototype: on PC, right-click is always a tap strike (Editor and desktop builds only),
  since a left click easily drifts into a swipe.
- 2026-12-05 — Prototype: weapon boxes and durability. Four boxes at the bottom of the screen switch weapons
  (keys 1–4 still work). Each enemy hit uses durability (a heavy strike uses 2 per enemy); a broken weapon
  does 40% damage with a grey slash and no knockback (added 2026-12-06), so it can't keep enemies away. Weapons repair while not held (full in about 12 s), so switching
  weapons is part of the fight. The old top-left weapon button is gone. The Wide sweep is now "Sweep".
- 2026-12-05 — Prototype: tap strike. A quick tap, released without moving, strikes toward the tapped point,
  exactly like a swipe in that direction (combos included). Fires on release, so it doesn't clash with
  charging a heavy strike. Can be switched off with the "Tap strike" HUD button or `tapToStrike` in the Inspector.
- 2026-12-05 — `CLAUDE.md` with project overview, rules and known issues, and a `pre-commit` skill
  (`.claude/skills/pre-commit/`) with the checklist to run before every commit.
- 2026-12-05 — Combat prototype in `Assets/Scripts/Prototype/`, separate from the original game.
  Create its scene with the menu **Ninia → Create Combat Prototype Scene**.
  - Strikes in any direction, hitting a wedge-shaped area, with aim assist.
  - Four weapons with different strike shapes: Sword, Wide sweep, Spear, Whirlwind.
  - Heavy strike: hold still about 0.3 s, then swipe. More damage, knockback, stun, breaks shields;
    has a cooldown and slows normal strikes for a moment afterwards.
  - Combos after a hit: repeat (same direction), reverse (opposite), throw (about 90°).
  - Enemies from all sides: slime, skeleton with a shield, fast shark. Spawns speed up over time.
  - Hit feedback: hitstop, screen shake, damage numbers.

### Changed
- 2026-12-11 — Prototype: tap only, no swipe strikes. At this scale tapping is more precise than swiping.
  Normal strikes are taps; a finger that slides a little, or a drag that grabs nothing, still counts as a tap
  where it began. Hold for a heavy strike, as before. The only throw is the grab: press on an enemy in reach
  and drag sideways. Removed the bend throw (and its cyan marker), chained strikes from bending, short flicks
  and the "Tap strike" on/off button. New idea in `docs/FEATURES.md`: a separate, simpler 4-direction swipe
  game to maybe test later.
- 2026-12-08 — Prototype: strong buffs. Each buff offered after a wave has a 20% chance to be strong: its
  effect doubled, with a gold frame and "STRONG x2" (`strongBuffChance`, `strongBuffStrength`). A strong
  buff you'd normally skip can beat the one you wanted.
- 2026-12-08 — Prototype: buffs add up instead of multiplying (two +10% range picks make +20%) and each has
  a cap, e.g. damage +60%, range +40%, heavy cooldown −45%, throw cooldown −50%, +100 max HP. A capped buff
  isn't offered any more; cards show progress like "(2/4)". Only the Second Wind heal has no cap. Heavy Hitter
  is now −15% per pick (was −20%).
- 2026-12-08 — Prototype: waves are made of learnable patterns instead of random enemies, so a skilled,
  focused player can go on almost endlessly (`ProtoPatterns.cs`).
  - 11 patterns, each a set formation and timing with one intended answer, e.g. Column (repeat combo),
    Pincer (reverse), Swarm (Sweep), Shield Pair (throw one into the other), Ring (Whirlwind or heavy),
    Ambush (moles), Ram (cancel the charger's dash).
  - A wave picks patterns at random until its budget is used (6, +1.5 per wave; each enemy type has a
    `threat`). Each comes from a random direction, sometimes mirrored. The gap between patterns shrinks every
    wave (3.5 s, −0.2 s per wave, at least 0.8 s), so later patterns overlap and need planning.
  - New patterns are introduced one wave at a time (waves 2–9), first in the wave, with a hint in the
    wave banner. The pattern's name shows briefly at the screen edge when it comes.
  - A coloured dot at the screen edge shows where each enemy will come from, 1.2 s before it spawns.
  - Enemy HP +4% per wave (was +15%). Instead, enemies get faster (+2% per wave) and hit harder
    (+3% per wave), to keep you focused.
  - Waves stop getting harder at wave 20 (`lastHarderWave`): size, gaps, HP, speed and damage stay as in
    wave 20, so a focused player can keep going. At most 20 enemies alive (was 30): the timeline waits.
  - `docs/PATTERNS.md`: table of patterns, enemies, answers and wave scaling. Making every pattern have
    exactly one answer is on the to-do list in `docs/FEATURES.md`.
  - Thrown enemies break shields: both the one they hit and their own when they land. Skeletons take 40%
    knockback, so pushing them away doesn't work.
  - The ninja heals 20% of max HP after each cleared wave (`healAfterWave`).
- 2026-12-07 — Prototype: tap-first controls, from phone testing (swiping in every direction is awkward on a
  small screen). Swipes still work.
  - Heavy strike: hold still for 0.15 s (`heavyCommitTime`) and the touch turns into a heavy strike: the
    ring and a faint preview appear, moving the finger only aims (at the finger), never swipes. When the ring
    turns orange (0.7 s, was 0.35 s; field renamed to `heavyChargeTime` so existing scenes get the new value)
    it's ready; release to strike. Releasing earlier, or on the ninja, cancels.
    A press released before 0.15 s is a tap (`maxTapTime` and `chargeRingDelay` removed).
  - Grab-throw: press on an enemy within reach and drag sideways to throw it. The old way (hit, then bend
    the swipe) still works; both share the throw cooldown.
  - New buff "Quick Charge": the heavy strike charges 25% faster (stacks).
- 2026-12-06 — Android Resolver (External Dependency Manager) auto-resolution turned off in
  `ProjectSettings/GvhProjectSettings.xml`. On switching to Android it deleted the ads SDK's libraries in
  `Assets/Plugins/Android`, then failed to download them again and hung Unity. Resolve by hand
  (Assets → External Dependency Manager → Android Resolver → Resolve) when the ads SDK is actually used.
- 2026-12-06 — Prototype: the heavy strike fires on release. Hold still to charge, drag to aim (an orange
  preview shows exactly where it will hit), release to strike; drag back to the start point and release to cancel.
- 2026-12-06 — Prototype: harder, from play-testing ("too easy"): enemies have about 50% more HP, are faster
  and hit harder; waves start at 10 enemies, +5 per wave, spawn faster, +15% enemy HP per wave; weapons have
  fewer hits and reload slower (Sword 14 / 1.5 s, Sweep 16 / 2.2 s, Spear 8 / 1.0 s, Whirlwind 8 / 2.0 s);
  every buff is weaker.
- 2026-12-06 — Prototype: weapon durability replaced by gun-style reloading. Each swing uses one hit, hit or
  miss (a heavy strike uses 2). An empty weapon reloads and can't strike meanwhile; weapons not held reload
  in the background, so switching beats waiting. Tapping the held weapon's box (or its key) reloads it early.
  Sword 20 hits / 1.2 s, Sweep 24 / 2.0 s, Spear 12 / 0.8 s, Whirlwind 12 / 1.6 s.
- 2026-12-05 — Prototype, from play-testing feedback:
  - Normal strikes have no cooldown any more; weapon durability limits spamming instead. The only pause left
    is 0.3 s after a heavy strike (its drawback), and swipes during it run as soon as it ends.
    This replaces the earlier 1 s of slower strikes after a heavy strike. Reverse keeps its +30% damage.
  - Throw is now its own gesture: hit an enemy, then bend the swipe about 90° without lifting the finger.
    A separate 90° swipe is just a normal strike, so throws no longer happen by accident.
    While the finger is still down after a hit, a pulsing cyan ring marks the enemy the bend would throw.
    Throw has a 1.5 s cooldown, shown in the HUD.
  - Changing direction without lifting the finger always does something: a throw (about 90° after a hit,
    throw ready) or otherwise a new strike, so zigzags chain strikes. Before, it did nothing when no throw
    was possible, which felt like strikes in a new direction being ignored.
    At most 2 such chained strikes per touch (`maxChainedStrikes`); further bends show a grey slash until
    the finger lifts, so circling the finger no longer strikes endlessly. Throws don't count toward the limit.
  - A short flick that never reached full swipe length now strikes on release instead of being ignored.
  - Knockback goes mostly along the strike direction instead of straight away from the ninja: enemies in
    the middle fly straight back, enemies at the sides are pushed toward the middle, so strikes group
    enemies up for a heavy strike. Whirlwind still pushes outward. Tunable as `knockbackAwayBlend`.
  - Auto-aim removed. Instead, the real hit area is 10° wider on each side and 0.25 units longer than
    the drawn one.
  - Heavy strike hits every enemy in its area; it used to stop at the weapon's target limit (2 for the Sword).
  - Thrown enemies keep flying along the swing after the 90° turn and hit enemies the moment they touch them,
    instead of stopping and then being knocked outward.
  - The heavy-strike charge ring stays hidden for the first 0.15 s and then fades in from transparent,
    so quick swipes no longer flash it. The heavy strike still triggers at 0.3 s.
- 2026-12-05 — `CLAUDE.md`: added the target architecture for new code (ScriptableObject data, events,
  game state machine, composition, few singletons, factory + pooling, input separate from actions).

### Fixed
- 2026-12-05 — Prototype: holding still during the heavy-strike cooldown made the heavy strike ready the moment
  the cooldown ended. Charging now only starts once the cooldown is over.
- 2026-12-05 — Prototype: swipes that seemed to do nothing.
  - A 90° swipe after a hit used to only throw the last enemy; it now also strikes where you swiped.
  - A swipe made up to 0.2 s before the strike cooldown ends is remembered and runs when it ends,
    instead of being dropped.
  - A swipe that is still too early shows a faint grey slash, so it never looks ignored.

## [0.1-original] — 2025-01-24

The game as it was when the first round of development stopped: two modes (Monsters, Pillows),
4-direction swipes, waves and bosses, shop, skins, equipment and buffs.
