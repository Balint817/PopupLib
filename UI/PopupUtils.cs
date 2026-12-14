using System;
using System.Reflection;
using LocalizeLib;
using PopupLib.Interop;

namespace PopupLib.UI
{
    /// <summary>
    /// What the game is showing right now, plus the toast helper. The state comes from passive hooks
    /// (see GameStateTracker); a hook that cannot be installed leaves its part of the state at the last known value.
    /// The windows themselves never depend on it.
    /// </summary>
    public static class PopupUtils
    {
        private static string currentScene = SceneDefinitions.GameNotYetLoaded;
        private static MenuType activeMenu = MenuType.None;
        private static bool searchOpen;
        private static bool paused;

        public static string CurrentScene
        {
            get => currentScene;
            internal set
            {
                if (currentScene == value) return;
                var args = new SceneEventArgs(currentScene, value);
                currentScene = value;
                Events.RaiseSceneLoaded(args);
            }
        }

        /// <summary>The menu currently showing. Settable so a mod that adds its own page can report it.</summary>
        public static MenuType ActiveMenu
        {
            get => activeMenu;
            set
            {
                if (activeMenu == value) return;
                var args = new MenuEventArgs(activeMenu, value);
                activeMenu = value;
                Events.RaiseMenuChanged(args);
            }
        }

        public static bool IsSearchOpen
        {
            get => searchOpen;
            internal set
            {
                if (searchOpen == value) return;
                searchOpen = value;
                Events.RaiseSearchActiveChanged(value);
            }
        }

        public static bool IsGamePaused
        {
            get => paused;
            internal set
            {
                if (paused == value) return;
                paused = value;
                Events.RaisePauseActiveChanged(value);
            }
        }

        /// <summary>True while any PopupLib window is open or waiting for its turn.</summary>
        public static bool AnyManagedWindow() => WindowManager.AnyOpen || WindowManager.QueuedCount > 0;

        /// <summary>Shows the game's own short toast.</summary>
        public static void ShowInfo(object message) => ShowToast(message?.ToString() ?? string.Empty);

        public static void ShowInfo(LocalString message) => ShowToast(message?.Current() ?? string.Empty);

        public static void ShowInfoAndLog(object message)
        {
            string text = message?.ToString() ?? string.Empty;
            Log.Info(text);
            ShowToast(text);
        }

        public static void ShowInfoAndLog(object message, ConsoleColor color)
        {
            string text = message?.ToString() ?? string.Empty;
            Log.Info(text, color);
            ShowToast(text);
        }

        /// <summary>Shows the toast and logs it. The log line is English unless <paramref name="forceEnglishLog"/> is false, as in 2.1.2.</summary>
        public static void ShowInfoAndLog(LocalString message, bool forceEnglishLog = true)
        {
            if (message == null) return;
            Log.Info(forceEnglishLog ? message.English : message.Current());
            ShowToast(message.Current());
        }

        public static void ShowInfoAndLog(LocalString message, ConsoleColor color, bool forceEnglishLog = true)
        {
            if (message == null) return;
            Log.Info(forceEnglishLog ? message.English : message.Current(), color);
            ShowToast(message.Current());
        }

        public static void ShowInfoAndLog(LocalString message, bool forceEnglishLog, ConsoleColor color)
            => ShowInfoAndLog(message, color, forceEnglishLog);

        private static void ShowToast(string text)
        {
            try
            {
                GameShowText.ShowInfo(text);
            }
            catch (Exception e)
            {
                Log.Warn("Could not show the message \"" + text + "\": " + e);
            }
        }
    }
}
