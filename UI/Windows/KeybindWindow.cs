using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using LocalizeLib;
using PopupLib.UI.Elements;
using PopupLib.UI.Windows.Abstract;
using PopupLib.UI.Windows.Interfaces;
using UnityEngine;

namespace PopupLib.UI.Windows
{
    /// <summary>
    /// Lets the player press the keys of a keybind. Every key that is pressed is added to the list, pressing it
    /// again takes it out. Return, or the OK button, accepts the keybind. Needs KeybindManager.
    /// </summary>
    public class KeybindWindow : BaseMessageWindow, IResultWindow<KeybindWindow.Output>
    {
        private static readonly LocalString DefaultText = "Press a key to add it:\n{0}\nConfirm to accept this keybind.";
        private static readonly LocalString DefaultTitle = "Keybind";

        private readonly List<KeyCode> keys = new List<KeyCode>();
        private IKeyBackend backend;
        private Output result;
        private Label keyLabel;

        public KeybindWindow() : this(DefaultText, DefaultTitle) { }

        public KeybindWindow(LocalString formattableText) : this(formattableText, DefaultTitle) { }

        public KeybindWindow(LocalString formattableText, LocalString title) : base(formattableText ?? DefaultText, title ?? DefaultTitle)
        {
            if (!IsKeybindManagerLoaded)
                throw new InvalidOperationException("KeybindWindow needs the KeybindManager mod.");
            TextAlignment = TextAnchor.MiddleCenter;
        }

        /// <summary>True if KeybindManager is installed. KeybindWindow cannot be created without it.</summary>
        public static bool IsKeybindManagerLoaded => ModMain.IsKeybindsLoaded;

        public LocalString OkText { get; set; } = CommonStrings.Ok;
        public LocalString CancelText { get; set; } = CommonStrings.Cancel;
        public LocalString ClearText { get; set; } = CommonStrings.Clear;

        public ActionButton OkButton { get; protected set; }

        /// <summary>The keys picked so far, in the order they were pressed.</summary>
        public IReadOnlyList<KeyCode> CurrentKeys => keys;

        /// <exception cref="InvalidOperationException">The window has not completed yet.</exception>
        public Output Result
        {
            get
            {
                if (!Completed) throw new InvalidOperationException("The window has not completed yet.");
                return result ?? Output.Cancel;
            }
        }

        public sealed class Output
        {
            internal static readonly Output Cancel = new Output(new KeyCode[0], string.Empty, true);

            internal Output(IList<KeyCode> keys, string keysAsString, bool cancelled)
            {
                Keys = new ReadOnlyCollection<KeyCode>(keys.ToArray());
                KeysAsString = keysAsString;
                Cancelled = cancelled;
            }

            public ReadOnlyCollection<KeyCode> Keys { get; }

            /// <summary>The keys in the format KeybindManager reads from config files.</summary>
            public string KeysAsString { get; }

            public bool Cancelled { get; }
        }

        protected override void ComposeBody(Column body)
        {
            keys.Clear();
            MessageLabel = null;
            keyLabel = body.Add(new Label(string.Empty) { Alignment = TextAlignment });
            keyLabel.Source = FormatText;
            MessageLabel = keyLabel;
        }

        protected override void ComposeFooter(Row footer)
        {
            OkButton = footer.Add(new ActionButton(OkText ?? CommonStrings.Ok, Confirm));
            footer.Add(new ActionButton(ClearText ?? CommonStrings.Clear, () => keys.Clear(), ButtonEmphasis.Secondary));
            footer.Add(new ActionButton(CancelText ?? CommonStrings.Cancel, () => Close(CloseReason.Button), ButtonEmphasis.Secondary));
            OkButton.Interactable = false;
        }

        protected override void OnShown()
        {
            backend = CreateBackend();
        }

        protected override void OnTick(float deltaTime)
        {
            if (backend == null) return;

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Confirm();
                return;
            }

            foreach (var key in backend.TakePressed())
            {
                if (key == KeyCode.Return || key == KeyCode.KeypadEnter) continue;
                if (!keys.Remove(key)) keys.Add(key);
            }
            if (OkButton != null) OkButton.Interactable = keys.Count > 0;
        }

        protected override void OnClosed(CloseReason reason)
        {
            DisposeBackend();
        }

        protected override void OnReset()
        {
            result = null;
            keys.Clear();
        }

        private void Confirm()
        {
            if (keys.Count == 0 || backend == null) return;
            result = new Output(keys, backend.ToConfigString(keys), false);
            Close(CloseReason.Button);
        }

        private string FormatText()
        {
            string shown = keys.Count == 0 ? "-" : string.Join(" + ", keys.Select(k => k.ToString()));
            string format = Text != null ? Text.Current() : "{0}";
            try { return string.Format(format, shown); }
            catch (FormatException) { return format; }
        }

        private void DisposeBackend()
        {
            var old = backend;
            backend = null;
            try { old?.Dispose(); }
            catch (Exception e) { Log.Error("Releasing the key listener", e); }
        }

        // Nothing outside this method and KeybindBackend may touch a KeybindManager type, so the window can
        // be loaded without the mod.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static IKeyBackend CreateBackend()
        {
            if (!ModMain.IsKeybindsLoaded) return null;
            return new KeybindBackend();
        }
    }

    internal interface IKeyBackend : IDisposable
    {
        /// <summary>Keys that went down this frame.</summary>
        IEnumerable<KeyCode> TakePressed();

        string ToConfigString(IEnumerable<KeyCode> keys);
    }

    internal sealed class KeybindBackend : IKeyBackend
    {
        private const KeyCode AnyNoMouse = (KeyCode)1000004;
        private readonly KeybindManager.KeybindListener listener = new KeybindManager.KeybindListener(AnyNoMouse);

        public IEnumerable<KeyCode> TakePressed()
        {
            var pressed = new List<KeyCode>();
            foreach (var info in KeybindManager.KeybindListener.SpecialKeyDict[AnyNoMouse].PressedKeys)
            {
                if (info.State == KeybindManager.KeyState.Press) pressed.Add(info.Key);
            }
            return pressed;
        }

        public string ToConfigString(IEnumerable<KeyCode> keys)
        {
            return KeybindManager.Utils.GetKeybindString(false, keys);
        }

        public void Dispose()
        {
            listener.Dispose();
        }
    }
}
