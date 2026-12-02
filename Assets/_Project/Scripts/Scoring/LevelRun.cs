using System;
using System.Collections.Generic;
using Project.Combat;
using Project.Enemies;
using Project.Player;
using Project.Tutorial;
using Project.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project.Scoring
{
    // tracks the score for one run of a level
    // starts itself when a level with a player loads, ends at the exit
    public class LevelRun : MonoBehaviour
    {
        private static readonly Dictionary<string, int> deathsByScene = new Dictionary<string, int>();

        private readonly HashSet<BaseEnemy> knownEnemies = new HashSet<BaseEnemy>();
        private readonly HashSet<BaseEnemy> slain = new HashSet<BaseEnemy>();
        private readonly List<string> details = new List<string>();

        private PlayerMovement player;
        private Health playerHealth;
        private StyleHud hud;
        private ResultsView results;
        private TitleDrop title;
        private string sceneName;
        private float clock;
        private float woundsTaken;
        private bool clockStarted;
        private bool finished;
        private float lastSwapTime = float.NegativeInfinity;
        private float lastKillTime = float.NegativeInfinity;
        private int killChain;

        public static LevelRun Instance { get; private set; }

        public event Action<DeedReport> DeedDone;

        public ScoringConfig Config { get; private set; }
        public ScoringConfig.Level Level { get; private set; }
        public WorldTheme Theme => Level.theme;
        public StyleMeter Meter { get; private set; }
        public bool HasNextLevel => !string.IsNullOrEmpty(Level.nextScene) && Application.CanStreamedLevelBeLoaded(Level.nextScene);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            deathsByScene.Clear();
        }

        // start a run on every scene load
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryBegin();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryBegin();

        // only if the scene has a player and the level is in the config
        private static void TryBegin()
        {
            if (Instance != null) return;

            PlayerMovement found = FindFirstObjectByType<PlayerMovement>();
            if (found == null) return;

            ScoringConfig config = Resources.Load<ScoringConfig>(ScoringConfig.ResourcePath);
            if (config == null)
            {
                Debug.LogWarning("LevelRun: no ScoringConfig found at Resources/" + ScoringConfig.ResourcePath);
                return;
            }

            string scene = found.gameObject.scene.name;
            ScoringConfig.Level level = config.FindLevel(scene);
            if (level.theme == null || !level.theme.IsValid)
            {
                Debug.LogWarning("LevelRun: no valid WorldTheme set up for scene " + scene);
                return;
            }

            new GameObject("LevelRun").AddComponent<LevelRun>().Setup(config, level, found, scene);
        }

        // make the style meter and hook into all the events
        private void Setup(ScoringConfig config, ScoringConfig.Level level, PlayerMovement owner, string scene)
        {
            Instance = this;
            Config = config;
            Level = level;
            player = owner;
            sceneName = scene;
            playerHealth = owner.GetComponent<Health>();
            Meter = new StyleMeter(config, level.theme.Tiers.Count);

            foreach (BaseEnemy enemy in FindObjectsByType<BaseEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                knownEnemies.Add(enemy);

            if (playerHealth != null)
            {
                playerHealth.Damaged += OnPlayerHurt;
                playerHealth.Died += OnPlayerDied;
            }

            CombatFeed.Hit += OnEnemyHit;
            CombatFeed.Killed += OnEnemyKilled;
            CombatFeed.ArenaCleared += OnArenaCleared;
            ActionFeed.Raised += OnAction;

            hud = owner.GetComponentInChildren<StyleHud>(true);
            results = owner.GetComponentInChildren<ResultsView>(true);
            title = owner.GetComponentInChildren<TitleDrop>(true);
            if (hud != null) hud.Bind(this);
            else Debug.LogWarning("LevelRun: no StyleHud found in the player's HUD canvas");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (playerHealth != null)
            {
                playerHealth.Damaged -= OnPlayerHurt;
                playerHealth.Died -= OnPlayerDied;
            }

            CombatFeed.Hit -= OnEnemyHit;
            CombatFeed.Killed -= OnEnemyKilled;
            CombatFeed.ArenaCleared -= OnArenaCleared;
            ActionFeed.Raised -= OnAction;
        }

        // timer and the style meter
        void Update()
        {
            if (finished || player == null || Time.timeScale <= 0f) return;

            if (!clockStarted) clockStarted = player.MovementLocked || player.HorizontalVelocity.sqrMagnitude > 0.25f;
            if (clockStarted) clock += Mathf.Min(Time.unscaledDeltaTime, Time.maximumDeltaTime);

            Meter.Tick(Time.deltaTime);
        }

        // remember when we swapped weapons for the quick swap bonus
        private void OnAction(PlayerAction action, UnityEngine.Object source)
        {
            if (action == PlayerAction.SwapWeapon) lastSwapTime = Time.time;
        }

        // getting hit breaks the combo
        private void OnPlayerHurt(float amount, Vector3 point, Vector3 direction)
        {
            if (finished) return;
            woundsTaken += amount;
            Meter.TakeWound(amount);
        }

        private void OnPlayerDied()
        {
            deathsByScene.TryGetValue(sceneName, out int deaths);
            deathsByScene[sceneName] = deaths + 1;
        }

        private void OnEnemyHit(HitReport hit)
        {
            if (finished || hit.Source == HitSource.None) return;
            Meter.AddHeat(Mathf.Min(hit.Damage, Config.MaxDamageCounted) * Config.HeatPerDamage);
        }

        // points for kills, more for style and multikills
        private void OnEnemyKilled(HitReport hit)
        {
            if (finished) return;

            knownEnemies.Add(hit.Enemy);
            if (!slain.Add(hit.Enemy)) return;

            Deed method = Deeds.FromSource(hit.Source);
            if (method == Deed.None) return;

            details.Clear();
            int value = Config.ValueOf(method);
            string title = Theme.Label(method);
            bool colossal = hit.Enemy.IsColossal;

            if (colossal)
            {
                details.Add(title);
                title = Theme.Label(Deed.Colossus);
                value += Config.ValueOf(Deed.Colossus);
            }

            value += CollectModifiers(hit);
            value += CollectMultiKill();

            int gained = Meter.AwardKill(method, value, out bool isRepeat);
            bool major = colossal || killChain > 1 || method == Deed.SkullSnap || method == Deed.WallSnap;
            DeedDone?.Invoke(new DeedReport(title, string.Join("  +  ", details), gained, major, isRepeat));
        }

        // bonus for killing while dashing, sliding or in the air, or right after a swap
        private int CollectModifiers(HitReport hit)
        {
            int value = 0;

            if (hit.Source != HitSource.ShardZip)
            {
                if (player.IsDashing) value += AddDetail(Deed.Dashing);
                else if (player.IsSliding) value += AddDetail(Deed.Sliding);
                else if (!player.IsGrounded) value += AddDetail(Deed.Airborne);
            }

            float distance = Vector3.Distance(player.transform.position, hit.Point);
            bool ranged = hit.Source == HitSource.Pistol || hit.Source == HitSource.ShardThrow || hit.Source == HitSource.Stake;
            bool gun = hit.Source == HitSource.Pistol || hit.Source == HitSource.Shotgun;

            if (ranged && distance >= Config.LongRange) value += AddDetail(Deed.LongRange);
            else if (gun && distance <= Config.PointBlankRange) value += AddDetail(Deed.PointBlank);

            if (hit.Source != HitSource.Tripwire && Time.time - lastSwapTime <= Config.QuickSwapWindow)
            {
                value += AddDetail(Deed.QuickSwap);
                lastSwapTime = float.NegativeInfinity;
            }

            if (playerHealth != null && playerHealth.CurrentHealth <= playerHealth.MaxHealth * Config.LastStandHealth)
                value += AddDetail(Deed.LastStand);

            return value;
        }

        // kills close together count as a multikill
        private int CollectMultiKill()
        {
            killChain = Time.time - lastKillTime <= Config.MultiKillWindow ? killChain + 1 : 1;
            lastKillTime = Time.time;
            if (killChain < 2) return 0;

            details.Add($"{Theme.Label(Deed.MultiKill)} x{killChain}");
            return Config.ValueOf(Deed.MultiKill) * (killChain - 1);
        }

        private int AddDetail(Deed deed)
        {
            details.Add(Theme.Label(deed));
            return Config.ValueOf(deed);
        }

        private void OnArenaCleared()
        {
            if (finished) return;
            int gained = Meter.Award(Config.ValueOf(Deed.ArenaCleared));
            DeedDone?.Invoke(new DeedReport(Theme.Label(Deed.ArenaCleared), string.Empty, gained, true, false));
        }

        // level done, save the best and show the title then results
        public void Finish()
        {
            //Debug.Log("finished " + name);
            if (finished || player == null) return;
            if (playerHealth != null && playerHealth.IsDead) return;

            finished = true;
            deathsByScene.TryGetValue(sceneName, out int deaths);

            RunResult result = new RunResult
            {
                Theme = Theme,
                Level = Level,
                Time = clock,
                Wounds = woundsTaken,
                Renown = Meter.Renown,
                Kills = slain.Count,
                EnemyTotal = knownEnemies.Count,
                Deaths = deaths,
                LongestBraid = Meter.LongestBraid,
                PeakTier = Meter.PeakTier
            };

            result.Evaluate(Config);
            result.SaveBest(sceneName);

            FreezePlayer();
            Time.timeScale = 0f;

            if (title != null && Level.playTitleDrop) title.Play(() => ShowResults(result));
            else ShowResults(result);
        }

        private void ShowResults(RunResult result)
        {
            if (results != null) results.Show(this, result);
            else Debug.LogWarning("LevelRun: no ResultsView found in the player's HUD canvas");
        }

        // stop the player moving during the results
        private void FreezePlayer()
        {
            player.enabled = false;

            foreach (PlayerCamera view in player.GetComponentsInChildren<PlayerCamera>()) view.enabled = false;
            foreach (WeaponManager weapons in player.GetComponentsInChildren<WeaponManager>()) weapons.enabled = false;
            foreach (Weapon weapon in player.GetComponentsInChildren<Weapon>()) weapon.enabled = false;
            foreach (HudController playerHud in player.GetComponentsInChildren<HudController>()) playerHud.enabled = false;
        }

        // next level or restart
        public void LoadNext()
        {
            if (HasNextLevel) Load(Level.nextScene);
            else Restart();
        }

        public void Restart()
        {
            Load(sceneName);
        }

        private void Load(string target)
        {
            deathsByScene.Remove(sceneName);
            Time.timeScale = 1f;

            Scene active = SceneManager.GetActiveScene();
            if (target == active.name && active.buildIndex >= 0) SceneManager.LoadScene(active.buildIndex);
            else SceneManager.LoadScene(target);
        }
    }
}
