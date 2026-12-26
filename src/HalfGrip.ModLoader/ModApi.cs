using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace HalfGrip.ModLoader
{
    public interface IHalfGripMod
    {
        void OnLoad(ModContext context);
        void OnUnload();
        void OnSceneLoaded(Scene scene, LoadSceneMode mode);
        void OnUpdate();
        void OnLateUpdate();
        void OnGUI();
    }

    public abstract class HalfGripModBase : IHalfGripMod
    {
        public virtual void OnLoad(ModContext context) { }
        public virtual void OnUnload() { }
        public virtual void OnSceneLoaded(Scene scene, LoadSceneMode mode) { }
        public virtual void OnUpdate() { }
        public virtual void OnLateUpdate() { }
        public virtual void OnGUI() { }
    }

    [Serializable]
    public class ModManifest
    {
        public string id = "";
        public string name = "";
        public string version = "1.0.0";
        public string author = "Unknown";
        public string description = "";
        public string entryAssembly = "";
        public string entryType = "";
        public bool enabled = true;
        public List<string> dependencies = new List<string>();
    }

    public enum ModState
    {
        Pending,
        Loaded,
        Disabled,
        Error
    }

    public sealed class LoadedModInfo
    {
        public ModManifest Manifest { get; internal set; }
        public string FolderPath { get; internal set; }
        public string AssemblyPath { get; internal set; }
        public ModState State { get; internal set; }
        public string ErrorMessage { get; internal set; }
        public IHalfGripMod Instance { get; internal set; }
        public bool EnabledInConfig { get; internal set; }
    }

    public sealed class ModContext
    {
        public ModManifest Manifest { get; }
        public string ModDirectory { get; }
        public string ModsRootDirectory { get; }
        public string GameRootDirectory { get; }
        public ModLogger Log { get; }
        public ModLoaderSettings Settings { get; }

        public ModContext(
            ModManifest manifest,
            string modDirectory,
            string modsRootDirectory,
            string gameRootDirectory,
            ModLogger logger,
            ModLoaderSettings settings)
        {
            Manifest = manifest;
            ModDirectory = modDirectory;
            ModsRootDirectory = modsRootDirectory;
            GameRootDirectory = gameRootDirectory;
            Log = logger;
            Settings = settings;
        }
    }
}
