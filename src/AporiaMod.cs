using MelonLoader;
using Aporia;

[assembly: MelonInfo(typeof(AporiaMod), "Aporia", "0.1.0", "autumn, ML port")]
[assembly: MelonGame("VRChat", "VRChat")]

namespace Aporia
{
    public class AporiaMod : MelonMod
    {
        private bool _installed;
        private bool _qmBuilt;
        private float _nextQmTry;

        public override void OnInitializeMelon() => Log.Init(LoggerInstance);

        public override void OnUpdate()
        {
            // Deferred to the first frame: Setup() needs Unity graphics up (Shader.Find).
            if (!_installed)
            {
                _installed = true;
                AporiaImGui.Install();
            }

            // Poll for the Quick Menu once a second until the button-API templates resolve and the tab builds.
            if (_qmBuilt) return;
            if (UnityEngine.Time.unscaledTime < _nextQmTry) return;
            _nextQmTry = UnityEngine.Time.unscaledTime + 1f;
            try { _qmBuilt = AporiaQm.Build(LoggerInstance); }
            catch (System.Exception ex) { LoggerInstance.Warning("Aporia QM build attempt failed: " + ex.Message); }
        }
    }
}
