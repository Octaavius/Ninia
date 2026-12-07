# Ninia — features and ideas

Three lists:
- **Features:** in the prototype now.
- **Planned:** agreed, in order.
- **Ideas:** not decided yet. Filter them regularly: move an idea to Planned, or drop it, with a short reason.

Keep the game small. Before planning a new feature, check it doesn't duplicate an existing one or add a control
the player has to learn without a good reason.

## Features (in the prototype)

### Combat
- Strike in any direction: swipe, tap toward a spot, or right-click on PC.
- The hit area is a wedge set by the weapon; a ring shows the weapon's reach.
- Heavy strike: hold still to charge, drag to aim with a preview, release. Hits everything in the area, breaks
  shields, stuns, knocks back. Has a cooldown.
- Throw: hit an enemy, then bend the swipe about 90° without lifting. Flings it into others. Has a cooldown.
- Chained strikes: bending a swipe strikes again, at most 2 times per touch.
- Combos: repeat the same direction for growing damage, or reverse for bonus damage.
- Knockback groups enemies toward the middle of the strike.
- Hit feel: hitstop, screen shake, damage numbers.

### Weapons
- Four weapons, switched with boxes at the bottom: Sword, Sweep, Spear, Whirlwind.
- Gun-style hits and reload. Weapons you aren't holding reload in the background; tap the held one to reload it.

### Enemies
- Slime: basic.
- Skeleton: has a shield.
- Shark: fast.
- Wasp: zigzags.
- Mole: underground, pops up.
- Charger: warns, then dashes.
- Boss every 5th wave, in 3 phases: charge, dig and summon, enrage.

### Run structure (roguelike)
- Waves that grow in size, speed and enemy HP.
- After each wave, pick 1 of 3 buffs (11 buffs, they stack).

### Tools
- Editor: N skips a wave.
- Menu: build and install on the phone.

## Planned (in order)
1. Tap-first controls. Tap strikes; hold and release does a heavy strike toward the finger; throw by tap
   and drag. Swipes keep working. *(From phone testing: swiping in any direction is awkward on a small screen.)*
2. Gentler difficulty curve, so a decent run lasts 10–15 waves.
3. Coins and saving: coins kept between runs, one versioned JSON save file.
4. Rare golden enemy: runs away instead of attacking; catch it for coins.
5. Bestiary: a list of every enemy type you've defeated, with kill counts. Undefeated ones show as "???".
6. Unlocks screen: spend coins on weapons, skins and starting buffs.
7. Achievements, e.g. reach wave 10, kill a boss, throw 50 enemies. They give coins or unlocks.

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
- Buff rarity tiers (common, rare, legendary).

### Enemies
- Elite modifiers that reuse art: armored, fast, splits on death, shielded, regenerating.
- Ranged enemy whose shots you can swipe back.
- Teleporter: blinks to another side.
- Jumper: can't be hit in the air.
- More bosses.

### Controls and settings
- Setting to hide the range ring.
- Setting to switch off swipe strikes (tap only) or tap strikes.

### Feel
- Slash animation, hit sounds, death effects, music.

### Business (later, after combat is fun)
- Ads and in-app purchases without pay-to-win, and how to protect against hacked builds.
