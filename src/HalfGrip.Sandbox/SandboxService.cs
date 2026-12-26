using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using HalfGrip.ModLoader;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HalfGrip.Sandbox
{
    public sealed class SandboxService
    {
        private static readonly Dictionary<UpgradeCategory, string[]> CategorySlots = new Dictionary<UpgradeCategory, string[]>
        {
            { UpgradeCategory.CHASSIS, new[] { "Aero" } },
            { UpgradeCategory.TIRES, new[] { "Tires" } },
            { UpgradeCategory.SERVO, new[] { "Servo" } },
            { UpgradeCategory.GUN, new[] { "Gun" } },
            { UpgradeCategory.ENGINE, new[] { "Engine" } },
            { UpgradeCategory.MEDIUM, new[] { "MediumSlot2", "MediumSlot" } },
            { UpgradeCategory.PASSIVE, new[] { "PassiveSlot" } },
            { UpgradeCategory.EXTERNAL, new[] { "ExternalSlot" } },
            { UpgradeCategory.TRANSMISSION, new[] { "ShifterSlot" } }
        };

        private readonly ModContext _ctx;
        private readonly SandboxConfig _cfg;

        // Live persistent stat multipliers (registered via Stats.Contribute*)
        public float TopSpeedMult = 1f;
        public float EnginePowerMult = 1f;
        public float BrakePowerMult = 1f;
        public float TireGripMult = 1f;
        public float DownforceMult = 1f;
        public float MassMult = 1f;
        public float WeaponDamageMult = 1f;
        public float BonusPellets = 0f;
        public float BonusHpRegen = 0f;
        public float BonusLifesteal = 0f;

        public bool InfiniteMoneyLock;
        public float InfiniteMoneyFloor = 99999f;
        public bool FreezeEnemies;
        public bool InvincibleEnemies;
        public float DesiredTimeScale = 1f;
        public bool TimeScaleActive;
        public bool TimeScaleKeepStep;
        public bool PausedBySandbox;

        private bool _statsHooked;
        private string _lastStatus = "";
        private float _lastStatusTime = -10f;
        private bool _cheatedBackupApplied;
        private bool _prevCheatsSaved;
        private bool _hadPrevCheatsSaved;

        private Dictionary<string, UpgradeComponent> _byId;
        private List<UpgradeComponent> _catalog;

        public string BackupDir => Path.Combine(_ctx.ModDirectory, "backups");
        public string LastStatus => (Time.unscaledTime - _lastStatusTime < 8f) ? _lastStatus : "";

        public SandboxService(ModContext ctx, SandboxConfig cfg)
        {
            _ctx = ctx;
            _cfg = cfg;
        }

        public void SetStatus(string msg)
        {
            _lastStatus = msg;
            _lastStatusTime = Time.unscaledTime;
            _ctx.Log.Info(msg);
        }

        public void HookLiveStats(Component owner)
        {
            if (_statsHooked || owner == null) return;
            _statsHooked = true;

            Stats.ContributeMultiplier(Stat.TopSpeed, () => TopSpeedMult, owner);
            Stats.ContributeMultiplier(Stat.EnginePower, () => EnginePowerMult, owner);
            Stats.ContributeMultiplier(Stat.BrakePower, () => BrakePowerMult, owner);
            Stats.ContributeMultiplier(Stat.TireGrip, () => TireGripMult, owner);
            Stats.ContributeMultiplier(Stat.DownForce, () => DownforceMult, owner);
            Stats.ContributeMultiplier(Stat.Mass, () => MassMult, owner);
            Stats.ContributeMultiplier(Stat.WeaponDamage, () => WeaponDamageMult, owner);
            Stats.ContributeBase(Stat.BulletsPerShot, () => BonusPellets, owner);
            Stats.ContributeBase(Stat.HpRegen, () => BonusHpRegen, owner);
            Stats.ContributeBase(Stat.Lifesteal, () => BonusLifesteal, owner);
        }

        public void ResetLiveStats()
        {
            TopSpeedMult = 1f;
            EnginePowerMult = 1f;
            BrakePowerMult = 1f;
            TireGripMult = 1f;
            DownforceMult = 1f;
            MassMult = 1f;
            WeaponDamageMult = 1f;
            BonusPellets = 0f;
            BonusHpRegen = 0f;
            BonusLifesteal = 0f;
        }

        public void MarkSandboxActionUsed()
        {
            if (!_cfg.achievementProtection) return;
            if (!Cheats.Saved)
            {
                if (!_hadPrevCheatsSaved)
                {
                    _prevCheatsSaved = Cheats.Saved;
                    _hadPrevCheatsSaved = true;
                }
                Cheats.Enabled = true;
                _cheatedBackupApplied = true;
            }
        }

        public void RestoreCheatsFlagOnUnload()
        {
            if (_cheatedBackupApplied && _hadPrevCheatsSaved && !_prevCheatsSaved)
            {
                // Leave cheatsEnabled as user chose; don't silently clear if AchievementProtection should persist tainted state.
                // Note: AchievementTracker also tracks achievement.cheatedRun automatically.
            }
        }

        public void Tick()
        {
            if (InfiniteMoneyLock && ShopManager.totalMoney < InfiniteMoneyFloor)
            {
                ShopManager.totalMoney = InfiniteMoneyFloor;
            }

            if (PausedBySandbox)
            {
                if (ModLoaderHost.Instance != null)
                {
                    TimeScale.Hold(ModLoaderHost.Instance, true);
                }
            }
            else if (TimeScaleActive)
            {
                if (DesiredTimeScale <= 1.0f)
                {
                    if (ModLoaderHost.Instance != null)
                    {
                        TimeScale.Hold(ModLoaderHost.Instance, false);
                        TimeScale.KeepStep = TimeScaleKeepStep;
                        TimeScale.Set(ModLoaderHost.Instance, Mathf.Clamp(DesiredTimeScale, 0.01f, 1f));
                    }
                }
                else
                {
                    if (ModLoaderHost.Instance != null)
                    {
                        TimeScale.Hold(ModLoaderHost.Instance, false);
                        TimeScale.Clear(ModLoaderHost.Instance);
                    }
                    Time.timeScale = DesiredTimeScale;
                    Time.fixedDeltaTime = TimeScaleKeepStep ? 0.02f : (0.02f / Mathf.Max(1f, DesiredTimeScale * 0.5f));
                }
            }

            var tm = FindTrackManager();
            if (tm != null)
            {
                if (InvincibleEnemies)
                {
                    tm.invincibleEnemies = true;
                }
                if (FreezeEnemies && tm.Enemies != null)
                {
                    for (int i = 0; i < tm.Enemies.Count; i++)
                    {
                        var e = tm.Enemies[i];
                        if (e != null && e.alive)
                        {
                            e.canMove = false;
                            if (e.carController != null && e.carController.rb != null)
                            {
                                e.carController.rb.linearVelocity = Vector3.zero;
                                e.carController.rb.angularVelocity = Vector3.zero;
                            }
                        }
                    }
                }
            }
        }

        public void SetTimeScale(float value)
        {
            DesiredTimeScale = Mathf.Clamp(value, 0.05f, 3.0f);
            PausedBySandbox = false;
            if (Mathf.Approximately(DesiredTimeScale, 1.0f))
            {
                ClearTimeScale();
                return;
            }
            TimeScaleActive = true;
            if (ModLoaderHost.Instance != null && DesiredTimeScale <= 1f)
            {
                TimeScale.Hold(ModLoaderHost.Instance, false);
                TimeScale.KeepStep = TimeScaleKeepStep;
                TimeScale.Set(ModLoaderHost.Instance, DesiredTimeScale);
            }
            else if (ModLoaderHost.Instance != null)
            {
                TimeScale.Hold(ModLoaderHost.Instance, false);
                TimeScale.Clear(ModLoaderHost.Instance);
                Time.timeScale = DesiredTimeScale;
            }
        }

        public void SetPaused(bool paused)
        {
            PausedBySandbox = paused;
            if (ModLoaderHost.Instance != null)
            {
                TimeScale.Hold(ModLoaderHost.Instance, paused);
            }
            if (!paused && TimeScaleActive)
            {
                SetTimeScale(DesiredTimeScale);
            }
        }

        public void ClearTimeScale()
        {
            DesiredTimeScale = 1f;
            TimeScaleActive = false;
            PausedBySandbox = false;
            TimeScaleKeepStep = false;
            if (ModLoaderHost.Instance != null)
            {
                TimeScale.Hold(ModLoaderHost.Instance, false);
                TimeScale.KeepStep = false;
                TimeScale.Clear(ModLoaderHost.Instance);
            }
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        public TrackManager FindTrackManager()
        {
            var tm = UnityEngine.Object.FindFirstObjectByType<TrackManager>();
            if (tm != null && tm.playerCarController != null)
            {
                return tm;
            }
            return null;
        }

        public MenuManager FindMenuManager() => UnityEngine.Object.FindFirstObjectByType<MenuManager>();

        public List<UpgradeComponent> GetCatalog()
        {
            if (_catalog != null && _catalog.Count > 0) return _catalog;
            _catalog = new List<UpgradeComponent>();
            _byId = new Dictionary<string, UpgradeComponent>(StringComparer.OrdinalIgnoreCase);
            var all = ItemCatalog.All;
            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    var item = all[i];
                    if (item == null) continue;
                    if (!_catalog.Contains(item))
                    {
                        _catalog.Add(item);
                    }
                    if (!string.IsNullOrEmpty(item.id))
                    {
                        _byId[item.id] = item;
                    }
                }
            }
            _catalog.Sort((a, b) =>
            {
                int cat = a.upgradeCategory.CompareTo(b.upgradeCategory);
                return cat != 0 ? cat : string.Compare(CleanItemName(a), CleanItemName(b), StringComparison.OrdinalIgnoreCase);
            });
            return _catalog;
        }

        public static string CleanItemName(UpgradeComponent u)
        {
            if (u == null) return "";
            string n = u.DisplayName;
            if (string.IsNullOrWhiteSpace(n)) n = u.Name;
            if (string.IsNullOrWhiteSpace(n)) n = u.name;
            return Regex.Replace(n, "<.*?>", "").Trim();
        }

        public List<UpgradeComponent> SavedInventory()
        {
            GetCatalog();
            var list = new List<UpgradeComponent>();
            string raw = SaveData.GetString("inventory");
            if (string.IsNullOrEmpty(raw)) return list;
            foreach (var part in raw.Split(','))
            {
                if (_byId != null && _byId.TryGetValue(part, out var u) && u != null)
                {
                    list.Add(u);
                }
            }
            return list;
        }

        public Dictionary<string, UpgradeComponent> SavedEquipped()
        {
            GetCatalog();
            var dict = new Dictionary<string, UpgradeComponent>();
            string raw = SaveData.GetString("equipped");
            if (string.IsNullOrEmpty(raw)) return dict;
            foreach (var part in raw.Split(','))
            {
                var kv = part.Split(':');
                if (kv.Length == 2 && _byId != null && _byId.TryGetValue(kv[1], out var u) && u != null)
                {
                    dict[kv[0]] = u;
                }
            }
            return dict;
        }

        public void GiveItem(UpgradeComponent upgrade, bool fitNow, int slotIndex = -1)
        {
            if (upgrade == null) return;
            MarkSandboxActionUsed();

            var eq = SavedEquipped();
            var inv = SavedInventory();
            bool hasSlot = CategorySlots.TryGetValue(upgrade.upgradeCategory, out var slotNames);
            var mm = FindMenuManager();
            var tm = FindTrackManager();

            if (eq.ContainsValue(upgrade))
            {
                SetStatus($"{CleanItemName(upgrade)} already equipped.");
                return;
            }

            bool wasInInv = inv.Remove(upgrade);
            if (mm != null)
            {
                if (!wasInInv)
                {
                    mm.AddToInventory(upgrade);
                }
                if (fitNow && hasSlot)
                {
                    mm.FitFromInventory(upgrade, slotIndex >= 0 ? slotIndex : 0);
                }
                SetStatus($"+ {CleanItemName(upgrade)}");
                return;
            }

            if (fitNow && hasSlot)
            {
                int idx = slotIndex;
                if (idx < 0 || idx >= slotNames.Length)
                {
                    idx = 0;
                    for (int i = 0; i < slotNames.Length; i++)
                    {
                        if (!eq.ContainsKey(slotNames[i])) { idx = i; break; }
                    }
                }
                eq.TryGetValue(slotNames[idx], out var prev);
                eq[slotNames[idx]] = upgrade;
                if (prev != null) inv.Add(prev);
                GameManager.SaveEquippedUpgrades(eq);
                GameManager.SaveInventory(inv);
                if (tm != null)
                {
                    LoadoutRefit.Swap(prev, upgrade, eq.Values);
                }
                SetStatus($"Fitted {CleanItemName(upgrade)} -> {slotNames[idx]}");
            }
            else
            {
                inv.Add(upgrade);
                GameManager.SaveInventory(inv);
                SetStatus($"+ Inventory: {CleanItemName(upgrade)}");
            }
        }

        public void RemoveItem(UpgradeComponent upgrade)
        {
            if (upgrade == null) return;
            var mm = FindMenuManager();
            if (mm != null)
            {
                if (mm.RemoveCard(upgrade)) SetStatus($"- {CleanItemName(upgrade)}");
                return;
            }

            var inv = SavedInventory();
            if (inv.Remove(upgrade))
            {
                GameManager.SaveInventory(inv);
                SetStatus($"- Inventory: {CleanItemName(upgrade)}");
                return;
            }

            var eq = SavedEquipped();
            string foundKey = null;
            foreach (var kv in eq)
            {
                if (kv.Value == upgrade) { foundKey = kv.Key; break; }
            }
            if (foundKey != null)
            {
                eq.Remove(foundKey);
                GameManager.SaveEquippedUpgrades(eq);
                if (FindTrackManager() != null)
                {
                    LoadoutRefit.Swap(upgrade, null, eq.Values);
                }
                SetStatus($"- Equipped: {CleanItemName(upgrade)}");
            }
        }

        public void GiveAllItems()
        {
            MarkSandboxActionUsed();
            var mm = FindMenuManager();
            if (mm != null)
            {
                mm.GiveEveryItem();
                SetStatus("Gave all items (shop reloaded).");
            }
            else
            {
                GameManager.SaveInventory(new List<UpgradeComponent>(GetCatalog()));
                SetStatus($"Added {GetCatalog().Count} items to inventory.");
            }
        }

        public void ClearAllItems()
        {
            var mm = FindMenuManager();
            if (mm != null)
            {
                mm.WipeItems();
                SetStatus("Cleared all items.");
                return;
            }
            var eq = SavedEquipped();
            GameManager.SaveEquippedUpgrades(new Dictionary<string, UpgradeComponent>());
            GameManager.SaveInventory(new List<UpgradeComponent>());
            if (FindTrackManager() != null)
            {
                foreach (var v in eq.Values)
                {
                    LoadoutRefit.Swap(v, null, Array.Empty<UpgradeComponent>());
                }
            }
            SetStatus("Cleared all items.");
        }

        public void ForceShopReroll(bool free)
        {
            var r = UnityEngine.Object.FindFirstObjectByType<Reroller>();
            if (r == null)
            {
                SetStatus("Only available in the shop.");
                return;
            }
            if (r.rerolling)
            {
                SetStatus("Already rolling.");
                return;
            }
            float before = ShopManager.totalMoney;
            if (free && before < ShopOffer.RerollCost)
            {
                ShopManager.totalMoney = ShopOffer.RerollCost;
            }
            r.Roll();
            if (free)
            {
                ShopManager.totalMoney = before;
            }
            SetStatus("Shop rerolled.");
        }

        public void AddMoney(float amount)
        {
            MarkSandboxActionUsed();
            var mm = FindMenuManager();
            if (mm != null)
            {
                mm.GiveMoney(amount);
            }
            else
            {
                ShopManager.totalMoney += amount;
            }
            SetStatus($"Money: {ShopManager.totalMoney:0.##}$");
        }

        public void SetMoney(float amount)
        {
            MarkSandboxActionUsed();
            float delta = amount - ShopManager.totalMoney;
            AddMoney(delta);
        }

        public void BoostPlayerCar(float deltaForwardSpeed)
        {
            var tm = FindTrackManager();
            if (tm == null || tm.playerCarController == null || tm.playerCarController.rb == null) return;
            var rb = tm.playerCarController.rb;
            rb.AddForce(tm.playerCarController.transform.forward * deltaForwardSpeed, ForceMode.VelocityChange);
            SetStatus($"Boosted +{deltaForwardSpeed:0} m/s");
        }

        public void UnflipPlayerCar()
        {
            var tm = FindTrackManager();
            if (tm == null || tm.playerCarController == null) return;
            var t = tm.playerCarController.transform;
            var rb = tm.playerCarController.rb;
            t.position += Vector3.up * 2f;
            t.rotation = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
            if (rb != null)
            {
                rb.position = t.position;
                rb.rotation = t.rotation;
                rb.angularVelocity = Vector3.zero;
            }
            SetStatus("Car unflipped.");
        }

        public void SpawnEnemies(int count)
        {
            var tm = FindTrackManager();
            if (tm == null || RunConfig.Instance == null)
            {
                SetStatus("Only in a race.");
                return;
            }
            MarkSandboxActionUsed();
            var roster = BuildRoster(tm);
            var benched = roster.FindAll(d => !IsRacing(tm, d.name));
            var spawned = new List<string>();

            for (int i = 0; i < count; i++)
            {
                string name;
                GameObject prefab;
                if (benched.Count > 0)
                {
                    int idx = UnityEngine.Random.Range(0, benched.Count);
                    name = benched[idx].name;
                    prefab = benched[idx].car;
                    benched.RemoveAt(idx);
                }
                else
                {
                    var template = roster[i % Math.Max(1, roster.Count)];
                    name = $"{template.name} #{UnityEngine.Random.Range(2, 99)}";
                    prefab = template.car;
                }
                tm.SpawnLateEnemy(name, prefab, 20f + 12f * i);
                spawned.Add(name);
            }
            SetStatus($"Spawned {spawned.Count}: {string.Join(", ", spawned)}");
        }

        public void SpawnNamedEnemy(string driverName)
        {
            var tm = FindTrackManager();
            if (tm == null) return;
            MarkSandboxActionUsed();
            var roster = BuildRoster(tm);
            var match = roster.Find(d => string.Equals(d.name, driverName, StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrEmpty(match.name)) return;
            string spawnName = IsRacing(tm, match.name) ? $"{match.name} #{UnityEngine.Random.Range(2, 99)}" : match.name;
            tm.SpawnLateEnemy(spawnName, match.car, 22f);
            SetStatus($"Spawned {spawnName}");
        }

        public List<string> GetRosterNames()
        {
            var tm = FindTrackManager();
            if (tm == null) return new List<string>();
            return BuildRoster(tm).Select(d => d.name).ToList();
        }

        private struct DriverDef { public string name; public GameObject car; }

        private static List<DriverDef> BuildRoster(TrackManager tm)
        {
            var list = new List<DriverDef>();
            if (RunConfig.Instance != null && RunConfig.Instance.devCars != null)
            {
                foreach (var dc in RunConfig.Instance.devCars)
                {
                    if (dc == null) continue;
                    var sc = dc.GetComponent<CarSkinController>();
                    if (sc != null && !string.IsNullOrEmpty(sc.carName) && !list.Exists(x => x.name == sc.carName))
                    {
                        list.Add(new DriverDef { name = sc.carName, car = dc });
                    }
                }
            }
            if (CarSkinController.enemyNames != null)
            {
                foreach (var n in CarSkinController.enemyNames)
                {
                    if (!string.IsNullOrEmpty(n) && !list.Exists(x => x.name == n))
                    {
                        list.Add(new DriverDef { name = n, car = tm.enemyCarPrefab });
                    }
                }
            }
            return list;
        }

        private static bool IsRacing(TrackManager tm, string name)
        {
            if (tm.Enemies == null) return false;
            foreach (var e in tm.Enemies)
            {
                if (e != null && e.skinController != null && e.skinController.carName == name)
                    return true;
            }
            return false;
        }

        public void KillEnemies(bool includePlayer)
        {
            var tm = FindTrackManager();
            if (tm == null) return;
            MarkSandboxActionUsed();
            int n = 0;
            if (tm.Enemies != null)
            {
                foreach (var e in tm.Enemies)
                {
                    if (e != null && e.alive)
                    {
                        e.Wreck();
                        n++;
                    }
                }
            }
            if (includePlayer && tm.playerCarlink != null)
            {
                bool prev = CarLink.godMode;
                CarLink.godMode = false;
                tm.playerCarlink.hp = 0f;
                CarLink.godMode = prev;
            }
            SetStatus(includePlayer ? $"Wrecked player + {n} enemies." : $"Wrecked {n} enemies.");
        }

        public void SetFreezeEnemies(bool freeze)
        {
            FreezeEnemies = freeze;
            var tm = FindTrackManager();
            if (tm != null && tm.Enemies != null)
            {
                foreach (var e in tm.Enemies)
                {
                    if (e != null && e.alive) e.canMove = !freeze;
                }
            }
        }

        public void SetInvincibleEnemies(bool inv)
        {
            InvincibleEnemies = inv;
            var tm = FindTrackManager();
            if (tm != null) tm.invincibleEnemies = inv;
        }

        public void OpenPlayground()
        {
            MarkSandboxActionUsed();
            var eq = SavedEquipped();
            PlayerStats.ResetAllUpgrades();
            foreach (var u in eq.Values)
            {
                if (u != null) u.Apply();
            }
            PlayerLoadout.Set(eq.Values);
            ClearTimeScale();
            InteriorMath.Paused = false;
            GameManager.raceOver = true;
            RunState.ClearRaceContext();
            Playground.Open();
            SetStatus("Opening Playground...");
        }

        public void LoadSceneByName(string sceneName)
        {
            ClearTimeScale();
            InteriorMath.Paused = false;
            GameManager.raceOver = true;
            SceneManager.LoadScene(sceneName);
            SetStatus($"Loading scene: {sceneName}");
        }

        public void RestartCurrentRace()
        {
            ClearTimeScale();
            InteriorMath.Paused = false;
            GameManager.raceOver = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public List<string> GetAllSceneNames()
        {
            var list = new List<string>();
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                var p = SceneUtility.GetScenePathByBuildIndex(i);
                if (!string.IsNullOrEmpty(p))
                {
                    list.Add(Path.GetFileNameWithoutExtension(p));
                }
            }
            return list;
        }

        public int GetLastStageNumber()
        {
            if (!RunState.Active || RunState.Map == null) return 7;
            int max = 0;
            foreach (var node in RunState.Map.nodes)
            {
                if (node.column > max) max = node.column;
            }
            return max + 1;
        }

        public string CreateSaveBackup()
        {
            try
            {
                SaveData.Save();
                Directory.CreateDirectory(BackupDir);
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string dst = Path.Combine(BackupDir, stamp);
                Directory.CreateDirectory(dst);
                int copied = 0;
                foreach (var file in new[] { SaveData.FilePath, SaveData.SettingsPath, SaveData.HistoryPath })
                {
                    if (!string.IsNullOrEmpty(file) && File.Exists(file))
                    {
                        File.Copy(file, Path.Combine(dst, Path.GetFileName(file)), true);
                        copied++;
                    }
                }
                SetStatus($"Backup saved ({copied} files): {stamp}");
                return dst;
            }
            catch (Exception ex)
            {
                SetStatus("Backup failed: " + ex.Message);
                return null;
            }
        }

        public List<string> ListBackups()
        {
            if (!Directory.Exists(BackupDir)) return new List<string>();
            return Directory.GetDirectories(BackupDir)
                .Select(Path.GetFileName)
                .OrderByDescending(x => x)
                .ToList();
        }

        public void RestoreSaveBackup(string stamp)
        {
            try
            {
                string src = Path.Combine(BackupDir, stamp);
                if (!Directory.Exists(src)) return;
                foreach (var file in Directory.GetFiles(src))
                {
                    string target = Path.Combine(SaveData.Folder, Path.GetFileName(file));
                    File.Copy(file, target, true);
                }
                Cheats.ForgetCache();
                ShopManager.ForgetCache();
                ItemUnlocks.ForgetCache();
                SteamAchievements.ForgetCache();
                SetStatus($"Restored backup {stamp}. Reload scene / restart game to apply fully.");
            }
            catch (Exception ex)
            {
                SetStatus("Restore failed: " + ex.Message);
            }
        }

        public void ToggleFreeFlight()
        {
            var launched = FreeFlightCamera.Launched;
            if (launched != null)
            {
                launched.Land();
                SetStatus("FreeFlight off.");
                return;
            }
            var cams = UnityEngine.Object.FindObjectsByType<FreeFlightCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in cams)
            {
                if (c != null && c.GetComponentInParent<CameraSwitch>(true) != null)
                {
                    c.Launch();
                    SetStatus("FreeFlight on (WASD + Mouse, E/Space up, Q/Ctrl down).");
                    return;
                }
            }
            SetStatus("No FreeFlightCamera in this scene.");
        }

        public void RandomizePaint()
        {
            var skins = UnityEngine.Object.FindObjectsByType<CarSkinController>(FindObjectsSortMode.None);
            foreach (var s in skins)
            {
                if (s != null && s.isPlayer)
                {
                    s.RandomizeSkin();
                    SetStatus("Car paint randomized.");
                }
            }
        }

        public void RunConsoleCommand(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return;
            MarkSandboxActionUsed();
            try
            {
                DevCommands.Run(cmd.Trim());
                SetStatus($"Ran: {cmd.Trim()}");
            }
            catch (Exception ex)
            {
                SetStatus($"Command error: {ex.Message}");
            }
        }
    }
}
