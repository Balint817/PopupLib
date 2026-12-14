using UnityEngine;
using UnityEngine.UI;
using PopupLib.UI.Styling;

namespace PopupLib.UI.Elements
{
    /// <summary>Plain uGUI construction helpers. Everything is built from stock components only.</summary>
    internal static class UiFactory
    {
        public static RectTransform Create(string name, Transform parent)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            if (parent != null)
            {
                rt.SetParent(parent, false);
                go.layer = parent.gameObject.layer;
            }
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static Image AddImage(GameObject go, Sprite sprite, Color color, Image.Type type, bool raycast)
        {
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sprite != null) img.type = type;
            img.raycastTarget = raycast;
            // A fully transparent graphic would otherwise be culled and stop receiving clicks.
            img.canvasRenderer.cullTransparentMesh = false;
            return img;
        }

        /// <summary>An invisible graphic that still receives pointer events.</summary>
        public static Image AddHitArea(GameObject go)
        {
            return AddImage(go, null, new Color(0f, 0f, 0f, 0f), Image.Type.Simple, true);
        }

        public static Text AddText(GameObject go, Skin skin, int size, Color color, TextAnchor anchor)
        {
            var t = go.AddComponent<Text>();
            ApplyFont(t, skin, size, color);
            t.alignment = anchor;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.resizeTextForBestFit = false;
            return t;
        }

        public static void ApplyFont(Text t, Skin skin, int size, Color color)
        {
            if (skin.Font != null) t.font = skin.Font;
            t.fontSize = size;
            t.color = color;
        }

        public static void ApplyButtonLook(UnityEngine.UI.Button button, Image image, Skin skin)
        {
            image.sprite = skin.ButtonSprite;
            if (skin.ButtonSprite != null) image.type = skin.ButtonImageType;
            image.color = skin.ButtonColor;
            button.targetGraphic = image;
            button.transition = skin.ButtonTransition;
            button.colors = skin.ButtonColors;
            if (skin.ButtonTransition == Selectable.Transition.SpriteSwap)
                button.spriteState = skin.ButtonSpriteState;
        }
    }
}
