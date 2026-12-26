using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace HalfGrip.Sandbox
{
    [Serializable]
    public sealed class SandboxConfig
    {
        public string hotkey = "F6";
        public bool achievementProtection = true;
        public bool showStartupToast = true;

        [JsonIgnore]
        public string FilePath { get; private set; }

        public KeyCode GetHotkey()
        {
            if (Enum.TryParse<KeyCode>(hotkey, true, out var key))
            {
                return key;
            }
            return KeyCode.F6;
        }

        public static SandboxConfig Load(string path)
        {
            SandboxConfig cfg = null;
            if (File.Exists(path))
            {
                try
                {
                    cfg = JsonConvert.DeserializeObject<SandboxConfig>(File.ReadAllText(path));
                }
                catch
                {
                }
            }
            if (cfg == null) cfg = new SandboxConfig();
            if (string.IsNullOrWhiteSpace(cfg.hotkey)) cfg.hotkey = "F6";
            cfg.FilePath = path;
            if (!File.Exists(path)) cfg.Save();
            return cfg;
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(FilePath)) return;
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(FilePath, JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch
            {
            }
        }
    }
}
