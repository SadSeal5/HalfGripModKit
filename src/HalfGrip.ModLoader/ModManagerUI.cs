using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace HalfGrip.ModLoader
{
    public sealed class ModManagerUI
    {
        private const int WindowId = 84001;
        private const string OwnerId = "HalfGrip.ModLoader.Manager";

        private readonly ModLoaderHost _host;
        private Rect _windowRect = new Rect(60, 60, 680, 500);
        private bool _open;
        private int _tab;
        private Vector2 _modsScroll;
        private Vector2 _logsScroll;
        private bool _restartHint;

        public bool IsOpen => _open;

        public ModManagerUI(ModLoaderHost host)
        {
            _host = host;
        }

        public void Toggle()
        {
            SetOpen(!_open);
        }

        public void SetOpen(bool open)
        {
            _open = open;
            OverlayInputGuard.SetOpen(OwnerId, open, _host);
        }

        public void Draw()
        {
            if (!_open)
            {
                return;
            }

            ImGuiTheme.Ensure();
            bool tr = _host.Settings.IsTurkish;
            string title = tr
                ? "Half Grip ModLoader v1.0.0  [F8]"
                : "Half Grip ModLoader v1.0.0  [F8]";

            _windowRect.x = Mathf.Clamp(_windowRect.x, 0, Mathf.Max(0, Screen.width - 120));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0, Mathf.Max(0, Screen.height - 60));
            _windowRect = GUILayout.Window(WindowId, _windowRect, DrawWindow, title, ImGuiTheme.Window);
        }

        private void DrawWindow(int id)
        {
            bool tr = _host.Settings.IsTurkish;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(tr ? "Modlar" : "Mods", _tab == 0 ? ImGuiTheme.TabButtonActive : ImGuiTheme.TabButton)) _tab = 0;
            if (GUILayout.Button(tr ? "Kayıtlar (Log)" : "Logs", _tab == 1 ? ImGuiTheme.TabButtonActive : ImGuiTheme.TabButton)) _tab = 1;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(tr ? "TR | EN" : "EN | TR", ImGuiTheme.Button, GUILayout.Width(72), GUILayout.Height(28)))
            {
                _host.Settings.language = tr ? "en" : "tr";
                _host.Settings.Save();
            }
            if (GUILayout.Button("✕", ImGuiTheme.DangerButton, GUILayout.Width(32), GUILayout.Height(28)))
            {
                SetOpen(false);
            }
            GUILayout.EndHorizontal();

            if (_restartHint)
            {
                GUILayout.BeginHorizontal(ImGuiTheme.Box);
                ImGuiTheme.StatusPill(tr
                    ? "⚠ Etkinleştirme/devre dışı bırakma değişiklikleri oyunu yeniden başlatınca uygulanır."
                    : "⚠ Enable/disable changes take effect after restarting the game.",
                    ImGuiTheme.TextWarn);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4);
            if (_tab == 0)
            {
                DrawModsTab(tr);
            }
            else
            {
                DrawLogsTab(tr);
            }

            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }

        private void DrawModsTab(bool tr)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                tr
                    ? $"Mods klasörü: {_host.ModsRoot}"
                    : $"Mods folder: {_host.ModsRoot}",
                ImGuiTheme.MutedLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(tr ? "Klasörü Aç" : "Open Folder", ImGuiTheme.Button, GUILayout.Width(110)))
            {
                OpenFolder(_host.ModsRoot);
            }
            GUILayout.EndHorizontal();

            _modsScroll = GUILayout.BeginScrollView(_modsScroll, false, true);
            var mods = _host.Mods;
            if (mods.Count == 0)
            {
                GUILayout.Label(tr ? "Hiç mod bulunamadı." : "No mods found.", ImGuiTheme.MutedLabel);
            }
            else
            {
                for (int i = 0; i < mods.Count; i++)
                {
                    var mod = mods[i];
                    GUILayout.BeginVertical(ImGuiTheme.Box);
                    GUILayout.BeginHorizontal();

                    string displayName = string.IsNullOrEmpty(mod.Manifest.name) ? mod.Manifest.id : mod.Manifest.name;
                    GUILayout.Label($"{displayName}  v{mod.Manifest.version}", ImGuiTheme.BoldLabel);

                    Color statusCol;
                    string statusText;
                    switch (mod.State)
                    {
                        case ModState.Loaded:
                            statusCol = ImGuiTheme.TextGood;
                            statusText = tr ? "YÜKLÜ" : "LOADED";
                            break;
                        case ModState.Disabled:
                            statusCol = ImGuiTheme.TextMuted;
                            statusText = tr ? "KAPALI" : "DISABLED";
                            break;
                        case ModState.Error:
                            statusCol = ImGuiTheme.TextBad;
                            statusText = tr ? "HATA" : "ERROR";
                            break;
                        default:
                            statusCol = ImGuiTheme.TextWarn;
                            statusText = tr ? "BEKLİYOR" : "PENDING";
                            break;
                    }
                    ImGuiTheme.StatusPill(statusText, statusCol);

                    GUILayout.Space(8);
                    bool enabledCfg = _host.Settings.IsModEnabled(mod.Manifest.id, mod.Manifest.enabled);
                    if (GUILayout.Button(
                        enabledCfg ? (tr ? "Kapat" : "Disable") : (tr ? "Aç" : "Enable"),
                        enabledCfg ? ImGuiTheme.ActiveButton : ImGuiTheme.Button,
                        GUILayout.Width(76)))
                    {
                        _host.Settings.SetModEnabled(mod.Manifest.id, !enabledCfg);
                        mod.EnabledInConfig = !enabledCfg;
                        _restartHint = true;
                    }
                    GUILayout.EndHorizontal();

                    GUILayout.Label($"ID: {mod.Manifest.id}  |  {(tr ? "Yazar" : "Author")}: {mod.Manifest.author}", ImGuiTheme.MutedLabel);
                    if (!string.IsNullOrWhiteSpace(mod.Manifest.description))
                    {
                        GUILayout.Label(mod.Manifest.description, ImGuiTheme.Label);
                    }
                    if (!string.IsNullOrEmpty(mod.ErrorMessage))
                    {
                        ImGuiTheme.StatusPill(mod.ErrorMessage, ImGuiTheme.TextBad);
                    }
                    GUILayout.EndVertical();
                }
            }
            GUILayout.EndScrollView();
        }

        private void DrawLogsTab(bool tr)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(tr ? $"Dosya: {ModLogger.LogFilePath}" : $"File: {ModLogger.LogFilePath}", ImGuiTheme.MutedLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(tr ? "Temizle" : "Clear", ImGuiTheme.Button, GUILayout.Width(80)))
            {
                ModLogger.ClearBuffer();
            }
            GUILayout.EndHorizontal();

            _logsScroll = GUILayout.BeginScrollView(_logsScroll, false, true);
            var entries = ModLogger.Snapshot();
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var e = entries[i];
                Color c = ImGuiTheme.TextMain;
                if (e.Level == "ERROR") c = ImGuiTheme.TextBad;
                else if (e.Level == "WARN") c = ImGuiTheme.TextWarn;
                var prev = GUI.color;
                GUI.color = c;
                GUILayout.Label($"[{e.Timestamp}] [{e.Source}] {e.Message}", ImGuiTheme.SmallLabel);
                GUI.color = prev;
            }
            GUILayout.EndScrollView();
        }

        private static void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
            catch
            {
            }
        }
    }
}
