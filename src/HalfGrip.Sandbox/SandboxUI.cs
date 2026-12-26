using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using HalfGrip.ModLoader;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HalfGrip.Sandbox
{
    public sealed class SandboxUI
    {
        private const int WindowId = 84002;
        private const string OwnerId = "HalfGrip.Sandbox.Window";

        private readonly ModContext _ctx;
        private readonly SandboxConfig _cfg;
        private readonly SandboxService _svc;

        private Rect _windowRect = new Rect(40, 40, 780, 580);
        private bool _open;
        private int _tab;

        private Vector2 _carScroll;
        private Vector2 _itemScroll;
        private Vector2 _raceScroll;
        private Vector2 _runScroll;
        private Vector2 _sysScroll;

        private string _itemSearch = "";
        private int _categoryFilter = -1; // -1 = ALL
        private string _moneyInput = "500";
        private string _livesInput = "5";
        private string _consoleCmd = "";
        private int _selectedDriverIdx;

        public bool IsOpen => _open;

        public SandboxUI(ModContext ctx, SandboxConfig cfg, SandboxService svc)
        {
            _ctx = ctx;
            _cfg = cfg;
            _svc = svc;
        }

        public void Toggle() => SetOpen(!_open);

        public void SetOpen(bool open)
        {
            _open = open;
            OverlayInputGuard.SetOpen(OwnerId, open, ModLoaderHost.Instance);
        }

        public void Draw()
        {
            if (!_open) return;

            ImGuiTheme.Ensure();
            bool tr = _ctx.Settings.IsTurkish;

            _windowRect.x = Mathf.Clamp(_windowRect.x, 0, Mathf.Max(0, Screen.width - 140));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0, Mathf.Max(0, Screen.height - 80));

            string title = tr
                ? $"Half Grip Sandbox  v1.0.0  [{_cfg.hotkey}]  —  Sahne: {SceneManager.GetActiveScene().name}"
                : $"Half Grip Sandbox  v1.0.0  [{_cfg.hotkey}]  —  Scene: {SceneManager.GetActiveScene().name}";

            _windowRect = GUILayout.Window(WindowId, _windowRect, DrawWindow, title, ImGuiTheme.Window);
        }

        private void DrawWindow(int id)
        {
            bool tr = _ctx.Settings.IsTurkish;

            // Tab bar
            GUILayout.BeginHorizontal();
            DrawTab(0, tr ? "Araç & Silah" : "Car & Gun");
            DrawTab(1, tr ? "Eşyalar" : "Items");
            DrawTab(2, tr ? "Yarış & AI" : "Race & AI");
            DrawTab(3, tr ? "Tur & Dünya" : "Run & World");
            DrawTab(4, tr ? "Sistem" : "System");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(tr ? "TR | EN" : "EN | TR", ImGuiTheme.Button, GUILayout.Width(68), GUILayout.Height(28)))
            {
                _ctx.Settings.language = tr ? "en" : "tr";
                _ctx.Settings.Save();
            }
            if (GUILayout.Button("F8", ImGuiTheme.Button, GUILayout.Width(36), GUILayout.Height(28)))
            {
                ModLoaderHost.Instance?.ManagerUI?.Toggle();
            }
            if (GUILayout.Button("✕", ImGuiTheme.DangerButton, GUILayout.Width(32), GUILayout.Height(28)))
            {
                SetOpen(false);
            }
            GUILayout.EndHorizontal();

            // Status strip
            string status = _svc.LastStatus;
            GUILayout.BeginHorizontal(ImGuiTheme.Box);
            if (_cfg.achievementProtection)
            {
                ImGuiTheme.StatusPill(tr ? "🛡 Başarım Koruması AÇIK" : "🛡 Achievement Guard ON", ImGuiTheme.TextGood);
            }
            else
            {
                ImGuiTheme.StatusPill(tr ? "⚠ Başarım Koruması KAPALI" : "⚠ Achievement Guard OFF", ImGuiTheme.TextWarn);
            }
            GUILayout.Space(12);
            if (AchievementTracker.Blocked)
            {
                ImGuiTheme.StatusPill(tr ? "(Steam başarımları engelli)" : "(Steam achievements blocked)", ImGuiTheme.TextMuted);
            }
            GUILayout.FlexibleSpace();
            if (!string.IsNullOrEmpty(status))
            {
                ImGuiTheme.StatusPill(status, ImGuiTheme.TextWarn);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(2);
            switch (_tab)
            {
                case 0: DrawCarTab(tr); break;
                case 1: DrawItemsTab(tr); break;
                case 2: DrawRaceTab(tr); break;
                case 3: DrawRunTab(tr); break;
                case 4: DrawSystemTab(tr); break;
            }

            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }

        private void DrawTab(int index, string label)
        {
            if (GUILayout.Button(label, _tab == index ? ImGuiTheme.TabButtonActive : ImGuiTheme.TabButton))
            {
                _tab = index;
            }
        }

        // ==================== TAB 0: CAR & GUN ====================
        private void DrawCarTab(bool tr)
        {
            var tm = _svc.FindTrackManager();
            var car = tm != null ? tm.playerCarlink : null;

            _carScroll = GUILayout.BeginScrollView(_carScroll, false, true);

            ImGuiTheme.SectionTitle(tr ? "Sürüş & Silah Modları" : "Combat & Survival Toggles");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            GUILayout.BeginHorizontal();
            if (ImGuiTheme.ToggleButton(tr ? "Ölümsüzlük (God Mode)" : "God Mode", CarLink.godMode))
            {
                _svc.MarkSandboxActionUsed();
                CarLink.godMode = !CarLink.godMode;
            }
            if (ImGuiTheme.ToggleButton(tr ? "Sınırsız Mermi" : "Infinite Ammo", Gun.infiniteAmmo))
            {
                _svc.MarkSandboxActionUsed();
                Gun.infiniteAmmo = !Gun.infiniteAmmo;
            }
            if (ImGuiTheme.ToggleButton(tr ? "Tanrı Silahı (God Gun)" : "God Gun", Gun.godGun != null))
            {
                _svc.MarkSandboxActionUsed();
                Gun.godGun = Gun.godGun != null ? null : (tm != null ? tm : (Component)ModLoaderHost.Instance);
            }
            if (ImGuiTheme.ToggleButton("AimTest", AimTest.On))
            {
                AimTest.On = !AimTest.On;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tr ? "Hepsini Doldur" : "Refill All", ImGuiTheme.AccentButton))
            {
                _svc.MarkSandboxActionUsed();
                Effects.Refill(RefillTarget.AllEffects);
                Effects.Refill(RefillTarget.Health);
                _svc.SetStatus(tr ? "Tüm efektler ve can dolduruldu." : "Refilled all effects and health.");
            }
            if (GUILayout.Button("Nitro", ImGuiTheme.Button)) { _svc.MarkSandboxActionUsed(); Effects.Refill(RefillTarget.Nitro); }
            if (GUILayout.Button("SlowMo", ImGuiTheme.Button)) { _svc.MarkSandboxActionUsed(); Effects.Refill(RefillTarget.SlowMo); }
            if (GUILayout.Button(tr ? "Mermi" : "Ammo", ImGuiTheme.Button)) { _svc.MarkSandboxActionUsed(); Effects.Refill(RefillTarget.Ammo); }
            if (GUILayout.Button(tr ? "Can" : "Health", ImGuiTheme.Button)) { _svc.MarkSandboxActionUsed(); Effects.Refill(RefillTarget.Health); }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Araç Durumu (Yarış İçi)" : "Vehicle State (In Race)");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            if (car == null)
            {
                GUILayout.Label(tr ? "Aktif yarış bulunamadı — canlı can/fizik aksiyonları yarışta açılır." : "Not in a race — live HP/car actions activate during a race.", ImGuiTheme.MutedLabel);
            }
            else
            {
                float maxHp = Mathf.Max(1f, car.MaxHp);
                GUILayout.Label($"HP: {car.hp:0.#} / {maxHp:0.#}   |   {(tr ? "Hız" : "Speed")}: {(tm.playerCarController != null ? tm.playerCarController.forwardSpeed : 0f):0.#}", ImGuiTheme.BoldLabel);
                float newHp = GUILayout.HorizontalSlider(car.hp, 0f, maxHp);
                if (!Mathf.Approximately(newHp, car.hp))
                {
                    _svc.MarkSandboxActionUsed();
                    car.hp = newHp;
                }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button(tr ? "Tam İyileştir" : "Full Heal", ImGuiTheme.ActiveButton))
                {
                    _svc.MarkSandboxActionUsed();
                    car.hp = car.MaxHp;
                }
                if (GUILayout.Button("-10 HP", ImGuiTheme.Button)) { car.TakeCrashDamage(10f); }
                if (GUILayout.Button("-50 HP", ImGuiTheme.Button)) { car.TakeCrashDamage(50f); }
                if (GUILayout.Button(tr ? "Patlat" : "Wreck", ImGuiTheme.DangerButton)) { _svc.KillEnemies(true); }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button(tr ? "Piste Döndür" : "Reset on Track", ImGuiTheme.Button)) { tm.ResetPlayerOnTrack(); }
                if (GUILayout.Button(tr ? "Düzelt (Unflip)" : "Unflip", ImGuiTheme.Button)) { _svc.UnflipPlayerCar(); }
                if (GUILayout.Button(tr ? "Boost +25" : "Boost +25", ImGuiTheme.AccentButton)) { _svc.BoostPlayerCar(25f); }
                if (GUILayout.Button(tr ? "Boost +60" : "Boost +60", ImGuiTheme.AccentButton)) { _svc.BoostPlayerCar(60f); }
                if (GUILayout.Button(tr ? "Rastgele Boya" : "Random Paint", ImGuiTheme.Button)) { _svc.RandomizePaint(); }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Canlı İstatistik & Fizik Çarpanları" : "Live Stat & Physics Multipliers");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            _svc.TopSpeedMult = SliderRow(tr ? "Azami Hız (x)" : "Top Speed (x)", _svc.TopSpeedMult, 0.25f, 4f, "0.00x");
            _svc.EnginePowerMult = SliderRow(tr ? "Motor Gücü (x)" : "Engine Power (x)", _svc.EnginePowerMult, 0.25f, 5f, "0.00x");
            _svc.BrakePowerMult = SliderRow(tr ? "Fren Gücü (x)" : "Brake Power (x)", _svc.BrakePowerMult, 0.25f, 4f, "0.00x");
            _svc.TireGripMult = SliderRow(tr ? "Lastik Tutuşu (x)" : "Tire Grip (x)", _svc.TireGripMult, 0.2f, 4f, "0.00x");
            _svc.DownforceMult = SliderRow(tr ? "Yere Basma (x)" : "Downforce (x)", _svc.DownforceMult, 0f, 4f, "0.00x");
            _svc.MassMult = SliderRow(tr ? "Kütle / Ağırlık (x)" : "Mass (x)", _svc.MassMult, 0.25f, 4f, "0.00x");
            _svc.WeaponDamageMult = SliderRow(tr ? "Silah Hasarı (x)" : "Weapon Damage (x)", _svc.WeaponDamageMult, 0.25f, 10f, "0.00x");
            _svc.BonusPellets = Mathf.Round(SliderRow(tr ? "Ekstra Saçma (+)" : "Extra Pellets (+)", _svc.BonusPellets, 0f, 20f, "+0"));
            _svc.BonusHpRegen = SliderRow(tr ? "HP Yenilenme (+/sn)" : "HP Regen (+/s)", _svc.BonusHpRegen, 0f, 50f, "+0.0");
            _svc.BonusLifesteal = SliderRow(tr ? "Can Çalma (+)" : "Lifesteal (+)", _svc.BonusLifesteal, 0f, 5f, "+0.00");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tr ? "Varsayılana Sıfırla (1.0x)" : "Reset All to Stock (1.0x)", ImGuiTheme.Button))
            {
                _svc.ResetLiveStats();
                _svc.SetStatus(tr ? "Fizik/istatistik çarpanları sıfırlandı." : "Stat multipliers reset to stock.");
            }
            if (GUILayout.Button(tr ? "Süper Mod Preset" : "Super Preset", ImGuiTheme.AccentButton))
            {
                _svc.MarkSandboxActionUsed();
                _svc.TopSpeedMult = 1.8f;
                _svc.EnginePowerMult = 2.5f;
                _svc.TireGripMult = 1.7f;
                _svc.WeaponDamageMult = 3.0f;
                _svc.BonusHpRegen = 10f;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Kamera & Serbest Uçuş (FreeFlight)" : "Camera & FreeFlight");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            GUILayout.BeginHorizontal();
            var camSwitch = UnityEngine.Object.FindFirstObjectByType<CameraSwitch>();
            if (camSwitch != null)
            {
                if (GUILayout.Button(camSwitch.Outside ? (tr ? "Kokpit Görünümü" : "Cockpit View") : (tr ? "Dış Görünüm" : "Outside View"), ImGuiTheme.Button))
                {
                    camSwitch.Toggle();
                }
            }
            if (ImGuiTheme.ToggleButton(tr ? "Serbest Kamera (Noclip)" : "FreeFlight Camera", FreeFlightCamera.Launched != null))
            {
                _svc.ToggleFreeFlight();
            }
            GUILayout.EndHorizontal();
            float flySpd = SliderRow(tr ? "Uçuş Hızı" : "Fly Speed", FreeFlightCamera.Speed, 0.1f, 5f, "0.00");
            if (!Mathf.Approximately(flySpd, FreeFlightCamera.Speed)) FreeFlightCamera.Speed = flySpd;
            float flySens = SliderRow(tr ? "Fare Hassasiyeti" : "Fly Sensitivity", FreeFlightCamera.Sensitivity, 0.1f, 4f, "0.00");
            if (!Mathf.Approximately(flySens, FreeFlightCamera.Sensitivity)) FreeFlightCamera.Sensitivity = flySens;
            GUILayout.EndVertical();

            GUILayout.EndScrollView();
        }

        // ==================== TAB 1: ITEMS ====================
        private void DrawItemsTab(bool tr)
        {
            var catalog = _svc.GetCatalog();

            // Quick batch actions
            GUILayout.BeginHorizontal(ImGuiTheme.Box);
            if (GUILayout.Button(tr ? "Tümünü Ver" : "Give All", ImGuiTheme.AccentButton)) { _svc.GiveAllItems(); }
            if (GUILayout.Button(tr ? "Hepsini Sil" : "Clear All", ImGuiTheme.DangerButton)) { _svc.ClearAllItems(); }
            if (GUILayout.Button(tr ? "Hepsini Aç" : "Unlock All", ImGuiTheme.ActiveButton)) { _svc.MarkSandboxActionUsed(); ItemUnlocks.UnlockAll(); _svc.SetStatus(tr ? "Tüm eşyalar açıldı." : "All items unlocked."); }
            if (GUILayout.Button(tr ? "Kilitleri Sıfırla" : "Reset Unlocks", ImGuiTheme.Button)) { ItemUnlocks.ResetUnlocks(); _svc.SetStatus(tr ? "Kilitler sıfırlandı." : "Unlocks reset."); }
            if (GUILayout.Button(tr ? "Ücretsiz Yenile" : "Free Reroll", ImGuiTheme.Button)) { _svc.ForceShopReroll(true); }
            GUILayout.EndHorizontal();

            // Search + category filter
            GUILayout.BeginHorizontal();
            GUILayout.Label(tr ? "Ara:" : "Search:", ImGuiTheme.BoldLabel, GUILayout.Width(48));
            _itemSearch = GUILayout.TextField(_itemSearch ?? "", ImGuiTheme.TextField);
            if (GUILayout.Button("×", ImGuiTheme.Button, GUILayout.Width(28))) _itemSearch = "";
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tr ? "Tümü" : "ALL", _categoryFilter == -1 ? ImGuiTheme.TabButtonActive : ImGuiTheme.TabButton, GUILayout.Height(22))) _categoryFilter = -1;
            var cats = (UpgradeCategory[])Enum.GetValues(typeof(UpgradeCategory));
            for (int i = 0; i < cats.Length; i++)
            {
                if (i == 5) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                int val = (int)cats[i];
                if (GUILayout.Button(cats[i].ToString(), _categoryFilter == val ? ImGuiTheme.TabButtonActive : ImGuiTheme.TabButton, GUILayout.Height(22)))
                {
                    _categoryFilter = val;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label($"{(tr ? "Katalog" : "Catalog")}: {catalog.Count} {(tr ? "eşya" : "items")}", ImGuiTheme.MutedLabel);

            _itemScroll = GUILayout.BeginScrollView(_itemScroll, false, true);
            string needle = (_itemSearch ?? "").Trim();
            for (int i = 0; i < catalog.Count; i++)
            {
                var u = catalog[i];
                if (u == null) continue;
                if (_categoryFilter >= 0 && (int)u.upgradeCategory != _categoryFilter) continue;

                string name = SandboxService.CleanItemName(u);
                if (needle.Length > 0 &&
                    name.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (u.id ?? "").IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0 &&
                    u.upgradeCategory.ToString().IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                bool unlocked = ItemUnlocks.IsUnlocked(u);
                GUILayout.BeginHorizontal(ImGuiTheme.Box);
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                GUILayout.Label($"{name}  [{u.upgradeCategory}]  (${u.cost})", ImGuiTheme.BoldLabel);
                GUILayout.Label($"id: {u.id}   tier: {u.tier}   {(unlocked ? (tr ? "AÇIK" : "UNLOCKED") : (tr ? "KİLİTLİ" : "LOCKED"))}", ImGuiTheme.MutedLabel);
                GUILayout.EndVertical();

                if (GUILayout.Button(tr ? "Envanter" : "Inv", ImGuiTheme.Button, GUILayout.Width(68))) { _svc.GiveItem(u, false); }
                if (GUILayout.Button(tr ? "Tak" : "Fit", ImGuiTheme.AccentButton, GUILayout.Width(48))) { _svc.GiveItem(u, true, 0); }
                if (u.upgradeCategory == UpgradeCategory.MEDIUM)
                {
                    if (GUILayout.Button("S2", ImGuiTheme.AccentButton, GUILayout.Width(32))) { _svc.GiveItem(u, true, 1); }
                }
                if (GUILayout.Button(tr ? "Raf" : "Queue", ImGuiTheme.Button, GUILayout.Width(48)))
                {
                    ShopQueue.Add(u);
                    _svc.SetStatus($"Queued for next reroll: {name}");
                }
                if (GUILayout.Button(unlocked ? (tr ? "Kilitle" : "Lock") : (tr ? "Aç" : "Unlock"), unlocked ? ImGuiTheme.Button : ImGuiTheme.ActiveButton, GUILayout.Width(58)))
                {
                    if (unlocked) ItemUnlocks.LockAll(new[] { u });
                    else ItemUnlocks.UnlockAll(new[] { u });
                }
                if (GUILayout.Button("−", ImGuiTheme.DangerButton, GUILayout.Width(28))) { _svc.RemoveItem(u); }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        // ==================== TAB 2: RACE & AI ====================
        private void DrawRaceTab(bool tr)
        {
            var tm = _svc.FindTrackManager();
            _raceScroll = GUILayout.BeginScrollView(_raceScroll, false, true);

            ImGuiTheme.SectionTitle(tr ? "Zaman Ölçeği (TimeScale)" : "Time Scale");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            GUILayout.Label($"{(tr ? "Hız" : "Speed")}: {Time.timeScale:0.00}x   |   {(tr ? "Duraklatıldı" : "Paused")}: {(_svc.PausedBySandbox ? "YES" : "NO")}", ImGuiTheme.BoldLabel);
            float ts = GUILayout.HorizontalSlider(_svc.DesiredTimeScale, 0.05f, 3.0f);
            if (!Mathf.Approximately(ts, _svc.DesiredTimeScale))
            {
                _svc.SetTimeScale(ts);
            }
            GUILayout.BeginHorizontal();
            if (ImGuiTheme.ToggleButton(tr ? "Duraklat" : "Pause", _svc.PausedBySandbox)) _svc.SetPaused(!_svc.PausedBySandbox);
            if (GUILayout.Button("0.1x", ImGuiTheme.Button)) _svc.SetTimeScale(0.1f);
            if (GUILayout.Button("0.25x", ImGuiTheme.Button)) _svc.SetTimeScale(0.25f);
            if (GUILayout.Button("0.5x", ImGuiTheme.Button)) _svc.SetTimeScale(0.5f);
            if (GUILayout.Button("1.0x", ImGuiTheme.ActiveButton)) _svc.ClearTimeScale();
            if (GUILayout.Button("1.5x", ImGuiTheme.Button)) _svc.SetTimeScale(1.5f);
            if (GUILayout.Button("2.0x", ImGuiTheme.Button)) _svc.SetTimeScale(2.0f);
            if (GUILayout.Button("3.0x", ImGuiTheme.Button)) _svc.SetTimeScale(3.0f);
            GUILayout.EndHorizontal();
            if (ImGuiTheme.ToggleButton(tr ? "Sabit Fizik Adımı (KeepStep)" : "Keep Fixed Physics Step", _svc.TimeScaleKeepStep))
            {
                _svc.TimeScaleKeepStep = !_svc.TimeScaleKeepStep;
            }
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Düşman & Yarış Kontrolü" : "Enemy & Race Controls");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            if (tm == null)
            {
                GUILayout.Label(tr ? "Bir yarış sahnesinde değilsin." : "Not currently in a race scene.", ImGuiTheme.MutedLabel);
            }
            else
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(tr ? "+1 Düşman" : "+1 Enemy", ImGuiTheme.AccentButton)) _svc.SpawnEnemies(1);
                if (GUILayout.Button("+2", ImGuiTheme.AccentButton)) _svc.SpawnEnemies(2);
                if (GUILayout.Button("+4", ImGuiTheme.AccentButton)) _svc.SpawnEnemies(4);
                if (GUILayout.Button("+8", ImGuiTheme.AccentButton)) _svc.SpawnEnemies(8);
                GUILayout.EndHorizontal();

                var roster = _svc.GetRosterNames();
                if (roster.Count > 0)
                {
                    _selectedDriverIdx = Mathf.Clamp(_selectedDriverIdx, 0, roster.Count - 1);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("<", ImGuiTheme.Button, GUILayout.Width(28))) _selectedDriverIdx = (_selectedDriverIdx - 1 + roster.Count) % roster.Count;
                    GUILayout.Label(roster[_selectedDriverIdx], ImGuiTheme.BoldLabel, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button(">", ImGuiTheme.Button, GUILayout.Width(28))) _selectedDriverIdx = (_selectedDriverIdx + 1) % roster.Count;
                    if (GUILayout.Button(tr ? "Çağır" : "Spawn", ImGuiTheme.AccentButton, GUILayout.Width(80))) _svc.SpawnNamedEnemy(roster[_selectedDriverIdx]);
                    GUILayout.EndHorizontal();
                }

                GUILayout.BeginHorizontal();
                if (ImGuiTheme.ToggleButton(tr ? "Düşman AI Dondur" : "Freeze Enemy AI", _svc.FreezeEnemies)) _svc.SetFreezeEnemies(!_svc.FreezeEnemies);
                if (ImGuiTheme.ToggleButton(tr ? "Ölümsüz Düşmanlar" : "Invincible Enemies", _svc.InvincibleEnemies)) _svc.SetInvincibleEnemies(!_svc.InvincibleEnemies);
                if (GUILayout.Button(tr ? "Bana Ateş Ettir" : "Force Aim At Me", ImGuiTheme.Button)) tm.DebugAimEnemyBehindAtPlayer();
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button(tr ? "Tüm Düşmanları Patlat" : "Wreck All Enemies", ImGuiTheme.DangerButton)) _svc.KillEnemies(false);
                if (GUILayout.Button(tr ? "Herkesi Patlat" : "Wreck Everyone", ImGuiTheme.DangerButton)) _svc.KillEnemies(true);
                if (GUILayout.Button(tr ? "Yarışı Yeniden Başlat" : "Restart Race", ImGuiTheme.Button)) _svc.RestartCurrentRace();
                GUILayout.EndHorizontal();

                if (tm.lapManager != null)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"{(tr ? "Tur Sayısı (maxLaps)" : "Max Laps")}: {tm.lapManager.maxLaps}", ImGuiTheme.BoldLabel);
                    if (GUILayout.Button("-", ImGuiTheme.Button, GUILayout.Width(32))) tm.lapManager.maxLaps = Mathf.Max(1, tm.lapManager.maxLaps - 1);
                    if (GUILayout.Button("+", ImGuiTheme.Button, GUILayout.Width(32))) tm.lapManager.maxLaps++;
                    if (GUILayout.Button(tr ? "Tek Tur (1)" : "1 Lap", ImGuiTheme.Button, GUILayout.Width(80))) tm.lapManager.maxLaps = 1;
                    GUILayout.EndHorizontal();

                    if (tm.lapManager.leaderboard != null && tm.lapManager.leaderboard.Count > 0)
                    {
                        ImGuiTheme.SectionTitle(tr ? "Canlı Sıralama" : "Live Leaderboard");
                        var entries = tm.lapManager.leaderboard.OrderBy(k => k.Value.position).ToList();
                        for (int i = 0; i < entries.Count; i++)
                        {
                            var kv = entries[i];
                            var v = kv.Value;
                            bool isPlayer = kv.Key == tm.lapManager.PlayerCar;
                            GUILayout.BeginHorizontal();
                            GUILayout.Label($"P{v.position}  {v.carName}{(isPlayer ? "  ◀" : "")}   |   Lap {Mathf.Clamp(v.currentLap + 1, 1, tm.lapManager.maxLaps)}/{tm.lapManager.maxLaps}   |   {(v.isFinished ? "FIN" : $"{v.totalTime:0.0}s")}", isPlayer ? ImGuiTheme.BoldLabel : ImGuiTheme.MutedLabel);
                            GUILayout.EndHorizontal();
                        }
                    }
                }

                // Alive enemies quick kill list
                if (tm.Enemies != null && tm.Enemies.Count > 0)
                {
                    ImGuiTheme.SectionTitle(tr ? "Aktif Rakipler" : "Active Enemies");
                    for (int i = 0; i < tm.Enemies.Count; i++)
                    {
                        var e = tm.Enemies[i];
                        if (e == null || !e.alive) continue;
                        GUILayout.BeginHorizontal();
                        string en = e.skinController != null ? e.skinController.carName : e.name;
                        GUILayout.Label(en, ImGuiTheme.Label);
                        if (GUILayout.Button(tr ? "Hasar -50" : "-50 HP", ImGuiTheme.Button, GUILayout.Width(80))) e.TakeDamage(50f, true);
                        if (GUILayout.Button(tr ? "Patlat" : "Wreck", ImGuiTheme.DangerButton, GUILayout.Width(68))) e.Wreck();
                        GUILayout.EndHorizontal();
                    }
                }
            }
            GUILayout.EndVertical();

            // Clip Recorder
            var clip = ClipHelper.Instance;
            if (clip != null)
            {
                ImGuiTheme.SectionTitle("Clip Recorder");
                GUILayout.BeginHorizontal(ImGuiTheme.Box);
                if (GUILayout.Button(tr ? "Kaydet (Record)" : "Record Snapshot", ImGuiTheme.AccentButton)) { clip.Record(); }
                if (GUILayout.Button(tr ? "Geri Sar (Rewind)" : "Rewind", ImGuiTheme.Button) && clip.HasClip) { clip.Replay(); }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
        }

        // ==================== TAB 3: RUN & WORLD ====================
        private void DrawRunTab(bool tr)
        {
            _runScroll = GUILayout.BeginScrollView(_runScroll, false, true);

            ImGuiTheme.SectionTitle(tr ? "Ekonomi (Para)" : "Economy (Money)");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            GUILayout.Label($"{(tr ? "Cüzdan" : "Wallet")}: ${ShopManager.totalMoney:0.##}", ImGuiTheme.BoldLabel);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+$50", ImGuiTheme.Button)) _svc.AddMoney(50f);
            if (GUILayout.Button("+$100", ImGuiTheme.Button)) _svc.AddMoney(100f);
            if (GUILayout.Button("+$500", ImGuiTheme.AccentButton)) _svc.AddMoney(500f);
            if (GUILayout.Button("+$5000", ImGuiTheme.AccentButton)) _svc.AddMoney(5000f);
            if (ImGuiTheme.ToggleButton(tr ? "Sınırsız Para" : "Infinite Money", _svc.InfiniteMoneyLock))
            {
                _svc.MarkSandboxActionUsed();
                _svc.InfiniteMoneyLock = !_svc.InfiniteMoneyLock;
            }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            _moneyInput = GUILayout.TextField(_moneyInput, ImGuiTheme.TextField, GUILayout.Width(120));
            if (GUILayout.Button(tr ? "Ayarla" : "Set", ImGuiTheme.Button, GUILayout.Width(80)) && float.TryParse(_moneyInput, out var m))
            {
                _svc.SetMoney(m);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Tur & Harita Kontrolü" : "Run & Map Controls");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            GUILayout.Label(RunState.Active
                ? $"{(tr ? "Can" : "Lives")}: {RunState.Lives}  |  Stage: {RunState.Current.column + 1}  |  Races: {RunState.Races}  |  Outcome: {RunState.Outcome}"
                : (tr ? "Aktif tur yok." : "No active run."), ImGuiTheme.BoldLabel);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tr ? "+1 Can" : "+1 Life", ImGuiTheme.ActiveButton)) { _svc.MarkSandboxActionUsed(); RunState.AddLives(1); }
            if (GUILayout.Button(tr ? "+5 Can" : "+5 Lives", ImGuiTheme.ActiveButton)) { _svc.MarkSandboxActionUsed(); RunState.AddLives(5); }
            _livesInput = GUILayout.TextField(_livesInput, ImGuiTheme.TextField, GUILayout.Width(50));
            if (GUILayout.Button(tr ? "Can Ekle" : "Add", ImGuiTheme.Button, GUILayout.Width(64)) && int.TryParse(_livesInput, out var l) && l > 0)
            {
                _svc.MarkSandboxActionUsed();
                RunState.AddLives(l);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tr ? "Seçili Düğümü Kazan" : "Win Selected Node", ImGuiTheme.AccentButton)) { _svc.MarkSandboxActionUsed(); RunState.CompleteSelected(); }
            if (GUILayout.Button(tr ? "Sonraki Pist" : "Cycle Map", ImGuiTheme.Button)) { RunState.CycleSelectedMap(); }
            if (GUILayout.Button(tr ? "Pisti Yenile" : "Reroll Map", ImGuiTheme.Button)) { RunState.RerollSelectedMap(); }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (ImGuiTheme.ToggleButton("Hardcore", RunDifficulty.Hardcore)) { RunDifficulty.Hardcore = !RunDifficulty.Hardcore; }
            if (ImGuiTheme.ToggleButton("Training Wheels", TrainingWheels.Enabled)) { TrainingWheels.Enabled = !TrainingWheels.Enabled; }
            if (GUILayout.Button(tr ? "Yeni Tur (Eşyalı)" : "New Run (Keep Items)", ImGuiTheme.Button))
            {
                RunState.StartRun();
                _svc.SetStatus(tr ? "Yeni tur başlatıldı." : "New run started.");
            }
            GUILayout.EndHorizontal();

            // Stage jump
            int lastStage = _svc.GetLastStageNumber();
            GUILayout.BeginHorizontal();
            GUILayout.Label(tr ? "Aşamaya Atla:" : "Jump to Stage:", ImGuiTheme.MutedLabel, GUILayout.Width(100));
            for (int s = 1; s <= Mathf.Min(lastStage, 10); s++)
            {
                if (GUILayout.Button(s.ToString(), ImGuiTheme.Button, GUILayout.Width(32)))
                {
                    _svc.MarkSandboxActionUsed();
                    RunState.EnsureRun();
                    RunState.JumpTo(s - 1, 0);
                    if (SceneLoader.Instance != null) SceneLoader.Instance.LoadUIScene(1);
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Sandbox Test Alanı & Sahneler" : "Playground & Scene Switcher");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            if (GUILayout.Button(tr ? "★ OYUN ALANINI AÇ (SCENE_PLAYGROUND)" : "★ OPEN TESTING PLAYGROUND (SCENE_PLAYGROUND)", ImGuiTheme.AccentButton, GUILayout.Height(34)))
            {
                _svc.OpenPlayground();
            }
            GUILayout.Space(4);
            var scenes = _svc.GetAllSceneNames();
            for (int i = 0; i < scenes.Count; i++)
            {
                if (i % 2 == 0) GUILayout.BeginHorizontal();
                if (GUILayout.Button(scenes[i], ImGuiTheme.Button))
                {
                    _svc.LoadSceneByName(scenes[i]);
                }
                if (i % 2 == 1 || i == scenes.Count - 1) GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            GUILayout.EndScrollView();
        }

        // ==================== TAB 4: SYSTEM ====================
        private void DrawSystemTab(bool tr)
        {
            _sysScroll = GUILayout.BeginScrollView(_sysScroll, false, true);

            ImGuiTheme.SectionTitle(tr ? "Koruma & Geliştirici Konsolu" : "Protection & Dev Console");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            GUILayout.BeginHorizontal();
            if (ImGuiTheme.ToggleButton(tr ? "Başarım Koruması" : "Achievement Protection", _cfg.achievementProtection))
            {
                _cfg.achievementProtection = !_cfg.achievementProtection;
                _cfg.Save();
            }
            if (ImGuiTheme.ToggleButton(tr ? "Yerleşik Cheats (PIRGFLAH)" : "Built-in Cheats (PIRGFLAH)", Cheats.Saved))
            {
                Cheats.Enabled = !Cheats.Saved;
            }
            if (GUILayout.Button(tr ? "ModLoader (F8)" : "ModLoader (F8)", ImGuiTheme.Button))
            {
                ModLoaderHost.Instance?.ManagerUI?.Toggle();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label(tr ? "Hızlı DevConsole Komutu (ör: god on; giveitem shotgun)" : "Quick DevConsole Command (e.g. god on; givemoney 500)", ImGuiTheme.MutedLabel);
            GUILayout.BeginHorizontal();
            _consoleCmd = GUILayout.TextField(_consoleCmd ?? "", ImGuiTheme.TextField);
            if (GUILayout.Button(tr ? "Çalıştır" : "Run", ImGuiTheme.AccentButton, GUILayout.Width(80)))
            {
                _svc.RunConsoleCommand(_consoleCmd);
                _consoleCmd = "";
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Kayıt Yedekleme (Save Backup)" : "Save Backup & Restore");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tr ? "Yedek Al" : "Backup Save Now", ImGuiTheme.ActiveButton)) { _svc.CreateSaveBackup(); }
            if (GUILayout.Button(tr ? "Kayıt Klasörünü Aç" : "Open Save Folder", ImGuiTheme.Button))
            {
                try { Process.Start(new ProcessStartInfo { FileName = SaveData.Folder, UseShellExecute = true }); } catch { }
            }
            if (GUILayout.Button(tr ? "Yedek Klasörü" : "Open Backups", ImGuiTheme.Button))
            {
                try { Directory.CreateDirectory(_svc.BackupDir); Process.Start(new ProcessStartInfo { FileName = _svc.BackupDir, UseShellExecute = true }); } catch { }
            }
            GUILayout.EndHorizontal();
            var backups = _svc.ListBackups();
            for (int i = 0; i < Mathf.Min(backups.Count, 8); i++)
            {
                string stamp = backups[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(stamp, ImGuiTheme.MutedLabel);
                if (GUILayout.Button(tr ? "Geri Yükle" : "Restore", ImGuiTheme.Button, GUILayout.Width(90)))
                {
                    _svc.RestoreSaveBackup(stamp);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();

            ImGuiTheme.SectionTitle(tr ? "Görünüm & Performans" : "Display & Performance");
            GUILayout.BeginVertical(ImGuiTheme.Box);
            if (ImGuiTheme.ToggleButton(tr ? "FPS Sayacı" : "FPS Counter", FpsCounter.On)) FpsCounter.On = !FpsCounter.On;
            float fov = SliderRow("FOV", FovSetting.Degrees, 60f, 110f, "0°");
            if (!Mathf.Approximately(fov, FovSetting.Degrees)) FovSetting.Degrees = fov;
            int px = Mathf.RoundToInt(SliderRow(tr ? "Pikselleştirme" : "Pixelization", PixelizationSettings.Steps, 0f, 8f, "0"));
            if (px != PixelizationSettings.Steps) PixelizationSettings.Steps = px;
            if (ImGuiTheme.ToggleButton("VSync", GraphicsQuality.VSync))
            {
                GraphicsQuality.VSync = !GraphicsQuality.VSync;
                GraphicsQuality.Apply();
            }
            GUILayout.EndVertical();

            GUILayout.EndScrollView();
        }

        private static float SliderRow(string label, float value, float min, float max, string fmt)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, ImGuiTheme.Label, GUILayout.Width(160));
            float v = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label(v.ToString(fmt), ImGuiTheme.BoldLabel, GUILayout.Width(64));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
