using System;

namespace PopupLib.UI
{
    public sealed class SceneEventArgs : EventArgs
    {
        public string From { get; }
        public string To { get; }
        internal SceneEventArgs(string from, string to) { From = from; To = to; }
    }

    public sealed class MenuEventArgs : EventArgs
    {
        public MenuType From { get; }
        public MenuType To { get; }
        internal MenuEventArgs(MenuType from, MenuType to) { From = from; To = to; }
    }

    /// <summary>Changes in what the game is showing. Handlers that throw are logged and do not affect the others.</summary>
    public static class Events
    {
        public static event Action<SceneEventArgs> SceneLoaded;
        public static event Action<MenuEventArgs> MenuChanged;
        public static event Action<bool> SearchActiveChanged;
        public static event Action<bool> PauseActiveChanged;

        internal static void RaiseSceneLoaded(SceneEventArgs e) => Utils.GenericEventSafeInvoke(SceneLoaded, e);
        internal static void RaiseMenuChanged(MenuEventArgs e) => Utils.GenericEventSafeInvoke(MenuChanged, e);
        internal static void RaiseSearchActiveChanged(bool value) => Utils.GenericEventSafeInvoke(SearchActiveChanged, value);
        internal static void RaisePauseActiveChanged(bool value) => Utils.GenericEventSafeInvoke(PauseActiveChanged, value);
    }
}
