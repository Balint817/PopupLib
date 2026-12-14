namespace PopupLib.UI.Windows
{
    public enum CloseReason
    {
        /// <summary>Close() was called from code.</summary>
        Programmatic,
        /// <summary>A button inside the window asked to close it.</summary>
        Button,
        Backdrop,
        Escape,
        /// <summary>Another window was shown with ShowMode.Replace.</summary>
        Replaced,
        SceneChange,
        Shutdown,
    }

    public enum ShowMode
    {
        /// <summary>Wait until every other window is closed.</summary>
        Queue,
        /// <summary>Open immediately, on top of whatever is already open.</summary>
        Stack,
        /// <summary>Close everything else, then open.</summary>
        Replace,
    }

    public sealed class CloseRequest
    {
        public CloseReason Reason { get; }
        /// <summary>Set to true to keep the window open.</summary>
        public bool Cancel { get; set; }
        internal CloseRequest(CloseReason reason) { Reason = reason; }
    }
}
