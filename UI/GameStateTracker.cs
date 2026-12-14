using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using PopupLib.Interop;
using UnityEngine;

namespace PopupLib.UI
{
    /// <summary>
    /// Feeds PopupUtils. It only watches: every hook is a prefix that returns nothing, and a hook whose class or
    /// method is missing is skipped with a log line. Classes are looked up by name when the mod starts, so a
    /// renamed game class costs one hook and not the whole mod.
    /// </summary>
    internal static class GameStateTracker
    {
        private delegate void Handler(object instance, object[] args);

        private readonly struct Rule
        {
            public readonly string Type;
            public readonly string Method;
            public readonly Handler Handler;
            public readonly bool Inherited;
            public Rule(string type, string method, Handler handler, bool inherited = false) { Type = type; Method = method; Handler = handler; Inherited = inherited; }
        }

        private static readonly Dictionary<MethodBase, Handler> handlers = new Dictionary<MethodBase, Handler>();
        private static bool menuSceneSeen;

        public static void Install(HarmonyLib.Harmony harmony)
        {
            var hook = typeof(GameStateTracker).GetMethod(nameof(Hook), BindingFlags.Static | BindingFlags.NonPublic);
            int installed = 0, skipped = 0;
            foreach (var rule in Rules())
            {
                try
                {
                    var type = Il2.FindGameType(rule.Type);
                    int found = 0;
                    if (type != null)
                    {
                        // Declared methods only, an inherited one would also fire for every sibling class.
                        // Every overload counts, some of the targets have more than one.
                        // A rule marked Inherited also accepts a method declared in a base class; its handler has to
                        // check the instance, because the base method runs for every sibling class too.
                        var flags = (rule.Inherited ? BindingFlags.Default : BindingFlags.DeclaredOnly) | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                        foreach (var method in type.GetMethods(flags))
                        {
                            if (method.Name != rule.Method || method.IsAbstract) continue;
                            handlers[method] = rule.Handler;
                            harmony.Patch(method, prefix: new HarmonyMethod(hook));
                            found++;
                        }
                    }
                    if (found == 0)
                    {
                        skipped++;
                        Log.Debug("Game state hook skipped, not found: " + rule.Type + "." + rule.Method);
                    }
                    else
                    {
                        installed++;
                    }
                }
                catch (Exception e)
                {
                    skipped++;
                    Log.Debug("Game state hook failed for " + rule.Type + "." + rule.Method + ": " + e.Message);
                }
            }
            Log.Info("Game state hooks: " + installed + " installed, " + skipped + " skipped.");
        }

        public static void OnSceneLoaded(string scene)
        {
            PopupUtils.IsSearchOpen = false;
            PopupUtils.IsGamePaused = false;
            PopupUtils.CurrentScene = scene;
            switch (scene)
            {
                case SceneDefinitions.MainMenu:
                    // Later loads of the menu scene are followed by the hooks that know which page is showing.
                    if (!menuSceneSeen) PopupUtils.ActiveMenu = MenuType.MainMenu;
                    menuSceneSeen = true;
                    break;
                case SceneDefinitions.Loading: PopupUtils.ActiveMenu = MenuType.Loading; break;
                case SceneDefinitions.InGame: PopupUtils.ActiveMenu = MenuType.InGame; break;
                case SceneDefinitions.WelcomeScreen: PopupUtils.ActiveMenu = MenuType.Welcome; break;
                default: PopupUtils.ActiveMenu = MenuType.Unknown; break;
            }
        }

        // Harmony fills the parameters by name.
        private static void Hook(MethodBase __originalMethod, object __instance, object[] __args)
        {
            try
            {
                if (handlers.TryGetValue(__originalMethod, out var handler)) handler(__instance, __args);
            }
            catch (Exception e)
            {
                Log.Debug("Game state hook error: " + e.Message);
            }
        }

