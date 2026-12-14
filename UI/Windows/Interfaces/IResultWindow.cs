namespace PopupLib.UI.Windows.Interfaces
{
    /// <summary>A window that produces a value. Reading it before the window completed throws.</summary>
    public interface IResultWindow<out T>
    {
        T Result { get; }
    }
}
