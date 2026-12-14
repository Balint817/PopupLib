using System;
using System.Collections.Generic;
using System.Text;
using PopupLib.Interop;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.Styling
{
    /// <summary>
    /// Copies the font from one of the game's own message boxes, and with the SampleGameSkin preference also
    /// its colours, sizes and sprites. It looks things up by
    /// component type and by size, never by object name, so a reshuffled prefab is more likely to degrade
    /// to the built-in skin than to break. The full copy is a heuristic: use the DumpSkin preference to see what it picked.
    /// </summary>
    internal static class SkinSampler
    {
        public static Skin Sample()
        {
            var skin = Skin.CreateFallback();

            try { SampleCanvas(skin); }
            catch (Exception e) { Log.Debug("Canvas sampling failed: " + e.Message); }

            try
            {
                var box = FindBox();
                if (box != null) SampleBox(box, skin);
                else Log.Debug("No native message box found, using the fallback skin.");
            }
            catch (Exception e)
            {
                Log.Warn("Skin sampling failed, using fallback values where needed: " + e.Message);
            }
            return skin;
        }

        private static void SampleCanvas(Skin skin)
        {
            var handle = GameCanvasScaler.Instance;
            if (handle == null) return;
            var scaler = handle.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            if (scaler.referenceResolution.x > 1f && scaler.referenceResolution.y > 1f)
                skin.ReferenceResolution = scaler.referenceResolution;
            skin.MatchWidthOrHeight = scaler.matchWidthOrHeight;
        }

        private static GameMessageBox FindBox()
        {
            GameMessageBox best = null;
            int bestScore = -1;
            foreach (var box in Resources.FindObjectsOfTypeAll<GameMessageBox>())
            {
                if (box == null) continue;
                int score = 0;
                if (box.gameObject.scene.IsValid()) score += 2;
                if (box.GetMsgBoxButton(GameButtonType.Yes) != null) score += 2;
                if (box.GetMsgBoxButton(GameButtonType.No) != null) score += 1;
                if (score > bestScore) { best = box; bestScore = score; }
            }
            return best;
        }

        private static float Area(RectTransform rt)
        {
            if (rt == null) return 0f;
            var r = rt.rect;
            return Mathf.Abs(r.width * r.height);
        }

        private static void SampleBox(GameMessageBox box, Skin skin)
        {
            float screenArea = skin.ReferenceResolution.x * skin.ReferenceResolution.y;

            var buttons = new List<Button>();
            foreach (var type in new[] { GameButtonType.Yes, GameButtonType.No, GameButtonType.Cancel })
            {
                var b = box.GetMsgBoxButton(type);
                if (b != null && !buttons.Contains(b)) buttons.Add(b);
            }

            // Texts that belong to buttons are sampled separately from title and message.
            var buttonTexts = new HashSet<Text>();
            foreach (var b in buttons)
                foreach (var t in b.GetComponentsInChildren<Text>(true)) buttonTexts.Add(t);

            Text msg = null, title = null;
            float msgArea = -1;
            var bodyTexts = new List<Text>();
            foreach (var t in box.GetComponentsInChildren<Text>(true))
            {
                if (t == null || buttonTexts.Contains(t)) continue;
                bodyTexts.Add(t);
                float a = Area(t.rectTransform);
                if (a > msgArea) { msg = t; msgArea = a; }
            }
            foreach (var t in bodyTexts)
            {
                if (t == msg) continue;
                if (title == null || t.fontSize > title.fontSize) title = t;
            }

            if (!Log.SampleColorsEnabled)
            {
                var label = buttons.Count > 0 ? buttons[0].GetComponentInChildren<Text>(true) : null;
                var source = msg != null && msg.font != null ? msg : label;
                if (source != null && source.font != null)
                {
                    skin.Font = source.font;
                    skin.SampledFromGame = true;
                }
                if (Log.DumpSkinEntry != null && Log.DumpSkinEntry.Value)
                    Dump(box, skin, msg, title, null, null);
                return;
            }

            if (msg != null)
            {
                if (msg.font != null) skin.Font = msg.font;
                if (msg.fontSize >= 10) skin.BodySize = msg.fontSize;
                skin.TextColor = Opaque(msg.color);
                skin.MutedColor = new Color(skin.TextColor.r, skin.TextColor.g, skin.TextColor.b, 0.6f);
                skin.SmallSize = Mathf.Max(12, Mathf.RoundToInt(skin.BodySize * 0.8f));
            }
            if (title != null)
            {
                if (title.font != null && msg == null) skin.Font = title.font;
                if (title.fontSize >= 10) skin.TitleSize = title.fontSize;
                skin.TitleColor = Opaque(title.color);
            }
            else if (msg != null)
            {
                skin.TitleSize = Mathf.RoundToInt(skin.BodySize * 1.4f);
                skin.TitleColor = skin.TextColor;
            }

            // Buttons
            if (buttons.Count > 0)
            {
                var btn = buttons[0];
                var img = btn.targetGraphic as Image;
                if (img != null)
                {
                    if (img.sprite != null)
                    {
                        skin.ButtonSprite = img.sprite;
                        skin.ButtonImageType = img.type == Image.Type.Simple ? Image.Type.Simple : img.type;
                    }
                    skin.ButtonColor = img.color;
                }
                skin.ButtonTransition = btn.transition;
                skin.ButtonColors = btn.colors;
                skin.ButtonSpriteState = btn.spriteState;

                var label = btn.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    if (label.fontSize >= 10) skin.ButtonSize = label.fontSize;
                    skin.ButtonTextColor = Opaque(label.color);
                    if (skin.Font == null && label.font != null) skin.Font = label.font;
                }
                var rt = btn.GetComponent<RectTransform>();
                if (rt != null)
                {
                    if (rt.rect.height > 20f) skin.ButtonHeight = rt.rect.height;
                    if (rt.rect.width > 60f) skin.ButtonMinWidth = rt.rect.width;
                }
            }

            // Panel and backdrop: look at every Image outside the buttons.
            var buttonImages = new HashSet<Image>();
            foreach (var b in buttons)
                foreach (var i in b.GetComponentsInChildren<Image>(true)) buttonImages.Add(i);

            Image panel = null, backdrop = null;
            float panelArea = -1, backdropArea = -1;
            foreach (var img in box.GetComponentsInChildren<Image>(true))
            {
                if (img == null || buttonImages.Contains(img)) continue;
                float a = Area(img.rectTransform);
                if (a <= 1f) continue;
                if (a >= screenArea * 0.85f)
                {
                    if (a > backdropArea) { backdrop = img; backdropArea = a; }
                }
                else if (img.sprite != null && a > panelArea)
                {
                    panel = img; panelArea = a;
                }
            }
            if (panel != null)
            {
                skin.PanelSprite = panel.sprite;
                skin.PanelImageType = panel.type;
                skin.PanelColor = panel.color;
                float w = panel.rectTransform.rect.width;
                if (w >= 500f && w <= 1600f) skin.PanelWidth = w;
            }
            if (backdrop != null && backdrop.color.a > 0.01f)
                skin.BackdropColor = backdrop.color;

            skin.SampledFromGame = msg != null || panel != null || buttons.Count > 0;

            if (Log.DumpSkinEntry != null && Log.DumpSkinEntry.Value)
                Dump(box, skin, msg, title, panel, backdrop);
        }

        private static Color Opaque(Color c) => c.a < 0.05f ? new Color(c.r, c.g, c.b, 1f) : c;

        private static void Dump(GameMessageBox box, Skin skin, Text msg, Text title, Image panel, Image backdrop)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Skin sampled from '" + box.name + "' (" + box.GetType().Name + ")");
            sb.AppendLine("  font=" + (skin.Font != null ? skin.Font.name : "null")
                + " body=" + skin.BodySize + " title=" + skin.TitleSize + " button=" + skin.ButtonSize);
            sb.AppendLine("  message text: " + (msg != null ? msg.name : "none") + ", title text: " + (title != null ? title.name : "none"));
            sb.AppendLine("  panel image: " + (panel != null ? panel.name : "none") + ", backdrop image: " + (backdrop != null ? backdrop.name : "none"));
            sb.AppendLine("  panelWidth=" + skin.PanelWidth + " buttonSize=" + skin.ButtonMinWidth + "x" + skin.ButtonHeight);
            sb.AppendLine("Hierarchy:");
            DumpTree(box.transform, 1, sb);
            Log.Info(sb.ToString());
        }

        private static void DumpTree(Transform t, int depth, StringBuilder sb)
        {
            if (depth > 7) return;
            var rt = t as RectTransform;
            sb.Append(' ', depth * 2).Append(t.name);
            if (rt != null) sb.Append("  [").Append(Mathf.RoundToInt(rt.rect.width)).Append('x').Append(Mathf.RoundToInt(rt.rect.height)).Append(']');
            if (t.GetComponent<Image>() != null) sb.Append(" Image");
            if (t.GetComponent<Text>() != null) sb.Append(" Text");
            if (t.GetComponent<Button>() != null) sb.Append(" Button");
            sb.AppendLine();
            for (int i = 0; i < t.childCount; i++) DumpTree(t.GetChild(i), depth + 1, sb);
        }
    }
}
