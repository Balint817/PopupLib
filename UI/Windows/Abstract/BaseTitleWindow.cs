using LocalizeLib;

namespace PopupLib.UI.Windows.Abstract
{
    /// <summary>A window with a title in its header.</summary>
    public abstract class BaseTitleWindow : BaseWindow
    {
        protected BaseTitleWindow() { }

        protected BaseTitleWindow(LocalString title)
        {
            Title = title;
        }

        /// <summary>Shown in the header. The window has no header while this is null and no close button is shown.</summary>
        public LocalString Title { get; set; }

        protected override LocalString HeaderTitle => Title;
    }
}
