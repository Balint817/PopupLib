using LocalizeLib;
using PopupLib.UI.Elements;
using PopupLib.UI.Windows.Abstract;

namespace PopupLib.UI.Windows
{
    /// <summary>A message with a single OK button.</summary>
    public class MessageWindow : BaseMessageWindow
    {
        public MessageWindow(LocalString message) : base(message) { }

        public MessageWindow(LocalString message, LocalString title) : base(message, title) { }

        public LocalString ButtonText { get; set; } = CommonStrings.Ok;

        public ActionButton OkButton { get; protected set; }

        protected override void ComposeFooter(Row footer)
        {
            OkButton = footer.Add(new ActionButton(ButtonText ?? CommonStrings.Ok, () => Close(CloseReason.Button)));
        }
    }
}
