using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NiniaPrototype
{
    /// <summary>
    /// Combat prototype: builds everything from code, so the scene only needs a camera and this component.
    /// Create the scene with the menu item Ninia > Create Combat Prototype Scene.
    /// Every tuning value is a public field: change them in the Inspector during Play mode.
    /// A run is a series of waves (roguelike): after each cleared wave the game pauses and offers
    /// a choice of buffs (ProtoBuffs.cs), then the next, bigger wave starts.
    /// Coins (kept between runs, ProtoSave.cs): for each cleared wave (more for later waves), for the boss, and
    /// for golden runners caught in the coin rush that follows each boss wave. Normal enemies give none.
    /// </summary>
    public class ProtoGame : MonoBehaviour
    {
        public static ProtoGame Instance { get; private set; }

        [Header("Sprites (optional: plain circles are drawn when empty)")]
        public Sprite ninjaSprite;
        public Sprite slimeSprite;
        public Sprite skeletonSprite;
        public Sprite sharkSprite;
        public Sprite bossSprite;

        [Header("Camera")]
        [Tooltip("The camera zooms out until at least this much is visible left and right of the ninja.")]
        public float minHalfWidth = 3.5f;
        public float minOrthoSize = 5f;
        public Color backgroundColor = new Color(0.12f, 0.12f, 0.16f);

        [Header("Waves (sizes and speed are on the spawner)")]
        [Tooltip("Buffs offered after each cleared wave.")]
        public int buffChoices = 3;
        [Tooltip("Chance for each offered buff to be strong: its effect multiplied by strongBuffStrength.")]
        [Range(0f, 1f)] public float strongBuffChance = 0.2f;
        public float strongBuffStrength = 2f;
        [Tooltip("Seconds between picking a buff and the first enemy of the next wave.")]
        public float waveStartDelay = 1.5f;
        [Tooltip("After each cleared wave the ninja heals this fraction of max HP.")]
        [Range(0f, 1f)] public float healAfterWave = 0.2f;
        [Tooltip("Extra seconds the wave banner stays when it introduces a new pattern.")]
        public float newPatternBannerTime = 3f;

        [Header("Coins (kept between runs)")]
        [Tooltip("Coins for clearing wave 1; each later wave gives coinsPerWaveGrowth more.")]
        public int coinsFirstWave = 2;
        public int coinsPerWaveGrowth = 1;
        [Tooltip("Coin rush after each boss wave: this many golden runners (0 = no coin rush).")]
        public int coinRushRunners = 8;
        [Tooltip("Seconds over which the coin rush's runners appear.")]
        public float coinRushTime = 10f;
        public int coinsPerGolden = 4;

        /// <summary>Fighting a wave, choosing a buff after one (game paused), or dead.</summary>
        public enum RunState { Fighting, ChoosingBuff, GameOver }

        public ProtoNinja Ninja { get; private set; }
        public ProtoInput PlayerInput { get; private set; }
        public ProtoSpawner Spawner { get; private set; }
        public readonly List<ProtoEnemy> Enemies = new();

        public int Score { get; private set; }
        public int Kills { get; private set; }
        /// <summary>Coins earned this run. They go into the save as soon as they're earned, so dying loses none.</summary>
        public int RunCoins { get; private set; }
        public float Elapsed { get; private set; }
        public RunState State { get; private set; }
        public bool IsOver => State == RunState.GameOver;
        public bool IsFighting => State == RunState.Fighting;
        public int Wave => Spawner.Wave;
        /// <summary>What the boss summons.</summary>
        public ProtoEnemyType SummonType { get; private set; }

        List<BuffOffer> offeredBuffs = new();
        float waveBannerUntil;
        string newPatternsText; // under the wave banner: patterns appearing for the first time this wave
        bool newBestWave;       // shown on the game over screen

        public Sprite WhiteSprite { get; private set; }
        public Sprite CircleSprite { get; private set; }
        public Material SpriteMaterial { get; private set; }

        public Vector2 ArenaHalfExtents => new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);

        Camera cam;
        Vector3 camBasePos = new Vector3(0f, 0f, -10f);
        float shake;
        bool hitstopActive;

        class FloatingText
        {
            public Vector3 world;
            public string text;
            public Color color;
            public float size;
            public float age;
        }

        readonly List<FloatingText> floatingTexts = new();
        const float FloatingTextLife = 0.7f;
        const float HudHeight = 110f;       // top HUD, in GUI units (see GuiScale)
        const float WeaponBarHeight = 110f; // weapon boxes at the bottom, in GUI units

        GUIStyle labelStyle, rightLabelStyle, smallStyle, bigStyle, buttonStyle, floatStyle;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep; // the phone shouldn't dim during a fight
            Time.timeScale = 1f;

            SpriteMaterial = new Material(Shader.Find("Sprites/Default"));
            WhiteSprite = MakeSquareSprite();
            CircleSprite = MakeCircleSprite(128);

            cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backgroundColor;
            cam.transform.SetPositionAndRotation(camBasePos, Quaternion.identity);
            UpdateCameraSize();

            PlayerInput = gameObject.AddComponent<ProtoInput>();

            Ninja = new GameObject("Ninja").AddComponent<ProtoNinja>();
            Ninja.Init(this);
            PlayerInput.Tapped += Ninja.OnTap;
            PlayerInput.HeavyReleased += Ninja.OnHeavy;
            PlayerInput.Dragged += Ninja.OnDrag;

            Spawner = gameObject.AddComponent<ProtoSpawner>();
            EnemySet enemies = DefaultEnemies();
            SummonType = enemies.slime;
            Spawner.Init(this, ProtoPatterns.Default(enemies), BossType());
            BeginWave(1);
        }

        void BeginWave(int wave)
        {
            State = RunState.Fighting;
            Time.timeScale = 1f;
            Spawner.StartWave(wave, waveStartDelay);
            waveBannerUntil = Time.time + waveStartDelay + 0.5f;
            // Introduce this wave's new patterns: name and how to beat them. Shown longer, so there's time to read.
            newPatternsText = null;
            foreach (SpawnPattern p in Spawner.NewPatterns)
                newPatternsText = (newPatternsText == null ? "" : newPatternsText + "\n") + $"New: {p.name}. {p.hint}";
            if (newPatternsText != null) waveBannerUntil += newPatternBannerTime;
        }

        void SkipWave()
        {
            foreach (ProtoEnemy e in Enemies.ToArray())
                if (e != null) Destroy(e.gameObject);
            Enemies.Clear();
            Spawner.SkipRemaining();
        }

        /// <summary>Coins for clearing this wave: grows with the wave, so going further pays more.</summary>
        public int WaveCoins(int wave) => coinsFirstWave + coinsPerWaveGrowth * (wave - 1);

        void OnWaveCleared()
        {
            if (Spawner.IsCoinRush)
            {
                ShowBuffChoice(); // the rush is over; its coins came per runner
                return;
            }

            Ninja.Heal(Ninja.MaxHp * healAfterWave);
            AddCoins(WaveCoins(Wave), Ninja.transform.position + Vector3.up * 1.4f);

            if (Spawner.IsBossWave && coinRushRunners > 0)
            {
                // Breather and reward after the boss: golden runners cross the screen; catch them for coins.
                Spawner.StartCoinRush(GoldenType(), coinRushRunners, coinRushTime, waveStartDelay);
                waveBannerUntil = Time.time + waveStartDelay + 1.5f;
                newPatternsText = "Tap the golden runners before they escape";
                return;
            }
            ShowBuffChoice();
        }

        void ShowBuffChoice()
        {
            State = RunState.ChoosingBuff;
            Time.timeScale = 0f;
            ProtoSave.Write();
            offeredBuffs = ProtoBuff.PickRandom(buffChoices, strongBuffChance, strongBuffStrength, Ninja.Mods);
        }

        void PickBuff(BuffOffer offer)
        {
            offer.buff.Take(Ninja, offer.strength);
            BeginWave(Wave + 1);
        }

        ProtoEnemyType BossType() => new()
        {
            name = "Boss", sprite = bossSprite, fallbackColor = new Color(0.7f, 0.3f, 0.9f), movement = MovementKind.Boss,
            hp = 350f, speed = 0.7f, radius = 0.9f, spriteSize = 2.2f, contactDamage = 20f, attackInterval = 1.2f,
            knockbackTaken = 0.2f, stunTaken = 0.4f, throwable = false, score = 300, coins = 20,
        };

        /// <summary>Coin rush runner: never attacks, dies to any damaging hit (Staff bolts only stop it), escapes if you're too slow.</summary>
        ProtoEnemyType GoldenType() => new()
        {
            name = "Golden", sprite = slimeSprite, tint = new Color(1f, 0.8f, 0.1f), fallbackColor = new Color(1f, 0.8f, 0.1f),
            movement = MovementKind.Runner, hp = 1f, speed = 3f, radius = 0.4f, spriteSize = 0.9f, contactDamage = 0f,
            score = 50, coins = coinsPerGolden, threat = 0f,
        };

        EnemySet DefaultEnemies() => new()
        {
            slime = new ProtoEnemyType { name = "Slime", sprite = slimeSprite, fallbackColor = new Color(0.4f, 0.85f, 0.4f),
                hp = 30f, speed = 1.3f, radius = 0.45f, contactDamage = 10f, score = 10, threat = 1f },
            // Shrugs off knockback: push it away and it's right back. Break the shield with a throw or a heavy strike.
            skeleton = new ProtoEnemyType { name = "Skeleton", sprite = skeletonSprite, fallbackColor = new Color(0.85f, 0.85f, 0.75f),
                hp = 45f, speed = 1.0f, radius = 0.45f, contactDamage = 15f, shield = true, knockbackTaken = 0.4f,
                score = 25, threat = 2f },
            shark = new ProtoEnemyType { name = "Shark", sprite = sharkSprite, fallbackColor = new Color(0.4f, 0.6f, 0.95f),
                hp = 18f, speed = 2.3f, radius = 0.4f, contactDamage = 12f, score = 15, threat = 1.5f },
            wasp = new ProtoEnemyType { name = "Wasp", sprite = sharkSprite, tint = new Color(1f, 0.85f, 0.2f), spriteSize = 0.9f,
                fallbackColor = new Color(1f, 0.85f, 0.2f), movement = MovementKind.Zigzag,
                hp = 15f, speed = 1.6f, radius = 0.35f, contactDamage = 8f, score = 15, threat = 0.75f },
            mole = new ProtoEnemyType { name = "Mole", sprite = slimeSprite, tint = new Color(0.7f, 0.5f, 0.3f),
                fallbackColor = new Color(0.6f, 0.4f, 0.25f), movement = MovementKind.Mole,
                hp = 25f, speed = 1.2f, radius = 0.45f, contactDamage = 12f, score = 20, threat = 2f },
            charger = new ProtoEnemyType { name = "Charger", sprite = skeletonSprite, tint = new Color(1f, 0.45f, 0.4f), spriteSize = 1.4f,
                fallbackColor = new Color(0.9f, 0.3f, 0.3f), movement = MovementKind.Charger,
                hp = 60f, speed = 0.8f, radius = 0.55f, contactDamage = 12f, score = 35, threat = 3f },
        };

        void Update()
        {
            UpdateCameraSize();
            PlayerInput.IgnoreTopPixels = HudHeight * GuiScale;
            PlayerInput.IgnoreBottomPixels = WeaponBarHeight * GuiScale;

            if (IsFighting)
            {
                Elapsed += Time.deltaTime;
                if (Spawner.AllSpawned && Enemies.Count == 0) OnWaveCleared();
            }

            // Editor shortcuts.
            for (int i = 0; i < Ninja.weapons.Length && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) SelectOrReload(i);
            if (IsOver && Input.GetKeyDown(KeyCode.R)) Restart();
#if UNITY_EDITOR
            if (IsFighting && Input.GetKeyDown(KeyCode.N)) SkipWave(); // testing only: jump to the next wave
#endif

            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 1.5f);
            cam.transform.position = camBasePos + (Vector3)(Random.insideUnitCircle * shake);

            for (int i = floatingTexts.Count - 1; i >= 0; i--)
            {
                floatingTexts[i].age += Time.unscaledDeltaTime;
                if (floatingTexts[i].age >= FloatingTextLife) floatingTexts.RemoveAt(i);
            }
        }

        void UpdateCameraSize()
        {
            cam.orthographicSize = Mathf.Max(minOrthoSize, minHalfWidth / cam.aspect);
        }

        public void OnEnemyKilled(ProtoEnemy enemy)
        {
            Enemies.Remove(enemy);
            Kills++;
            Score += enemy.Type.score;
            Ninja.Heal(Ninja.Mods.healPerKill);
            AddCoins(enemy.Type.coins, enemy.transform.position + Vector3.down * 0.4f);
        }

        /// <summary>Adds coins to this run and to the save (written to disk after each wave and at game over).</summary>
        void AddCoins(int amount, Vector2 where)
        {
            if (amount <= 0) return;
            RunCoins += amount;
            ProtoSave.Data.coins += amount;
            FloatText(where, $"+{amount}c", new Color(1f, 0.85f, 0.25f), 18f);
        }

        // The phone can close a paused app without warning: save whenever it goes to the background.
        void OnApplicationPause(bool paused)
        {
            if (paused) ProtoSave.Write();
        }

        void OnApplicationQuit() => ProtoSave.Write();

        public Vector2 ScreenToWorld(Vector2 screenPos) =>
            cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -camBasePos.z)) - (cam.transform.position - camBasePos);

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        public void Hitstop(float seconds)
        {
            if (!hitstopActive && IsFighting) StartCoroutine(HitstopRoutine(seconds));
        }

        IEnumerator HitstopRoutine(float seconds)
        {
            hitstopActive = true;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            if (IsFighting) Time.timeScale = 1f;
            hitstopActive = false;
        }

        public void FloatText(Vector2 world, string text, Color color, float size)
        {
            floatingTexts.Add(new FloatingText { world = world, text = text, color = color, size = size });
        }

        public void GameOver()
        {
            State = RunState.GameOver;
            Time.timeScale = 0f;

            SaveData save = ProtoSave.Data;
            save.runs++;
            newBestWave = Wave > save.bestWave;
            save.bestWave = Mathf.Max(save.bestWave, Wave);
            save.bestScore = Mathf.Max(save.bestScore, Score);
            ProtoSave.Write();
        }

        public void Restart()
        {
            foreach (ProtoEnemy e in Enemies.ToArray())
                if (e != null) Destroy(e.gameObject);
            Enemies.Clear();
            floatingTexts.Clear();
            Score = 0;
            Kills = 0;
            RunCoins = 0;
            Elapsed = 0f;
            Ninja.ResetState();
            BeginWave(1);
        }

        // ---------------------------------------------------------------- HUD

        static float GuiScale => Mathf.Min(Screen.width, Screen.height) / 540f;

        void OnGUI()
        {
            EnsureStyles();
            float s = GuiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;
            float h = Screen.height / s;

            // Floating texts (drawn first so the HUD stays on top).
            foreach (FloatingText ft in floatingTexts)
            {
                float t = ft.age / FloatingTextLife;
                Vector3 sp = cam.WorldToScreenPoint(ft.world + Vector3.up * (t * 0.6f));
                var c = ft.color;
                c.a = 1f - t * t;
                floatStyle.fontSize = Mathf.RoundToInt(ft.size);
                var rect = new Rect(sp.x / s - 100f, (Screen.height - sp.y) / s - 20f, 200f, 40f);
                GUI.color = new Color(0f, 0f, 0f, c.a * 0.8f);
                GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), ft.text, floatStyle);
                GUI.color = c;
                GUI.Label(rect, ft.text, floatStyle);
            }
            GUI.color = Color.white;

            // HP bar.
            float barW = w * 0.5f - 24f;
            var hpRect = new Rect(16f, 16f, barW, 28f);
            DrawRect(hpRect, new Color(0f, 0f, 0f, 0.6f));
            DrawRect(new Rect(hpRect.x, hpRect.y, hpRect.width * Mathf.Clamp01(Ninja.Hp / Ninja.MaxHp), hpRect.height), new Color(0.85f, 0.2f, 0.2f));
            GUI.Label(new Rect(hpRect.x + 8f, hpRect.y, hpRect.width, hpRect.height), $"HP {Mathf.CeilToInt(Ninja.Hp)}", labelStyle);

            // Wave and score.
            int enemiesLeft = Spawner.LeftToSpawn + Enemies.Count;
            GUI.Label(new Rect(w * 0.5f + 8f, 16f, w * 0.5f - 24f, 28f), (Spawner.IsCoinRush ? $"Coin rush: {enemiesLeft} left" : $"Wave {Wave}: {enemiesLeft} left") + $"  ·  Score {Score}", rightLabelStyle);

            // Heavy strike and throw status.
            string heavy = Ninja.HeavyCooldownLeft > 0f ? $"Heavy: {Ninja.HeavyCooldownLeft:0.0}s" : "Heavy: ready";
            string thrw = Ninja.ThrowCooldownLeft > 0f ? $"Throw: {Ninja.ThrowCooldownLeft:0.0}s" : "Throw: ready";
            GUI.Label(new Rect(16f, 52f, w * 0.5f - 24f, 48f), heavy + "\n" + thrw, statusStyle);

            // Coins (all saved coins, not only this run's).
            GUI.color = new Color(1f, 0.85f, 0.25f);
            GUI.Label(new Rect(w * 0.5f + 8f, 52f, w * 0.5f - 24f, 28f), $"Coins {ProtoSave.Data.coins}", rightLabelStyle);
            GUI.color = Color.white;

            // Help, just above the weapon boxes, in the first wave only.
            if (Wave == 1) GUI.Label(new Rect(16f, h - WeaponBarHeight - 112f, w - 32f, 104f),
                "Tap: strike toward the tap\n" +
                "Hold until the ring turns orange, release: heavy strike toward your finger (slide to aim)\n" +
                "Press on an enemy in reach and drag sideways: throw it\n" +
                "Next strike same way: repeat · opposite: reverse\n" +
                "Each swing uses a hit; empty weapons reload. Switch is instant, tap the held one to reload" +
                (Application.isMobilePlatform ? "" : " · PC: right-click = tap"),
                smallStyle);

            DrawWeaponBoxes(w, h);

            if (IsFighting && Time.time < waveBannerUntil)
            {
                GUI.Label(new Rect(0f, h * 0.3f, w, 60f), Spawner.IsCoinRush ? "COIN RUSH!" : Spawner.IsBossWave ? $"WAVE {Wave}: BOSS" : $"WAVE {Wave}", bigStyle);
                if (newPatternsText != null)
                    GUI.Label(new Rect(24f, h * 0.3f + 60f, w - 48f, 120f), newPatternsText, hintStyle);
            }

            ProtoEnemy boss = Spawner.Boss;
            if (boss != null && !boss.IsDead)
            {
                var bossRect = new Rect(w * 0.15f, HudHeight + 4f, w * 0.7f, 22f);
                DrawRect(bossRect, new Color(0f, 0f, 0f, 0.6f));
                DrawRect(new Rect(bossRect.x, bossRect.y, bossRect.width * Mathf.Clamp01(boss.Hp / boss.MaxHp), bossRect.height), new Color(0.7f, 0.3f, 0.9f));
                GUI.Label(bossRect, "BOSS", labelStyleCentered);
            }

            if (State == RunState.ChoosingBuff) DrawBuffChoice(w, h);

            if (IsOver)
            {
                DrawRect(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.6f));
                GUI.Label(new Rect(0f, h * 0.35f, w, 60f), "GAME OVER", bigStyle);
                GUI.Label(new Rect(0f, h * 0.35f + 60f, w, 40f), $"Wave {Wave}  ·  Score {Score}  ·  {Elapsed:0}s  ·  {Kills} kills", labelStyleCentered);
                SaveData save = ProtoSave.Data;
                GUI.Label(new Rect(0f, h * 0.35f + 92f, w, 40f),
                    (newBestWave ? "New best wave!  ·  " : $"Best wave {save.bestWave}  ·  ") +
                    $"+{RunCoins} coins  ·  {save.coins} total", labelStyleCentered);
                if (GUI.Button(new Rect(w / 2f - 110f, h * 0.35f + 140f, 220f, 56f), "Restart", buttonStyle))
                    Restart();
            }
        }

        GUIStyle labelStyleCentered, hintStyle, statusStyle, boxNameStyle, buffStyle;

        void DrawBuffChoice(float w, float h)
        {
            DrawRect(new Rect(0f, 0f, w, h), new Color(0f, 0f, 0f, 0.7f));
            const float cardH = 84f, gap = 12f;
            float cardW = Mathf.Min(w - 48f, 440f);
            float top = h * 0.5f - (offeredBuffs.Count * (cardH + gap)) * 0.5f;

            GUI.Label(new Rect(0f, top - 110f, w, 60f), $"WAVE {Wave} CLEARED", bigStyle);
            GUI.Label(new Rect(0f, top - 52f, w, 36f), "Choose a buff", labelStyleCentered);

            for (int i = 0; i < offeredBuffs.Count; i++)
            {
                BuffOffer b = offeredBuffs[i];
                float n = Ninja.Mods.Taken(b.buff);
                string owned = n <= 0f ? "" : b.buff.maxStrength > 0f ? $"  ({n:0}/{b.buff.maxStrength:0})" : $"  (x{n:0})";
                string strong = b.IsStrong ? $"<color=#FFC83C><b>STRONG x{b.strength:0}</b></color>  " : "";
                var card = new Rect((w - cardW) * 0.5f, top + i * (cardH + gap), cardW, cardH);
                // Strong offers get a gold frame.
                if (b.IsStrong) DrawRect(new Rect(card.x - 3f, card.y - 3f, card.width + 6f, card.height + 6f), new Color(1f, 0.78f, 0.24f));
                if (GUI.Button(card, $"{strong}<b>{b.buff.name}</b>{owned}\n{b.Description}", buffStyle))
                {
                    PickBuff(b);
                    break; // the list changed
                }
            }
        }

        void DrawWeaponBoxes(float w, float h)
        {
            int n = Ninja.weapons.Length;
            const float gap = 8f;
            float boxW = (w - 32f - gap * (n - 1)) / n;
            float boxH = WeaponBarHeight - 24f;
            float y = h - WeaponBarHeight + 8f;

            for (int i = 0; i < n; i++)
            {
                var box = new Rect(16f + i * (boxW + gap), y, boxW, boxH);
                bool selected = i == Ninja.weaponIndex;
                bool reloading = Ninja.IsReloading(i);

                if (selected) DrawRect(new Rect(box.x - 3f, box.y - 3f, box.width + 6f, box.height + 6f), new Color(1f, 0.85f, 0.3f));
                DrawRect(box, reloading ? new Color(0.1f, 0.12f, 0.25f, 0.9f) : new Color(0.15f, 0.15f, 0.2f, 0.9f));

                boxNameStyle.normal.textColor = reloading ? new Color(0.6f, 0.75f, 1f) : Ninja.weapons[i].color;
                GUI.Label(new Rect(box.x, box.y + 6f, box.width, 26f), $"{i + 1}. {Ninja.weapons[i].name}", boxNameStyle);
                GUI.Label(new Rect(box.x, box.y + 30f, box.width, 20f),
                    reloading ? "RELOADING" : $"{Ninja.HitsLeft(i)}/{Ninja.MaxHits(i)}", boxNameStyle);

                // Hits left, or reload progress while empty.
                var bar = new Rect(box.x + 8f, box.yMax - 18f, box.width - 16f, 10f);
                DrawRect(bar, new Color(0f, 0f, 0f, 0.6f));
                if (reloading)
                    DrawRect(new Rect(bar.x, bar.y, bar.width * Ninja.Reload01(i), bar.height), new Color(0.4f, 0.6f, 1f));
                else
                {
                    float d = Ninja.Hits01(i);
                    DrawRect(new Rect(bar.x, bar.y, bar.width * d, bar.height), Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.3f, 0.9f, 0.4f), d));
                }

                if (GUI.Button(box, GUIContent.none, GUIStyle.none)) SelectOrReload(i);
            }
        }

        /// <summary>Picks a weapon; picking the one already held reloads it.</summary>
        void SelectOrReload(int i)
        {
            if (i == Ninja.weaponIndex) Ninja.Reload(i);
            else Ninja.SelectWeapon(i);
        }

        void EnsureStyles()
        {
            if (labelStyle != null) return;
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            labelStyle.normal.textColor = Color.white;
            labelStyleCentered = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };
            hintStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.UpperCenter, wordWrap = true };
            rightLabelStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.UpperRight };
            smallStyle = new GUIStyle(labelStyle) { fontSize = 15, fontStyle = FontStyle.Normal, alignment = TextAnchor.LowerLeft, wordWrap = true };
            smallStyle.normal.textColor = new Color(1f, 1f, 1f, 0.6f);
            bigStyle = new GUIStyle(labelStyle) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
            floatStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };
            statusStyle = new GUIStyle(labelStyle) { fontSize = 17, alignment = TextAnchor.UpperLeft };
            buffStyle = new GUIStyle(GUI.skin.button) { fontSize = 20, richText = true, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            boxNameStyle = new GUIStyle(labelStyle) { fontSize = 16, alignment = TextAnchor.UpperCenter, clipping = TextClipping.Clip };
        }

        static void DrawRect(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        // ---------------------------------------------------------------- generated sprites

        static Sprite MakeSquareSprite()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f); // 1x1 world units
        }

        static Sprite MakeCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d) * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size); // 1 world unit across
        }
    }
}
