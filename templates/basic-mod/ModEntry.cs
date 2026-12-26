using HalfGrip.ModLoader;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace __NAMESPACE__
{
    public sealed class __CLASS_NAME__ : HalfGripModBase
    {
        private ModContext _ctx;

        public override void OnLoad(ModContext context)
        {
            _ctx = context;
            _ctx.Log.Info("__MOD_NAME__ loaded!");
        }

        public override void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _ctx.Log.Info("Scene loaded: " + scene.name);
        }

        public override void OnUpdate()
        {
            // Runs every frame
        }
    }
}
