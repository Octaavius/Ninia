# Ninia — wave patterns

A **wave** is made of **patterns** picked at random until the wave's budget is used. A pattern is a learnable
group of enemies: a set formation and timing, coming from a random direction (sometimes mirrored).
Each pattern should have an **answer**: the way to beat it. A new pattern is introduced in its first wave,
with its hint in the wave banner.

Code: `Assets/Scripts/Prototype/ProtoPatterns.cs`. Keep this table in sync with it.

**Goal (not reached yet):** every pattern has exactly one answer that works, so you must recognise the
pattern and pick the right move, like in a martial art. Now most patterns can be beaten in several ways.
See the to-do list in `FEATURES.md`.

| Pattern | Enemies | Answer (intended) | First wave |
|---|---|---|---|
| Scattered | 3 slimes from different sides, 0.8 s apart | Strike each one as it comes | 1 |
| Column | 4 slimes in a line from one side, 0.5 s apart | Same direction again: repeat combo | 1 |
| Pincer | 2 slimes from opposite sides at once | One side, then the opposite: reverse bonus | 1 |
| Swarm | 4 wasps (zigzag) from one side | A wide weapon (Sweep) catches them all | 2 |
| Shield Pair | 2 skeletons (shield) side by side | Throw one into the other to break both shields | 3 |
| Escort | Skeleton, then 2 slimes behind it | Throw a slime into the skeleton | 4 |
| Shark Pincer | 2 sharks (fast) from opposite sides at once | React fast to both sides | 4 |
| Ring | 6 slimes from all sides at once | Whirlwind or a heavy strike | 6 |
| Ambush | 3 moles from different sides | Wait for them to come up; mounds can't be hit | 6 |
| Ram | Charger with 2 slimes beside it | Stun or knock the charger during its red warning | 8 |
| Shield Wall | 3 skeletons side by side | One heavy strike breaks all three shields | 9 |

## Enemies

| Enemy | What it does | Threat (budget) |
|---|---|---|
| Slime | Walks straight in | 1 |
| Wasp | Zigzags in, fast and weak | 0.75 |
| Skeleton | Shield blocks normal strikes; takes 40% knockback. Throws and heavy strikes break the shield | 2 |
| Shark | Fast, weak | 1.5 |
| Mole | Travels underground (can't be hit), pops up next to the ninja, digs again | 2 |
| Charger | Stops, shows a red warning line, dashes for a big hit | 3 |
| Boss | Every 5th wave, alone. Charges; below 60% digs and summons slimes; below 30% enraged | — |
| Golden runner | Only in the coin rush after a boss wave. Crosses the screen past the ninja, never attacks, dies to any damaging hit (4 coins; a Staff bolt only puts it to sleep), escapes otherwise | — |

## Wave scaling

| | Value |
|---|---|
| Last wave that gets harder | 20: from then on every wave is like wave 20 (`lastHarderWave`) |
| Budget | 6, +1.5 per wave |
| Gap between patterns | 3.5 s, −0.2 s per wave, at least 0.8 s |
| Enemy HP | +4% per wave |
| Enemy speed | +2% per wave (×1.38 at wave 20) |
| Enemy contact damage | +3% per wave (×1.57 at wave 20) |
| Enemies alive at once | at most 20 (the wave waits) |
| Heal after a wave | 20% of max HP |
