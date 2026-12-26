using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HalfGrip.ModLoader
{
    public sealed class ModLoaderHost : MonoBehaviour
    {
        public static ModLoaderHost Instance { get; private set; }

        public string GameRoot { get; private set; }
        public string ModsRoot { get; private set; }
        public ModLoaderSettings Settings { get; private set; }
        public ModLogger Log { get; private set; }
        public ModManagerUI ManagerUI { get; private set; }

        private readonly List<LoadedModInfo> _mods = new List<LoadedModInfo>();
        private readonly List<LoadedModInfo> _activeMods = new List<LoadedModInfo>();
        private readonly List<string> _searchDirs = new List<string>();
        private bool _resolverHooked;

        public IReadOnlyList<LoadedModInfo> Mods => _mods;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            GameRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            ModsRoot = Path.Combine(GameRoot, "Mods");
            Directory.CreateDirectory(ModsRoot);

            ModLogger.InitFile(Path.Combine(ModsRoot, "modloader.log"));
            Log = new ModLogger("ModLoader");
            Log.Info($"Initializing HalfGrip ModLoader v1.0.0 (Unity {Application.unityVersion})");
            Log.Info($"GameRoot: {GameRoot}");

            Settings = ModLoaderSettings.Load(Path.Combine(ModsRoot, "modloader.json"), Log);
            ManagerUI = new ModManagerUI(this);

            HookAssemblyResolver();
            SceneManager.sceneLoaded += OnSceneLoaded;

            DiscoverAndLoadMods();
        }

        private void HookAssemblyResolver()
        {
            if (_resolverHooked) return;
            _resolverHooked = true;
            AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
            {
                try
                {
                    var name = new AssemblyName(args.Name).Name + ".dll";
                    for (int i = 0; i < _searchDirs.Count; i++)
                    {
                        var candidate = Path.Combine(_searchDirs[i], name);
                        if (File.Exists(candidate))
                        {
                            return Assembly.LoadFrom(candidate);
                        }
                    }
                }
                catch
                {
                }
                return null;
            };
        }

        private void DiscoverAndLoadMods()
        {
            _mods.Clear();
            _activeMods.Clear();
            _searchDirs.Clear();

            string[] subDirs;
            try
            {
                subDirs = Directory.GetDirectories(ModsRoot);
            }
            catch (Exception ex)
            {
                Log.Exception("Failed scanning Mods directory", ex);
                return;
            }

            var byId = new Dictionary<string, LoadedModInfo>(StringComparer.OrdinalIgnoreCase);

            foreach (var dir in subDirs)
            {
                string manifestPath = Path.Combine(dir, "mod.json");
                if (!File.Exists(manifestPath))
                {
                    continue;
                }

                try
                {
                    var json = File.ReadAllText(manifestPath);
                    var manifest = JsonConvert.DeserializeObject<ModManifest>(json);
                    if (manifest == null || string.IsNullOrWhiteSpace(manifest.id))
                    {
                        Log.Warn($"Skipping {manifestPath}: missing 'id'.");
                        continue;
                    }
                    if (manifest.dependencies == null) manifest.dependencies = new List<string>();
                    if (string.IsNullOrWhiteSpace(manifest.name)) manifest.name = manifest.id;

                    if (byId.ContainsKey(manifest.id))
                    {
                        Log.Warn($"Duplicate mod id '{manifest.id}' in {dir}; skipping.");
                        continue;
                    }

                    bool enabledCfg = Settings.IsModEnabled(manifest.id, manifest.enabled);
                    string asmPath = string.IsNullOrWhiteSpace(manifest.entryAssembly)
                        ? string.Empty
                        : Path.Combine(dir, manifest.entryAssembly);

                    var info = new LoadedModInfo
                    {
                        Manifest = manifest,
                        FolderPath = dir,
                        AssemblyPath = asmPath,
                        EnabledInConfig = enabledCfg,
                        State = enabledCfg ? ModState.Pending : ModState.Disabled
                    };

                    _searchDirs.Add(dir);
                    byId[manifest.id] = info;
                    _mods.Add(info);
                }
                catch (Exception ex)
                {
                    Log.Exception($"Failed reading manifest {manifestPath}", ex);
                }
            }

            Log.Info($"Discovered {_mods.Count} mod(s).");

            var ordered = TopologicalSort(_mods, byId);
            foreach (var mod in ordered)
            {
                if (!mod.EnabledInConfig)
                {
                    Log.Info($"Mod disabled: {mod.Manifest.id}");
                    continue;
                }

                if (mod.State == ModState.Error)
                {
                    continue;
                }

                LoadSingleMod(mod, byId);
            }
        }

        private List<LoadedModInfo> TopologicalSort(List<LoadedModInfo> mods, Dictionary<string, LoadedModInfo> byId)
        {
            var result = new List<LoadedModInfo>(mods.Count);
            var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Visit(LoadedModInfo info)
            {
                string id = info.Manifest.id;
                if (visited.Contains(id)) return;
                if (visiting.Contains(id))
                {
                    info.State = ModState.Error;
                    info.ErrorMessage = "Circular dependency detected.";
                    Log.Error($"Circular dependency involving '{id}'.");
                    return;
                }

                visiting.Add(id);
                if (info.Manifest.dependencies != null)
                {
                    foreach (var depId in info.Manifest.dependencies)
                    {
                        if (byId.TryGetValue(depId, out var dep))
                        {
                            Visit(dep);
                        }
                    }
                }
                visiting.Remove(id);
                visited.Add(id);
                result.Add(info);
            }

            var initial = mods.OrderBy(m => m.Manifest.id, StringComparer.OrdinalIgnoreCase).ToList();
            if (Settings.loadOrder != null && Settings.loadOrder.Count > 0)
            {
                initial = initial.OrderBy(m =>
                {
                    int idx = Settings.loadOrder.FindIndex(x => string.Equals(x, m.Manifest.id, StringComparison.OrdinalIgnoreCase));
                    return idx >= 0 ? idx : int.MaxValue;
                }).ThenBy(m => m.Manifest.id, StringComparer.OrdinalIgnoreCase).ToList();
            }

            foreach (var mod in initial)
            {
                Visit(mod);
            }
            return result;
        }

        private void LoadSingleMod(LoadedModInfo mod, Dictionary<string, LoadedModInfo> byId)
        {
            try
            {
                foreach (var depId in mod.Manifest.dependencies)
                {
                    if (!byId.TryGetValue(depId, out var dep) || dep.State != ModState.Loaded)
                    {
                        throw new InvalidOperationException($"Missing or failed dependency: {depId}");
                    }
                }

                if (string.IsNullOrEmpty(mod.AssemblyPath) || !File.Exists(mod.AssemblyPath))
                {
                    throw new FileNotFoundException("Entry assembly not found: " + mod.AssemblyPath);
                }

                var asm = Assembly.LoadFrom(mod.AssemblyPath);
                Type entryType = null;
                if (!string.IsNullOrWhiteSpace(mod.Manifest.entryType))
                {
                    entryType = asm.GetType(mod.Manifest.entryType, false);
                }
                else
                {
                    entryType = asm.GetTypes().FirstOrDefault(t =>
                        typeof(IHalfGripMod).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface);
                }

                if (entryType == null)
                {
                    throw new TypeLoadException($"Entry type '{mod.Manifest.entryType}' not found in {mod.Manifest.entryAssembly}.");
                }

                if (!(Activator.CreateInstance(entryType) is IHalfGripMod instance))
                {
                    throw new InvalidCastException($"Type '{entryType.FullName}' does not implement IHalfGripMod.");
                }

                var ctx = new ModContext(
                    mod.Manifest,
                    mod.FolderPath,
                    ModsRoot,
                    GameRoot,
                    new ModLogger(mod.Manifest.id),
                    Settings);

                instance.OnLoad(ctx);
                mod.Instance = instance;
                mod.State = ModState.Loaded;
                _activeMods.Add(mod);
                Log.Info($"Loaded mod: {mod.Manifest.name} ({mod.Manifest.id} v{mod.Manifest.version})");
            }
            catch (Exception ex)
            {
                mod.State = ModState.Error;
                mod.ErrorMessage = ex.Message;
                Log.Exception($"Failed loading mod '{mod.Manifest.id}'", ex);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            for (int i = 0; i < _activeMods.Count; i++)
            {
                try
                {
                    _activeMods[i].Instance?.OnSceneLoaded(scene, mode);
                }
                catch (Exception ex)
                {
                    Log.Exception($"Error in OnSceneLoaded for {_activeMods[i].Manifest.id}", ex);
                }
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(Settings.GetManagerKeyCode()))
            {
                ManagerUI?.Toggle();
            }

            for (int i = 0; i < _activeMods.Count; i++)
            {
                try
                {
                    _activeMods[i].Instance?.OnUpdate();
                }
                catch (Exception ex)
                {
                    Log.Exception($"Error in OnUpdate for {_activeMods[i].Manifest.id}", ex);
                }
            }
        }

        private void LateUpdate()
        {
            OverlayInputGuard.Maintain();

            for (int i = 0; i < _activeMods.Count; i++)
            {
                try
                {
                    _activeMods[i].Instance?.OnLateUpdate();
                }
                catch (Exception ex)
                {
                    Log.Exception($"Error in OnLateUpdate for {_activeMods[i].Manifest.id}", ex);
                }
            }
        }

        private void OnGUI()
        {
            for (int i = 0; i < _activeMods.Count; i++)
            {
                try
                {
                    _activeMods[i].Instance?.OnGUI();
                }
                catch (Exception ex)
                {
                    Log.Exception($"Error in OnGUI for {_activeMods[i].Manifest.id}", ex);
                }
            }

            ManagerUI?.Draw();
        }

        private void OnApplicationQuit()
        {
            OverlayInputGuard.ReleaseAll();
            for (int i = _activeMods.Count - 1; i >= 0; i--)
            {
                try
                {
                    _activeMods[i].Instance?.OnUnload();
                }
                catch (Exception ex)
                {
                    Log.Exception($"Error in OnUnload for {_activeMods[i].Manifest.id}", ex);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                OverlayInputGuard.ReleaseAll();
                Instance = null;
            }
        }
    }
}
