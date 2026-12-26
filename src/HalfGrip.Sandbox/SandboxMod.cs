using System.IO;
using HalfGrip.ModLoader;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HalfGrip.Sandbox
{
    public sealed class SandboxMod : HalfGripModBase
    {
        private ModContext _ctx;
        private SandboxConfig _cfg;
        private SandboxService _svc;
        private SandboxUI _ui;
        private float _toastUntil;

        public override void OnLoad(ModContext context)
        {
            _ctx = context;
            _cfg = SandboxConfig.Load(Path.Combine(context.ModDirectory, "config.json"));
            _svc = new SandboxService(context, _cfg);
            _ui = new SandboxUI(context, _cfg, _svc);

            if (ModLoaderHost.Instance != null)
            {
                _svc.HookLiveStats(ModLoaderHost.Instance);
            }

            if (_cfg.showStartupToast)
            {
                _toastUntil = Time.unscaledTime + 7f;
            }

            context.Log.Info($"Half Grip Sandbox loaded! Press {_cfg.hotkey} to toggle, F8 for ModLoader.");
        }

        public override void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (ModLoaderHost.Instance != null)
            {
                _svc.HookLiveStats(ModLoaderHost.Instance);
            }
            if (_svc.FreezeEnemies)
            {
                _svc.SetFreezeEnemies(true);
            }
            if (_svc.InvincibleEnemies)
            {
                _svc.SetInvincibleEnemies(true);
            }
        }

        public override void OnUpdate()
        {
            if (Input.GetKeyDown(_cfg.GetHotkey()))
            {
                _ui?.Toggle();
            }

            _svc?.Tick();
        }

        public override void OnGUI()
        {
            if (Time.unscaledTime < _toastUntil && (_ui == null || !_ui.IsOpen))
            {
                ImGuiTheme.Ensure();
                bool tr = _ctx.Settings.IsTurkish;
                string msg = tr
                    ? $"Half Grip ModLoader aktif  |  [{_cfg.hotkey}] Sandbox   [F8] Modlar"
                    : $"Half Grip ModLoader active  |  [{_cfg.hotkey}] Sandbox   [F8] Mods";
                GUI.Box(new Rect(14, 14, 390, 30), msg, ImGuiTheme.Box);
            }

            _ui?.Draw();
        }

        public override void OnUnload()
        {
            _svc?.ClearTimeScale();
            _svc?.ResetLiveStats();
            _svc?.RestoreCheatsFlagOnUnload();
            _ui?.SetOpen(false);
        }
    }
}
