using MelonLoader;
using PopupLib.UI;
using PopupLib.UI.Styling;

namespace PopupLib
{
    public class ModMain : MelonMod
    {
        /// <summary>True once PopupLib has started. Windows can be shown from then on, in any scene.</summary>
        public static bool IsLoaded { get; private set; }

        /// <summary>True if KeybindManager is installed, which KeybindWindow needs.</summary>
        public static bool IsKeybindsLoaded { get; private set; }

        public override void OnInitializeMelon()
        {
            Log.Init(LoggerInstance);
            IsKeybindsLoaded = Utils.IsAssemblyLoaded("KeybindManager");
            LocalizeLib.Utils.LanguageChanged += _ => Skin.Invalidate();
            GameStateTracker.Install(HarmonyInstance);
            IsLoaded = true;
            Log.Info("PopupLib " + Info.Version + " loaded" + (IsKeybindsLoaded ? " with KeybindManager." : "."));
        }

        public override void OnUpdate()
        {
            WindowManager.Tick();
        }

        public override void OnLateUpdate()
        {
            WindowManager.LateTick();
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            Skin.Invalidate();
            WindowManager.OnSceneLoaded(sceneName);
            GameStateTracker.OnSceneLoaded(sceneName);
        }

        public override void OnApplicationQuit()
        {
            WindowManager.CloseAll(UI.Windows.CloseReason.Shutdown);
        }
    }
}
