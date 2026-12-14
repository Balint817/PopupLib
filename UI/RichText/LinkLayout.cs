using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PopupLib.UI.RichText
{
    internal struct LinkRect
    {
        public int LinkIndex;
        /// <summary>Position of the top-left corner relative to the text's pivot, in canvas units.</summary>
        public Vector2 TopLeft;
        public Vector2 Size;
    }

    /// <summary>
    /// Works out where each link ended up on screen by asking a TextGenerator to lay the same string out
    /// with the same settings the Text component uses. Nothing here depends on the Text being rendered yet.
    /// </summary>
    internal sealed class LinkLayout
    {
        private readonly TextGenerator generator = new();

        public List<LinkRect> Compute(Text text, ParsedText parsed)
        {
            var rects = new List<LinkRect>();
            if (parsed.Links.Count == 0) return rects;

            Vector2 size = text.rectTransform.rect.size;
            if (size.x < 1f) return rects;

            var settings = text.GetGenerationSettings(size);
            generator.Populate(parsed.UnityText, settings);

            Interop.Il2.ReadLayout(generator, out UICharInfo[] chars, out UILineInfo[] lines);
            int n = chars.Length;
            if (n == 0 || lines.Length == 0) return rects;

            int rawLen = parsed.UnityText.Length;
            int visLen = parsed.VisibleLength;
            // Whether the generator counts tag characters is not documented, so decide from the actual length.
            bool useRaw = rawLen != visLen && Math.Abs(n - (rawLen + 1)) < Math.Abs(n - (visLen + 1));

            float unit = 1f / Mathf.Max(0.01f, text.pixelsPerUnit);

            for (int li = 0; li < parsed.Links.Count; li++)
            {
                var link = parsed.Links[li];
                int from = Math.Max(0, useRaw ? link.RawStart : link.VisibleStart);
                int to = Math.Min(n, useRaw ? link.RawEnd : link.VisibleEnd);
                if (to <= from) continue;

                int currentLine = -1;
                float minX = 0, maxX = 0;
                for (int ci = from; ci < to; ci++)
                {
                    int line = LineOf(lines, ci);
                    float x = chars[ci].cursorPos.x;
                    float w = chars[ci].charWidth;
                    if (line != currentLine)
                    {
                        if (currentLine >= 0) Emit(rects, li, lines[currentLine], minX, maxX, unit);
                        currentLine = line;
                        minX = x;
                        maxX = x + w;
                    }
                    else
                    {
                        if (x < minX) minX = x;
                        if (x + w > maxX) maxX = x + w;
                    }
                }
                if (currentLine >= 0) Emit(rects, li, lines[currentLine], minX, maxX, unit);
            }
            return rects;
        }

        private static void Emit(List<LinkRect> list, int linkIndex, UILineInfo line, float minX, float maxX, float unit)
        {
            if (maxX - minX < 0.5f) return;
            list.Add(new LinkRect
            {
                LinkIndex = linkIndex,
                TopLeft = new Vector2(minX * unit, line.topY * unit),
                Size = new Vector2((maxX - minX) * unit, line.height * unit),
            });
        }

        private static int LineOf(UILineInfo[] lines, int charIndex)
        {
            int result = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].startCharIdx <= charIndex) result = i;
                else break;
            }
            return result;
        }
    }
}
