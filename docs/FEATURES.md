# Ninia — features and ideas

Lists:
- **Areas of a complete game:** the map of everything a finished release needs, with status.
- **Path to launch:** test with real players now, launch steps later.
- **Reference games:** similar games to play and learn from, with notes.
- **Features:** in the prototype now.
- **To do by hand:** design and tuning work for the developer, not for Claude.
- **Planned:** agreed, in order.
- **Ideas:** not decided yet. Filter them regularly: move an idea to Planned, or drop it, with a short reason.

Design goal: like a martial art. Waves are made of patterns you can learn; each has an answer (a weapon,
a combo, a throw, a heavy strike), and later waves combine and overlap them. A focused, skilled player
should be able to go on almost endlessly; getting better at reading and combining patterns is the fun.

Keep the game small. Before planning a new feature, check it doesn't duplicate an existing one or add a control
the player has to learn without a good reason.

## Areas of a complete game

What a finished mobile release needs. Status: **started**, **later** or **not started**. Areas 8, 10 and 13
are the ones most often forgotten: without them the game may not pass store review, or you won't know why
players leave.

| # | Area | What it covers | Status |
|---|---|---|---|
| 1 | Core gameplay | Combat, enemies, waves, weapons, buffs, balance | Started (current focus) |
| 2 | Progression | Coins, unlocks, bestiary, achievements, maybe a campaign | Started (coins) |
| 3 | UI and UX | Menus, HUD, settings, tutorial for new players, screen sizes, translations | Later (Figma first) |
| 4 | Art and effects | Characters, animations, hit effects, backgrounds | Not started |
| 5 | Audio | Sound effects, music, vibration | Not started |
| 6 | Saving | Local save, cloud save, moving progress to a new phone | Started (local JSON save) |
| 7 | Monetization | Ads, in-app purchases, shop; no pay-to-win | Later (SDK is in the project, unused) |
| 8 | Analytics and live ops | Crash reports, player stats (where they quit), remote balance tuning, events | Not started |
| 9 | Security | Save editing, purchase checks on a server, hacked builds | Not started |
| 10 | Performance | Cheap phones, battery, steady 60 FPS, app size | Not started |
| 11 | Testing | Automated tests for game logic, testing on real devices | Not started (framework installed) |
| 12 | Technical upkeep | Unity 6 upgrade, packages, automatic builds | Later (Unity 6 planned) |
| 13 | Release and legal | Play Store listing, privacy policy, consent for ads, age rating, app signing, target Android version rules | Not started |
| 14 | Marketing | Store screenshots and video, store keywords, community | Not started |

## Path to launch

Finishing all the areas makes the game publishable, not successful. What decides that: is it fun for people
who aren't you, do they understand the first 5 minutes, do the store page and first seconds look good, and can
people find it. So test early, with real players, long before the game is finished.

1. **Now: test the prototype for opinions (free).** Tell testers it's a prototype; ask what confused them and
   when they got bored, ignore comments on looks.
   - Friends: watch them play in person without explaining. Watch what they do, not what they say.
   - Reddit: r/playmygame and r/AndroidGaming for testers; r/IndieGaming and r/gamedev (its sharing threads,
     e.g. Screenshot Saturday) for gameplay clips. Read each subreddit's self-promotion rules first.
   - Own Discord server: invite everyone who tries it. They become the first fans, testers and launch marketing.
   - Short devlog videos of the combat (Reddit, TikTok, YouTube Shorts): free marketing that builds an audience.
2. **Fix what testers show**, then make it look and sound good (areas 4 and 5).
3. **Minimum to launch:** basic UI and tutorial (3), analytics (8), performance (10), release and legal (13),
   light ads (7). Cloud save, live ops and a big shop can wait.
4. **Closed test on Google Play:** new personal developer accounts need about 12 testers for 14 days before
   publishing; the Discord community can fill it.
5. **Later, when the game is nearly finished: soft launch for numbers.** Publish in one or two small countries
   where ad installs are cheap, and spend a small ad budget (a few hundred dollars) for a few thousand installs
   from strangers. Measure how many come back on day 1 and day 7, and ad income. A weak first version there
   doesn't hurt the launch in big markets.
6. **If players come back, spend on marketing and launch widely. If not, change the game, not the marketing.**

## Reference games

Play these with a goal: write down what makes you keep playing, what makes you quit, and why. Take ideas and
mechanics, not their look or content. Check the store: some may have changed.

| Game | Why look at it | Notes |
|---|---|---|
| One Finger Death Punch | Closest to Ninia: centre of the screen, enemies from both sides, two buttons. Simple controls, deep timing, enemy types that each need their own answer | |
| Archero | Mobile roguelike with a skill pick after each wave: first 5 minutes, skill cards, energy and gear | |
| Vampire Survivors / Survivor.io | Why "one more run" works: constant upgrades, feeling stronger, unlocks between runs | |
| Brotato | Short waves with a shop between them; many builds from simple parts | |
| Hades | How buffs (boons) are offered, and how dying still feels like progress | |
| Fruit Ninja | Hit feel from a tap or swipe: slicing, sound, juicy effects | |

What to note for each game:
1. First 5 minutes: how it teaches without text, when you first feel strong.
2. Hit feel: sound, screen shake, pauses, effects.
3. Buff and upgrade screens: how choices are shown, how rarity is marked.
4. Why you come back: daily rewards, unlocks, goals.
5. Monetization: where the ads are, what's sold, what annoyed you.
6. What you'd do differently in Ninia.

