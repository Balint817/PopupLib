using LocalizeLib;
using PopupLib.UI.Elements;
using UnityEngine;

namespace PopupLib.UI.Windows.Abstract
{
    /// <summary>A titled window with a block of text on top. The button row is up to the subclass.</summary>
    public abstract class BaseMessageWindow : BaseTitleWindow
    {
        protected BaseMessageWindow() { }

        protected BaseMessageWindow(LocalString text, LocalString title = null) : base(title)
        {
            Text = text;
        }

        /// <summary>The message. Supports Unity rich text and the link tag of PopupLib.</summary>
        public LocalString Text { get; set; }

        public TextAnchor TextAlignment { get; set; } = TextAnchor.UpperCenter;

        /// <summary>Open links in the message with the system browser. Only http and https addresses are opened.</summary>
        public bool OpenLinks { get; set; } = true;

        public Label MessageLabel { get; protected set; }

        /// <summary>Raised when a link in the message is clicked, with the link's id.</summary>
        public event System.Action<BaseMessageWindow, string> LinkClicked;

        protected override void ComposeBody(Column body)
        {
            MessageLabel = null;
            if (Text == null) return;

            MessageLabel = new Label(Text) { Alignment = TextAlignment, OpenUrls = OpenLinks };
            MessageLabel.LinkClicked += id => LinkClicked?.Invoke(this, id);
            body.Add(MessageLabel);
        }
    }
}
