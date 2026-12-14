using System;
using LocalizeLib;
using PopupLib.UI.Elements;
using PopupLib.UI.Windows.Abstract;
using PopupLib.UI.Windows.Interfaces;

namespace PopupLib.UI.Windows
{
    /// <summary>A yes or no question. The result is true only if Yes was pressed.</summary>
    public class PromptWindow : BaseMessageWindow, IResultWindow<bool?>
    {
        private bool? result;

        public PromptWindow(LocalString message) : base(message) { }

        public PromptWindow(LocalString message, LocalString title) : base(message, title) { }

        public LocalString YesText { get; set; } = CommonStrings.Yes;
        public LocalString NoText { get; set; } = CommonStrings.No;

        public ActionButton YesButton { get; protected set; }
        public ActionButton NoButton { get; protected set; }

        /// <summary>True for Yes, false for No. Null if the window was closed some other way.</summary>
        /// <exception cref="InvalidOperationException">The window has not completed yet.</exception>
        public bool? Result
        {
            get
            {
                if (!Completed) throw new InvalidOperationException("The prompt has not been answered yet.");
                return result;
            }
        }

        protected override void ComposeFooter(Row footer)
        {
            YesButton = footer.Add(new ActionButton(YesText ?? CommonStrings.Yes, () => Answer(true)));
            NoButton = footer.Add(new ActionButton(NoText ?? CommonStrings.No, () => Answer(false), ButtonEmphasis.Secondary));
        }

        protected void Answer(bool yes)
        {
            result = yes;
            Close(CloseReason.Button);
        }

        protected override void OnReset()
        {
            result = null;
        }
    }
}
