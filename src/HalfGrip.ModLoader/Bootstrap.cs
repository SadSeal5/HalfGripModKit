using UnityEngine;

namespace HalfGrip.ModLoader
{
    public static class Bootstrap
    {
        private static bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void Initialize()
        {
            if (_initialized || ModLoaderHost.Instance != null)
            {
                return;
            }

            _initialized = true;
            var go = new GameObject("~HalfGripModLoader")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ModLoaderHost>();
        }
    }
}
