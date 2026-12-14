using System;
using LocalizeLib;
using PopupLib.UI.Elements;
using PopupLib.UI.Windows.Abstract;

namespace PopupLib.UI.Windows
{
    /// <summary>
    /// The general purpose window. Add elements to Body and Footer from the Composing event, or inherit
    /// from it and override the Compose methods.
    /// <code>
    /// var window = new Window("Settings") { ShowCloseButton = true };
    /// window.Composing += w =>
    /// {
    ///     w.Body.Add(new Label("Pick one"));
    ///     w.Footer.Add(new ActionButton("Done", () => w.Close(CloseReason.Button)));
    /// };
    /// window.Show();
    /// </code>
    /// </summary>
    public class Window : BaseTitleWindow
    {
        public Window() { }

        public Window(LocalString title) : base(title) { }

        /// <summary>Raised every time the window is shown, after the header, body and footer were created and before they are built.</summary>
        public event Action<Window> Composing;

        protected override void Compose()
        {
            base.Compose();
            try { Composing?.Invoke(this); }
            catch (Exception e) { Fail("Composing handler", e); }
        }
    }
}
