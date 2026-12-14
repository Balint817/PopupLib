using System;
using System.Collections.Generic;
using System.Linq;
using LocalizeLib;
using PopupLib.UI.Components;
using PopupLib.UI.Elements;
using PopupLib.UI.Windows.Abstract;
using PopupLib.UI.Windows.Interfaces;
using UnityEngine;

namespace PopupLib.UI.Windows
{
    /// <summary>
    /// A list of titles on the left and the selected entry on the right. Entries can contain links
    /// (<c>&lt;link=id&gt;text&lt;/link&gt;</c>); see <see cref="OnLinkClicked"/>.
    /// </summary>
    public class ForumWindow : BaseTitleWindow, IListWindow
    {
        private Scroller detail;
        private readonly List<ActionButton> listButtons = new List<ActionButton>();
        private Texture2D shownTexture;
        private int seenLanguageVersion;

        public ForumWindow(params ForumObject[] forumObjects) : this((IEnumerable<ForumObject>)forumObjects) { }

        public ForumWindow(IEnumerable<ForumObject> forumObjects)
        {
            ForumObjects = forumObjects == null ? new List<ForumObject>() : forumObjects.ToList();
            Width = 1500f;
            ScrollBody = false;
        }

        public List<ForumObject> ForumObjects { get; set; }

        public int Count => ForumObjects.Count;
        public int SelectedIndex { get; private set; } = -1;

        public float ListWidth { get; set; } = 400f;
        public float ViewHeight { get; set; } = 640f;

        /// <summary>Open http and https links in the browser. Off by default here, so a handler can decide.</summary>
        public bool OpenUrls { get; set; }

        public LocalString CloseText { get; set; } = CommonStrings.Close;

        /// <summary>Raised after another entry was selected, with the window and the new index.</summary>
        public event Action<IListWindow, int> OnSelectionChanged;

        /// <summary>Raised when a link in the content was clicked, with the id from the link tag.</summary>
        public event Action<ForumWindow, string> OnLinkClicked;

        protected override void ComposeBody(Column body)
        {
            listButtons.Clear();
            SelectedIndex = -1;
            var row = body.Add(new Row { StretchChildren = true, ChildAlignment = TextAnchor.UpperLeft, Spacing = 24f });

            var list = row.Add(new Scroller
            {
                PreferredWidth = ListWidth,
                MinWidth = ListWidth,
                PreferredHeight = ViewHeight,
                FlexibleWidth = 0,
                Background = ScrollerBackground.Side,
            });
            list.Content.Spacing = 14f;
            for (int i = 0; i < ForumObjects.Count; i++)
            {
                int index = i;
                var button = new ActionButton(TitleFor(ForumObjects[i]), () => Select(index), ButtonEmphasis.Secondary);
                listButtons.Add(button);
                list.Content.Add(button);
            }

            detail = row.Add(new Scroller { PreferredHeight = ViewHeight, FlexibleWidth = 1f, Background = ScrollerBackground.Content });
            detail.Content.Spacing = 18f;
        }

        protected override void ComposeFooter(Row footer)
        {
            footer.Add(new ActionButton(CloseText ?? CommonStrings.Close, () => Close(CloseReason.Button)) { PreferredWidth = 360f, FlexibleWidth = 0f });
        }

        protected override void OnShown()
        {
            if (ForumObjects.Count > 0) Select(0);
        }

        protected override void OnTick(float deltaTime)
        {
            // A picture that was still downloading when the entry was selected.
            if (SelectedIndex < 0 || SelectedIndex >= ForumObjects.Count) return;
            var texture = ForumObjects[SelectedIndex].Texture;
            if (texture != shownTexture || seenLanguageVersion != LocalizeLib.Utils.LanguageVersion)
                ShowEntry(SelectedIndex, false);
        }

        private static string TitleFor(ForumObject entry)
        {
            string title = entry.Titles != null ? entry.Titles.Current() : string.Empty;
            return entry.IsNew ? title + "  *" : title;
        }

        public void Select(int index)
        {
            if (!IsOpen || index < 0 || index >= ForumObjects.Count) return;
            ShowEntry(index, true);

            try { OnSelectionChanged?.Invoke(this, index); }
            catch (Exception e) { Fail("OnSelectionChanged handler", e); }
        }

        private void ShowEntry(int index, bool resetScroll)
        {
            SelectedIndex = index;
            seenLanguageVersion = LocalizeLib.Utils.LanguageVersion;
            var entry = ForumObjects[index];
            entry.IsNew = false;

            for (int i = 0; i < listButtons.Count && i < ForumObjects.Count; i++)
            {
                listButtons[i].Label = TitleFor(ForumObjects[i]);
                listButtons[i].Emphasis = i == index ? ButtonEmphasis.Primary : ButtonEmphasis.Secondary;
            }

            float scroll = detail.ScrollPosition;
            detail.Content.Clear();
            if (entry.Titles != null)
                detail.Content.Add(new Label(entry.Titles, LabelStyle.Title));

            shownTexture = entry.Texture;
            if (shownTexture != null) detail.Content.Add(new Picture(shownTexture));

            if (entry.Contents != null)
            {
                var content = detail.Content.Add(new Label(entry.Contents) { OpenUrls = OpenUrls });
                content.LinkClicked += id =>
                {
                    try { OnLinkClicked?.Invoke(this, id); }
                    catch (Exception e) { Fail("OnLinkClicked handler", e); }
                };
            }
            detail.ScrollPosition = resetScroll ? 1f : scroll;
        }
    }
}
