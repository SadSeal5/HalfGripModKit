using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace HalfGrip.ModLoader
{
    [Serializable]
    public sealed class ModLoaderSettings
    {
        public string language = "tr";
        public string managerHotkey = "F8";
        public List<string> disabledMods = new List<string>();
        public List<string> loadOrder = new List<string>();

        [JsonIgnore]
        public string FilePath { get; private set; }

        [JsonIgnore]
        public bool IsTurkish => string.Equals(language, "tr", StringComparison.OrdinalIgnoreCase);

        public KeyCode GetManagerKeyCode()
        {
            if (Enum.TryParse<KeyCode>(managerHotkey, true, out var key))
            {
                return key;
            }
            return KeyCode.F8;
        }

        public bool IsModEnabled(string modId, bool manifestDefault)
        {
            if (string.IsNullOrEmpty(modId))
            {
                return manifestDefault;
            }
            if (disabledMods != null && disabledMods.Exists(x => string.Equals(x, modId, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }
            return true;
        }

        public void SetModEnabled(string modId, bool enabled)
        {
            if (disabledMods == null)
            {
                disabledMods = new List<string>();
            }
            disabledMods.RemoveAll(x => string.Equals(x, modId, StringComparison.OrdinalIgnoreCase));
            if (!enabled)
            {
                disabledMods.Add(modId);
            }
            Save();
        }

        public static ModLoaderSettings Load(string path, ModLogger log)
        {
            ModLoaderSettings settings = null;
            if (File.Exists(path))
            {
                try
                {
                    settings = JsonConvert.DeserializeObject<ModLoaderSettings>(File.ReadAllText(path));
                }
                catch (Exception ex)
                {
                    log?.Warn("Failed to read modloader.json, resetting defaults: " + ex.Message);
                }
            }

            if (settings == null)
            {
                settings = new ModLoaderSettings();
            }
            if (settings.disabledMods == null) settings.disabledMods = new List<string>();
            if (settings.loadOrder == null) settings.loadOrder = new List<string>();
            if (string.IsNullOrWhiteSpace(settings.language)) settings.language = "tr";
            if (string.IsNullOrWhiteSpace(settings.managerHotkey)) settings.managerHotkey = "F8";

            settings.FilePath = path;
            if (!File.Exists(path))
            {
                settings.Save();
            }
            return settings;
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(FilePath))
            {
                return;
            }
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(FilePath, JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[HalfGrip.ModLoader] Could not save modloader.json: " + ex.Message);
            }
        }
    }
}
