# Changelog

All notable changes to Ninia, newest first. Dates are YYYY-MM-DD.

The original version (June 2024 – January 2025) is kept unchanged on the branch
`archive/original-2024-2025` and tagged `v0.1-original`.

## [Unreleased]

### Added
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
- 2026-12-05 — `CLAUDE.md`: added the target architecture for new code (ScriptableObject data, events,
  game state machine, composition, few singletons, factory + pooling, input separate from actions).

### Fixed
- 2026-12-05 — Prototype: swipes that seemed to do nothing.
  - A 90° swipe after a hit used to only throw the last enemy; it now also strikes where you swiped.
  - A swipe made up to 0.2 s before the strike cooldown ends is remembered and runs when it ends,
    instead of being dropped.
  - A swipe that is still too early shows a faint grey slash, so it never looks ignored.

## [0.1-original] — 2025-01-24

The game as it was when the first round of development stopped: two modes (Monsters, Pillows),
4-direction swipes, waves and bosses, shop, skins, equipment and buffs.
