using System;
using System.IO;
using PopupLib.Interop;
using LocalizeLib;
using PopupLib.UI.Styling;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Elements
{
    public enum ButtonEmphasis
    {
        Primary,
        Secondary,
    }

    /// <summary>A push button that uses the skin's button sprite and transition.</summary>
    public class ActionButton : Element
    {
        private string label = string.Empty;
        private Func<string> labelSource;
        private string lastLabel;
        private bool interactable = true;
        private ButtonEmphasis emphasis;
        private Text text;
        private Image image;
        private UnityEngine.UI.Button button;

        public ActionButton() { }
        public ActionButton(string label, Action onClick = null, ButtonEmphasis emphasis = ButtonEmphasis.Primary)
        {
            this.label = label ?? string.Empty;
            this.emphasis = emphasis;
            if (onClick != null) Clicked += onClick;
        }
        public ActionButton(LocalString label, Action onClick = null, ButtonEmphasis emphasis = ButtonEmphasis.Primary)
        {
            Local = label;
            this.emphasis = emphasis;
            if (onClick != null) Clicked += onClick;
        }

        public event Action Clicked;

        public string Label
        {
            get => label;
            set { label = value ?? string.Empty; labelSource = null; ApplyLabel(); }
        }

        public LocalString Local
        {
            set { labelSource = value == null ? null : (Func<string>)(() => value.Current()); ApplyLabel(); }
        }

        public bool Interactable
        {
            get => interactable;
            set { interactable = value; if (button != null) button.interactable = value; }
        }

        public ButtonEmphasis Emphasis
        {
            get => emphasis;
            set { emphasis = value; ApplyLook(); }
        }

        /// <summary>Fires <see cref="Clicked"/> as if the button had been pressed.</summary>
        public void Click() => Fire();

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create("Button", parent);
            image = rt.gameObject.AddComponent<Image>();
            button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            ApplyLook();
            button.interactable = interactable;
            button.onClick.AddListener(Il2.Act(Fire));

            var group = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.padding = new RectOffset(24, 24, 10, 10);
            group.childAlignment = TextAnchor.MiddleCenter;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = true;
            group.childForceExpandHeight = true;

            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = Style.ButtonHeight;
            le.minWidth = Style.ButtonMinWidth;

            var textRt = UiFactory.Create("Text", rt);
            text = UiFactory.AddText(textRt.gameObject, Style, Style.ButtonSize, Style.ButtonTextColor, TextAnchor.MiddleCenter);
            lastLabel = null;
            ApplyLabel();
            ApplyLook();
            return rt.gameObject;
        }

        private void ApplyLook()
        {
            if (button == null) return;
            UiFactory.ApplyButtonLook(button, image, Style);
            bool primary = emphasis == ButtonEmphasis.Primary;
            image.color = primary ? Style.ButtonColor : Style.SecondaryButtonColor;
            if (text != null) text.color = primary ? Style.ButtonTextColor : Style.SecondaryButtonTextColor;
        }

        private void ApplyLabel()
        {
            if (text == null) return;
            string value = labelSource != null ? labelSource() : label;
            if (value == lastLabel) return;
            lastLabel = value;
            text.text = value;
        }

        protected internal override void Tick()
        {
            if (labelSource != null) ApplyLabel();
        }

        protected internal override void Restyle(Skin style)
        {
            base.Restyle(style);
            if (text == null) return;
            UiFactory.ApplyFont(text, style, style.ButtonSize, style.ButtonTextColor);
            ApplyLook();
        }

        private void Fire()
        {
            if (!interactable) return;
            try { Clicked?.Invoke(); }
            catch (Exception e) { Log.Error("Button click handler", e); }
        }

        internal override void Teardown()
        {
            text = null; image = null; button = null;
            base.Teardown();
        }
    }

    /// <summary>A text field built on the stock uGUI InputField.</summary>
    public class TextBox : Element
    {
        private string value = string.Empty;
        private InputField input;
        private Text placeholderText;

        public TextBox() { }
        public TextBox(string initial) { value = initial ?? string.Empty; }

        public string Value
        {
            get => input != null ? input.text : value;
            set { this.value = value ?? string.Empty; if (input != null) input.text = this.value; }
        }

        public string Placeholder { get; set; } = string.Empty;
        public LocalString PlaceholderLocal { get; set; }
        public int CharacterLimit { get; set; }
        public bool Multiline { get; set; }
        public bool Password { get; set; }
        /// <summary>Put the caret in this box as soon as the window opens.</summary>
        public bool FocusOnOpen { get; set; }

        public event Action<string> Changed;
        /// <summary>Raised when editing stops, either by Enter or by clicking away.</summary>
        public event Action<string> EditEnded;

        public void Focus()
        {
            if (input != null) input.ActivateInputField();
        }

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create("TextBox", parent);
            var bg = UiFactory.AddImage(rt.gameObject, Style.InsetSprite, Style.InputColor, Image.Type.Sliced, true);
            input = rt.gameObject.AddComponent<InputField>();
            input.targetGraphic = bg;

            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = Multiline ? Style.InputHeight * 3f : Style.InputHeight;

            var area = UiFactory.Create("Text Area", rt);
            UiFactory.Stretch(area, 24, 10, 24, 10);
            area.gameObject.AddComponent<RectMask2D>();

            var ph = UiFactory.Create("Placeholder", area);
            UiFactory.Stretch(ph);
            placeholderText = UiFactory.AddText(ph.gameObject, Style, Style.BodySize, Style.InputPlaceholderColor,
                Multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            placeholderText.fontStyle = FontStyle.Italic;
            placeholderText.text = PlaceholderLocal != null ? PlaceholderLocal.Current() : Placeholder;

            var tx = UiFactory.Create("Text", area);
            UiFactory.Stretch(tx);
            var body = UiFactory.AddText(tx.gameObject, Style, Style.BodySize, Style.InputTextColor,
                Multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            body.supportRichText = false;
            body.horizontalOverflow = Multiline ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;

            input.textComponent = body;
            input.placeholder = placeholderText;
            input.lineType = Multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            input.contentType = Password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.characterLimit = CharacterLimit;
            input.text = value;
            input.onValueChanged.AddListener(Il2.Act<string>(s =>
            {
                try { Changed?.Invoke(s); }
                catch (Exception e) { Log.Error("TextBox.Changed handler", e); }
            }));
            input.onEndEdit.AddListener(Il2.Act<string>(s =>
            {
                try { EditEnded?.Invoke(s); }
                catch (Exception e) { Log.Error("TextBox.EditEnded handler", e); }
            }));

            return rt.gameObject;
        }

        protected override void OnBuilt()
        {
            if (FocusOnOpen) input.ActivateInputField();
        }

        protected internal override void Tick()
        {
            if (PlaceholderLocal != null && placeholderText != null)
                placeholderText.text = PlaceholderLocal.Current();
        }

        internal override void Teardown()
        {
            if (input != null) value = input.text;
            input = null; placeholderText = null;
            base.Teardown();
        }
    }

    /// <summary>A labelled tick box. Clicking the label toggles it too.</summary>
    public class CheckBox : Element
    {
        private bool isChecked;
        private string label = string.Empty;
        private Func<string> labelSource;
        private string lastLabel;
        private Toggle toggle;
        private Text text;

        public CheckBox() { }
        public CheckBox(string label, bool isChecked = false) { this.label = label ?? string.Empty; this.isChecked = isChecked; }
        public CheckBox(LocalString label, bool isChecked = false) { Local = label; this.isChecked = isChecked; }

        public event Action<bool> Changed;

        public bool Checked
        {
            get => toggle != null ? toggle.isOn : isChecked;
            set { isChecked = value; if (toggle != null) toggle.isOn = value; }
        }

        public string Label { get => label; set { label = value ?? string.Empty; labelSource = null; ApplyLabel(); } }
        public LocalString Local { set { labelSource = value == null ? null : (Func<string>)(() => value.Current()); ApplyLabel(); } }

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create("CheckBox", parent);
            UiFactory.AddHitArea(rt.gameObject);

            var group = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 20f;
            group.childAlignment = TextAnchor.MiddleLeft;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;

            float box = Mathf.Round(Style.BodySize * 1.5f);
            var boxRt = UiFactory.Create("Box", rt);
            var boxImage = UiFactory.AddImage(boxRt.gameObject, Style.ButtonSprite, Style.CheckBoxColor, Image.Type.Sliced, false);
            var boxLe = boxRt.gameObject.AddComponent<LayoutElement>();
            boxLe.preferredWidth = box; boxLe.preferredHeight = box;
            boxLe.minWidth = box; boxLe.minHeight = box;

            var markRt = UiFactory.Create("Mark", boxRt);
            UiFactory.Stretch(markRt, box * 0.2f, box * 0.2f, box * 0.2f, box * 0.2f);
            var mark = UiFactory.AddImage(markRt.gameObject, Style.ButtonSprite, Style.CheckMarkColor, Image.Type.Sliced, false);

            var textRt = UiFactory.Create("Label", rt);
            text = UiFactory.AddText(textRt.gameObject, Style, Style.BodySize, Style.TextColor, TextAnchor.MiddleLeft);
            var textLe = textRt.gameObject.AddComponent<LayoutElement>();
            textLe.flexibleWidth = 1f;

            toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = boxImage;
            toggle.graphic = mark;
            toggle.isOn = isChecked;
            toggle.onValueChanged.AddListener(Il2.Act<bool>(v =>
            {
                try { Changed?.Invoke(v); }
                catch (Exception e) { Log.Error("CheckBox.Changed handler", e); }
            }));

            lastLabel = null;
            ApplyLabel();
            return rt.gameObject;
        }

        private void ApplyLabel()
        {
            if (text == null) return;
            string value = labelSource != null ? labelSource() : label;
            if (value == lastLabel) return;
            lastLabel = value;
            text.text = value;
        }

        protected internal override void Tick()
        {
            if (labelSource != null) ApplyLabel();
        }

        protected internal override void Restyle(Skin style)
        {
            base.Restyle(style);
            if (text != null) UiFactory.ApplyFont(text, style, style.BodySize, style.TextColor);
        }

        internal override void Teardown()
        {
            if (toggle != null) isChecked = toggle.isOn;
            toggle = null; text = null;
            base.Teardown();
        }
    }

    /// <summary>A sprite or texture. Without an explicit size it is shown at its native size.</summary>
    public class Picture : Element
    {
        private Sprite sprite;
        private Image image;

        public Picture() { }
        public Picture(Sprite sprite) { this.sprite = sprite; }
        public Picture(Texture2D texture) { Texture = texture; }

        public bool PreserveAspect { get; set; } = true;
        public Color Tint { get; set; } = Color.white;

        public Sprite Sprite
        {
            get => sprite;
            set { sprite = value; if (image != null) image.sprite = value; }
        }

        public Texture2D Texture
        {
            set
            {
                Sprite = value == null ? null
                    : Sprite.Create(value, new Rect(0, 0, value.width, value.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        /// <summary>Loads a PNG or JPG from disk. Returns null if the file is missing or unreadable.</summary>
        public static Picture FromFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return FromBytes(File.ReadAllBytes(path));
            }
            catch (Exception e)
            {
                Log.Error("Picture.FromFile(" + path + ")", e);
                return null;
            }
        }

        public static Picture FromBytes(byte[] data)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(tex, data)) return null;
            return new Picture(tex);
        }

        protected override GameObject Create(Transform parent)
        {
            var rt = UiFactory.Create("Picture", parent);
            image = UiFactory.AddImage(rt.gameObject, sprite, Tint, Image.Type.Simple, false);
            image.preserveAspect = PreserveAspect;
            if (sprite != null)
            {
                var le = rt.gameObject.AddComponent<LayoutElement>();
                if (PreferredWidth < 0) le.preferredWidth = sprite.rect.width;
                if (PreferredHeight < 0) le.preferredHeight = sprite.rect.height;
            }
            return rt.gameObject;
        }

        internal override void Teardown()
        {
            image = null;
            base.Teardown();
        }
    }
}