        private static IEnumerable<Rule> Rules()
        {
            // Main menu tabs. MenuSelect.OnToggleChanged is (listIndex, index, isOn).
            yield return new Rule("MenuSelect", "OnToggleChanged", (_, a) =>
            {
                if (a.Length >= 3 && Convert.ToBoolean(a[2])) SetFromGameMenu(Convert.ToInt32(a[1]));
            });
            yield return new Rule("MenuSelect", "SetOn", (_, a) =>
            {
                PopupUtils.IsSearchOpen = false;
                SetFromGameMenu(Convert.ToInt32(a[0]));
            });

            // Entries of the settings list. The indices are the ones PopupLib 2.1.2 used, they cannot be
            // checked against the game dump because method bodies are not in it.
            yield return new Rule("OptionSelect", "OnClicked", (_, a) =>
            {
                switch (Convert.ToInt32(a[1]))
                {
                    case 2: PopupUtils.ActiveMenu = MenuType.Settings_Audio; break;
                    case 3: PopupUtils.ActiveMenu = MenuType.Settings_Display; break;
                    case 4: PopupUtils.ActiveMenu = MenuType.Settings_Controls; break;
                    case 5: PopupUtils.ActiveMenu = MenuType.Settings_Offset; break;
                    case 6: PopupUtils.ActiveMenu = MenuType.Settings_Streamer; break;
                    case 7: PopupUtils.ActiveMenu = MenuType.Settings_Credits; break;
                    case 10: PopupUtils.ActiveMenu = MenuType.Settings_QA; break;
                    case 15: PopupUtils.ActiveMenu = MenuType.Settings_GoodsStore; break;
                }
            });

            // Leaving a settings page returns to the settings list.
            foreach (var pair in new[]
            {
                ("PnlAnchorMode", "OnDisablePnl"), ("PnlCredits", "OnDisable"), ("PnlGraphicSetting", "OnDisable"),
                ("PnlInputPc", "OnDisablePnl"), ("PnlOffsetOption", "OnDisable"), ("PnlQaSelect", "OnDisablePnl"),
                ("VolumeSelect", "OnDisablePnl"),
            })
            {
                yield return new Rule(pair.Item1, pair.Item2, (_, a) => PopupUtils.ActiveMenu = MenuType.Settings);
            }

            yield return new Rule("PnlBackgroundSetting", "Awake", (_, a) => PopupUtils.ActiveMenu = MenuType.Settings_Display_Brightness);
            yield return new Rule("PnlBackgroundSetting", "OnDisable", (_, a) => PopupUtils.ActiveMenu = MenuType.Settings_Display);
            yield return new Rule("PnlFeverSetting", "OnEnable", (_, a) => PopupUtils.ActiveMenu = MenuType.Settings_Display_FeverBG);
            yield return new Rule("PnlFeverSetting", "OnBackClicked", (_, a) => PopupUtils.ActiveMenu = MenuType.Settings_Display);

            // Other screens
            yield return new Rule("PnlDlc", "OnEnable", (_, a) => PopupUtils.ActiveMenu = MenuType.Shop);
            yield return new Rule("PnlDlc", "OnDisable", (_, a) => PopupUtils.ActiveMenu = MenuType.LevelSelect);
            yield return new Rule("PnlStage", "OnEnable", (_, a) => PopupUtils.ActiveMenu = MenuType.LevelSelect);
            yield return new Rule("PnlFail", "OnEnable", (_, a) => PopupUtils.ActiveMenu = MenuType.FailScreen);
            yield return new Rule("PnlVictory", "OnVictory", (_, a) => PopupUtils.ActiveMenu = MenuType.Victory);
            yield return new Rule("UISelectManage", "OnEnable", (self, a) =>
            {
                if (self is Component component && component.gameObject.name == "PnlHome")
                {
                    PopupUtils.ActiveMenu = MenuType.MainMenu;
                }
            });

            // Pause and music search
            yield return new Rule("GameMainPnlPause", "Show", (_, a) => PopupUtils.IsGamePaused = true);
            yield return new Rule("GameMainPnlPause", "OnYesClicked", (_, a) => PopupUtils.IsGamePaused = false);
            yield return new Rule("PnlMusicTag", "OnEnablePnl", (_, a) => PopupUtils.IsSearchOpen = true);
            yield return new Rule("PnlMusicTag", "OnDisable", (i, a) =>
            {
                if (i != null && i.GetType().Name == "PnlMusicTag") PopupUtils.IsSearchOpen = false;
            }, inherited: true);
        }

        private static void SetFromGameMenu(int value)
        {
            // The game's own MenuType flags: Option 0, Elfin 1, Role 2, Trove 4, Achv 8.
            switch (value)
            {
                case 0: PopupUtils.ActiveMenu = MenuType.Settings; break;
                case 1: PopupUtils.ActiveMenu = MenuType.Elfins; break;
                case 2: PopupUtils.ActiveMenu = MenuType.Characters; break;
                case 4: PopupUtils.ActiveMenu = MenuType.Trove; break;
                case 8: PopupUtils.ActiveMenu = MenuType.Achievements; break;
            }
        }
    }
}
