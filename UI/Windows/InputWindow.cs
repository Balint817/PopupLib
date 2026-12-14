using System;
using LocalizeLib;
using PopupLib.UI.Elements;
using PopupLib.UI.Windows.Abstract;
using PopupLib.UI.Windows.Interfaces;
using UnityEngine;

namespace PopupLib.UI.Windows
{
    /// <summary>
    /// A text prompt. The result is the entered text, or null if the window was cancelled.
    /// <see cref="Text"/> is optional and shows above the box.
    /// </summary>
    public class InputWindow : BaseMessageWindow, IResultWindow<string>
    {
        private string result;
        private bool confirmed;

        public InputWindow(LocalString title = null) : base(null, title) { }

        public string InitialText { get; set; } = string.Empty;
        public LocalString Placeholder { get; set; }
        public bool Multiline { get; set; }
        public int CharacterLimit { get; set; }

        /// <summary>Return false to grey out the OK button for the current text.</summary>
        public Func<string, bool> Validator { get; set; }

        public LocalString OkText { get; set; } = CommonStrings.Ok;
        public LocalString CancelText { get; set; } = CommonStrings.Cancel;

        public TextBox Input { get; protected set; }
        public ActionButton OkButton { get; protected set; }
        public ActionButton CancelButton { get; protected set; }

        /// <summary>True if OK was pressed. Needed to tell an empty answer from a cancelled window.</summary>
        public bool Confirmed
        {
            get
            {
                if (!Completed) throw new InvalidOperationException("The window has not been answered yet.");
                return confirmed;
            }
        }

        /// <exception cref="InvalidOperationException">The window has not completed yet.</exception>
        public string Result
        {
            get
            {
                if (!Completed) throw new InvalidOperationException("The window has not been answered yet.");
                return result;
            }
        }

        protected override void ComposeBody(Column body)
        {
            base.ComposeBody(body);

            Input = body.Add(new TextBox(InitialText)
            {
                Multiline = Multiline,
                CharacterLimit = CharacterLimit,
                FocusOnOpen = true,
            });
            if (Placeholder != null) Input.PlaceholderLocal = Placeholder;
            Input.Changed += _ => UpdateOk();
            Input.EditEnded += OnEditEnded;
        }

        protected override void ComposeFooter(Row footer)
        {
            OkButton = footer.Add(new ActionButton(OkText ?? CommonStrings.Ok, Confirm));
            CancelButton = footer.Add(new ActionButton(CancelText ?? CommonStrings.Cancel,
                () => Close(CloseReason.Button), ButtonEmphasis.Secondary));
            UpdateOk();
        }

        protected void Confirm()
        {
            if (!IsValid()) return;
            result = Input != null ? Input.Value : InitialText;
            confirmed = true;
            Close(CloseReason.Button);
        }

        protected override void OnReset()
        {
            result = null;
            confirmed = false;
        }

        private bool IsValid() => Validator == null || Validator(Input != null ? Input.Value : InitialText);

        private void UpdateOk()
        {
            if (OkButton != null) OkButton.Interactable = IsValid();
        }

        private void OnEditEnded(string text)
        {
            // EditEnded also fires when the box simply loses focus, only Enter counts as a confirmation.
            if (Multiline) return;
            bool enter;
            try { enter = UnityEngine.Input.GetKey(KeyCode.Return) || UnityEngine.Input.GetKey(KeyCode.KeypadEnter); }
            catch (Exception) { enter = false; }
            if (enter) Confirm();
        }
    }
}
