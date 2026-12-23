// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using EFT.Dialogs;
using EFT.Quests;
using EFT.UI;
using EFT.UI.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dark.BTRLightkeeperSkipper
{
    /// <summary>
    /// Story Skipper SKIP button, originally written by Kaz, for one native STORY tab row.
    /// The game reuses rows from a pool, so the button is
    /// made once per row and re-bound to whatever objective the row shows next.
    /// </summary>
    public class SkipButton : MonoBehaviour
    {
        public SkipButton(IntPtr pointer) : base(pointer)
        {
        }

        internal const string ObjectName = "StorySkipper_SkipButton";
        private const float Gap = 9f;
        private const int SidePadding = 12;

        private static readonly List<SkipButton> Live = new List<SkipButton>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        internal static int Count => Live.Count;

        internal DefaultUIButton Button;
        internal Transform DialogButtons;
        internal Quest Quest;
        internal Condition Cond;
        internal QuestController Controller;
        internal IChaptersViewController ViewController;
        internal bool ChapterOver;

        internal void Bind(Quest quest, Condition cond, QuestController controller, bool chapterOver, IChaptersViewController viewController)
        {
            Quest = quest;
            Cond = cond;
            Controller = controller;
            ChapterOver = chapterOver;
            ViewController = viewController;
            Refresh();
        }

        internal void Refresh()
        {
            bool want = Plugin.ModEnabled.Value
                && (Plugin.AlwaysDisplay.Value || Plugin.Held)
                && SkipCore.CanSkip(Quest, Cond, Controller, ChapterOver, Raid.Now);
            if (want)
            {
                Place();
            }
            if (gameObject.activeSelf != want)
            {
                gameObject.SetActive(want);
            }
        }

        private void Place()
        {
            var rt = transform as RectTransform;
            if (rt == null)
            {
                return;
            }
            float x = Gap;
            if (DialogButtons != null && DialogButtons.gameObject.activeSelf && !AnyActiveChild(DialogButtons))
            {
                x = 0f;
            }
            rt.anchoredPosition = new Vector2(x, 0f);
        }

        private static bool AnyActiveChild(Transform t)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                if (t.GetChild(i).gameObject.activeSelf)
                {
                    return true;
                }
            }
            return false;
        }

        internal static void RefreshAll()
        {
            Live.RemoveAll(b => b == null);
            foreach (SkipButton b in Live.ToArray())
            {
                try
                {
                    b.Refresh();
                }
                catch (Exception e)
                {
                    WarnOnce("refresh", "Could not update a Skip button: " + e.Message);
                }
            }
        }

        internal static bool StoryTabVisible()
        {
            foreach (MainQuestTabView tab in Object.FindObjectsOfType<MainQuestTabView>())
            {
                if (tab != null && tab.isActiveAndEnabled)
                {
                    return true;
                }
            }

            foreach (MainQuestTaskView row in Object.FindObjectsOfType<MainQuestTaskView>())
            {
                if (row != null && row.isActiveAndEnabled)
                {
                    return true;
                }
            }

            return false;
        }

        internal static void AttachVisible()
        {
            foreach (MainQuestTabView tab in Object.FindObjectsOfType<MainQuestTabView>())
            {
                if (tab != null && tab.isActiveAndEnabled)
                {
                    StoryRows.AttachTree(tab);
                }
            }

            foreach (MainQuestTaskView row in Object.FindObjectsOfType<MainQuestTaskView>())
            {
                if (row != null && row.isActiveAndEnabled)
                {
                    StoryRows.Attach(row);
                }
            }
        }

        private void OnClick()
        {
            Quest quest = SkipCore.OwnerQuest(Quest, Cond, Controller) ?? Quest;
            Condition cond = Cond;
            QuestController controller = Controller;
            IChaptersViewController viewController = ViewController;
            bool chapterOver = ChapterOver;
            if (!SkipCore.CanSkip(quest, cond, controller, chapterOver, Raid.Now))
            {
                gameObject.SetActive(false);
                return;
            }
            ItemUiContext.Instance.ShowMessageWindow(
                description: "Are you sure you want to autocomplete this quest objective?",
                acceptAction: () =>
                {
                    try
                    {
                        Action<string> warn = msg => Plugin.Logger.LogWarning("[skip] " + msg);
                        int n = SkipCore.Skip(quest, cond, SkipCore.CounterSetterFor(controller, warn), warn);
                        Plugin.Logger.LogInfo("Skipped " + n + " objective(s) of story quest " + quest.Id + " (" + quest.Name + "), now " + quest.QuestStatus);
                    }
                    catch (Exception e)
                    {
                        Plugin.Logger.LogError("Skipping an objective of story quest " + quest?.Id + " failed: " + e);
                    }
                    if (this != null)
                    {
                        gameObject.SetActive(false);
                    }
                    try
                    {
                        if (viewController?.SelectedChapter != null)
                        {
                            viewController.SelectChapter(viewController.SelectedChapter);
                        }
                    }
                    catch (Exception e)
                    {
                        WarnOnce("redraw", "Could not redraw the STORY tab after a skip: " + e.Message);
                    }
                    AttachVisible();
                    RefreshAll();
                },
                cancelAction: () => { },
                caption: "Confirmation");
        }

        internal static SkipButton Ensure(MainQuestTaskView row)
        {
            Transform host = HostFor(row);
            if (host == null)
            {
                WarnOnce("host", "A STORY tab row has no place for the Skip button.");
                return null;
            }
            Transform existing = host.Find(ObjectName);
            if (existing != null)
            {
                SkipButton found = existing.GetComponent<SkipButton>();
                if (found != null)
                {
                    return found;
                }
            }
            DefaultUIButton template = Template(row);
            if (template == null)
            {
                WarnOnce("template", "Found no button on a STORY tab row to copy for the Skip button.");
                return null;
            }
            DefaultUIButton button = UnityEngine.Object.Instantiate(template, host, false);
            button.gameObject.SetActive(false);
            button.gameObject.name = ObjectName;
            button.transform.SetAsLastSibling();
            button.SetRawText("SKIP", 14);
            button.SetIcon(null, null);
            HideIcon(button);
            button.SetTooltips(null, null);
            Hide(button.transform, "Tooltip");
            Float(button);
            WireHover(button);
            button.OnClick.RemoveAllListeners();
            SkipButton skip = button.gameObject.AddComponent<SkipButton>();
            skip.Button = button;
            skip.DialogButtons = row._dialogButtonsContainer != null ? row._dialogButtonsContainer.transform : null;
            button.OnClick.AddListener(skip.OnClick);
            Live.Add(skip);
            return skip;
        }

        private static Transform HostFor(MainQuestTaskView row)
        {
            if (row._descriptionField != null && row._descriptionField.transform.parent != null)
            {
                return row._descriptionField.transform.parent;
            }
            if (row._dialogButtonsContainer != null)
            {
                return row._dialogButtonsContainer.transform.parent ?? row._dialogButtonsContainer.transform;
            }
            return row.transform;
        }

        private static DefaultUIButton Template(MainQuestTaskView row)
        {
            DialogButtonsContainer box = row._dialogButtonsContainer;
            if (box != null)
            {
                if (box._visitTraderButton != null) return box._visitTraderButton;
                if (box._visitOnLocationButton != null) return box._visitOnLocationButton;
                if (box._radioButton != null) return box._radioButton;
            }
            if (row._conditionView != null && row._conditionView._handoverButton != null)
            {
                return row._conditionView._handoverButton;
            }
            foreach (DefaultUIButton b in row.GetComponentsInChildren<DefaultUIButton>(true))
            {
                if (b != null && b.gameObject.name != ObjectName)
                {
                    return b;
                }
            }
            return null;
        }

        private static void Float(DefaultUIButton button)
        {
            LayoutElement element = button.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = button.gameObject.AddComponent<LayoutElement>();
            }
            element.ignoreLayout = true;
            ContentSizeFitter fitter = button.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = button.gameObject.AddComponent<ContentSizeFitter>();
            }
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (button._headerLabel != null && button._headerLabel.rectTransform != null)
            {
                RectTransform label = button._headerLabel.rectTransform;
                label.anchoredPosition = new Vector2(0f, label.anchoredPosition.y);
            }
            HorizontalLayoutGroup group = button.GetComponent<HorizontalLayoutGroup>();
            if (group != null)
            {
                group.padding = new RectOffset(SidePadding, SidePadding, group.padding.top, group.padding.bottom);
            }
            var rt = (RectTransform)button.transform;
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(Gap, 0f);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        private static void WireHover(DefaultUIButton button)
        {
            try
            {
                DefaultUIButtonAnimation anim = button.GetComponent<DefaultUIButtonAnimation>();
                TweenAnimatedButton tween = button.GetComponent<TweenAnimatedButton>();
                Transform bg = button.transform.Find("Background");
                Image image = bg != null ? bg.GetComponent<Image>() : null;
                TMP_Text label = button._headerLabel;
                if (anim == null || tween == null || bg == null || image == null || label == null)
                {
                    return;
                }
                if (anim.Background == null) anim.Background = (RectTransform)bg;
                if (anim.Image == null) anim.Image = image;
                if (anim.Label == null) anim.Label = label;
                if (tween._animation == null) tween._animation = anim;
                anim.SetState(EButtonAnimationState.Normal);
            }
            catch (Exception e)
            {
                WarnOnce("hover", "Could not wire the Skip button hover look: " + e.Message);
            }
        }

        private static void HideIcon(DefaultUIButton button)
        {
            if (button._iconContainer != null)
            {
                button._iconContainer.SetActive(false);
            }
            foreach (Image image in new[] { button._iconImage, button._iconIdleImage })
            {
                if (image != null)
                {
                    image.sprite = null;
                    image.enabled = false;
                    image.gameObject.SetActive(false);
                }
            }
            Hide(button.transform, "SizeLabel/IconContainer");
        }

        private static void Hide(Transform root, string path)
        {
            Transform t = root.Find(path);
            if (t != null)
            {
                t.gameObject.SetActive(false);
            }
        }

        internal static void WarnOnce(string key, string message)
        {
            if (Warned.Add(key))
            {
                Plugin.Logger.LogWarning(message);
            }
        }
    }
}
