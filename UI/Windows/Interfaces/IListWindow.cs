namespace PopupLib.UI.Windows.Interfaces
{
    /// <summary>A window that shows a list of entries and tracks which one is selected.</summary>
    public interface IListWindow
    {
        int Count { get; }

        /// <summary>The selected entry, or -1 while nothing is selected.</summary>
        int SelectedIndex { get; }

        void Select(int index);
    }
}