## Features (in the prototype)

### Combat
- Tap to strike toward a spot (right-click on PC). No swipe strikes: at this scale tapping is more precise.
- The hit area is a wedge set by the weapon; a ring shows the weapon's reach.
- Heavy strike: hold still briefly and it starts charging; it aims at your finger with a preview. Release once
  charged to strike; release earlier or on the ninja to cancel. Hits everything in the area, breaks shields, stuns, knocks back. Has a cooldown.
- Throw: press on an enemy in reach and drag sideways. Flings it into others. Has a cooldown.
- Combos: repeat the same direction for growing damage, or reverse for bonus damage.
- Knockback groups enemies toward the middle of the strike.
- Hit feel: hitstop, screen shake, damage numbers.

### Weapons
- Six weapons, switched with boxes at the bottom: Sword, Sweep, Spear, Whirlwind (melee), Staff and Sniper
  (ranged: a projectile with its own speed, so you lead moving targets).
  - Staff: 3 sleep bolts; a sleeping enemy stops until the time runs out or it takes damage.
  - Sniper: one huge shot that breaks shields, then a 30 s reload.
- Gun-style hits and reload. Weapons you aren't holding reload in the background; tap the held one to reload it.

### Enemies
- Slime: basic.
- Skeleton: has a shield, barely moves from knockback. Throws and heavy strikes break the shield.
- Shark: fast.
- Wasp: zigzags.
- Mole: underground, pops up.
- Charger: warns, then dashes.
- Boss every 5th wave, in 3 phases: charge, dig and summon, enrage.

### Run structure (roguelike)
- Waves made of 11 learnable patterns (formation, timing and an intended answer), picked at random
  (`docs/PATTERNS.md`). Later waves have more patterns with shorter gaps, so they overlap. Enemies get faster
  and hit harder every wave; HP grows only a little.
- New patterns are introduced one wave at a time with a hint in the wave banner.
- Markers at the screen edge show where enemies are about to come from.
- Heal 20% of max HP after each wave.
- After each wave, pick 1 of 3 buffs (12 buffs, they stack). Each offer has a 20% chance to be strong (x2).
  Buffs add up and each has a cap; capped buffs aren't offered any more.
- Waves stop getting harder at wave 20.

### Progress (kept between runs)
- Coins come from progress, not from every kill: each cleared wave (2 for wave 1, +1 per later wave) and the
  boss (20). Shown in the HUD and on the game over screen. Nothing to spend them on yet (see Unlocks screen).
- Coin rush after each boss wave: golden runners cross the screen without attacking; tap them before they
  escape (4 coins each). A breather after the boss that still takes aim.
- Best wave and best score.
- One JSON save file with a version number (`ProtoSave.cs`). Saved after each wave, at game over and when the
  app goes to the background.

### Tools
- Editor: N skips a wave. Menu: reset the save, show the save file.
- Menu: build and install on the phone.

## To do by hand
- Redesign the patterns so each has exactly one answer that works (now most can be beaten several ways).
  Table of patterns, enemies, answers and waves: `docs/PATTERNS.md`.

## Planned (in order)
1. Bestiary: a list of every enemy type you've defeated, with kill counts. Undefeated ones show as "???".
2. Unlocks screen: spend coins on weapons, skins and starting buffs.
3. Achievements, e.g. reach wave 10, kill a boss, throw 50 enemies. They give coins or unlocks.

## Ideas (not decided)

### Progression and goals
- Unlock new enemies or bosses through achievements: harder runs that pay more.
- Bestiary entries unlock a short description or lore, and a bonus (e.g. +5% damage against that enemy)
  after N kills.
- Campaign mode: levels made of a wave setup, enemy buffs and a goal. Shares the wave system with the roguelike.
- Run structure, e.g. 15 waves with 3 bosses and an ending.
- Daily challenge run with a fixed seed.

### Buffs and run variety
- Rare buffs that change how you play: strikes leave fire, every 5th hit is a free heavy strike,
  thrown enemies explode, reloading sends out a shockwave.
- More buff tiers on top of strong (x2), e.g. legendary x3 or buffs that change how you play.

### Patterns
- Pattern book next to the bestiary: patterns you've met, with their hint and how often you cleared them.
- More patterns that combine enemy types, each with a single clear answer.
- Pattern "mastery": clear one without taking damage for a small reward.

### Enemies
- Elite modifiers that reuse art: armored, fast, splits on death, shielded, regenerating.
- Ranged enemy whose shots you can strike back.
- Teleporter: blinks to another side.
- Jumper: can't be hit in the air.
- More bosses.

### Controls and settings
- Weapon loadout: take 2–3 weapons into a run (chosen at the start or found during it) instead of all six.
  Fewer boxes on a small screen and less switching mid-fight; the rest stay as unlockable content.
- Setting to hide the range ring.

### Other games
- A separate, simpler swipe game: 4 directions, 4 kinds of swipe, easy to learn (closer to the original
  Ninia). Swipes fit it better than this game, where tapping is more precise. Maybe prototype and test it later.

### UI
- Design the UI in Figma before building it: HUD, buff cards, weapon boxes, menus. Decide later.

### Feel
- Slash animation, hit sounds, death effects, music.

### Business (later, after combat is fun)
- Ads and in-app purchases without pay-to-win, and how to protect against hacked builds.
