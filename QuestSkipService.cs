// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections;
using System.Linq;
using Dark.BTRLightkeeperSkipper.Patches;
using EFT.Quests;
using EFT.UI;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dark.BTRLightkeeperSkipper
{
    internal static class QuestSkipService
    {
        private static DefaultUIButton _buttonTemplate;

        internal static void CacheButtonTemplate(DefaultUIButton button)
        {
            if (button == null || _buttonTemplate != null)
            {
                return;
            }

            _buttonTemplate = button;
        }

        internal static DefaultUIButton ResolveButtonTemplate(DefaultUIButton preferred, Transform searchRoot)
        {
            if (preferred != null)
            {
                CacheButtonTemplate(preferred);
                return preferred;
            }

            if (_buttonTemplate != null)
            {
                return _buttonTemplate;
            }

            if (searchRoot != null)
            {
                var fromParents = searchRoot.GetComponentsInParent<DefaultUIButton>(true)
                    .FirstOrDefault(b => b != null && b.name != Plugin.SkipButtonName && b.name != Plugin.FinishButtonName);

                if (fromParents != null)
                {
                    CacheButtonTemplate(fromParents);
                    return fromParents;
                }
            }

            var any = Object.FindObjectsOfType<DefaultUIButton>()
                .FirstOrDefault(b => b != null && b.name != Plugin.SkipButtonName && b.name != Plugin.FinishButtonName);

            if (any != null)
            {
                CacheButtonTemplate(any);
            }

            return any;
        }

        internal static DefaultUIButton CreateButton(
            DefaultUIButton template,
            Transform parent,
            string objectName,
            string label,
            float minWidth = 100f)
        {
            var button = Object.Instantiate(template, parent);
            button.gameObject.name = objectName;
            button.SetRawText(label, 22);

            var layout = button.gameObject.GetComponent<UnityEngine.UI.LayoutElement>();
            if (layout != null)
            {
                layout.minWidth = minWidth;
            }

            button.OnClick.RemoveAllListeners();
            return button;
        }

        internal static void SkipCondition(QuestController questController, Quest quest, Condition condition)
        {
            if (quest == null || condition == null || questController == null)
            {
                return;
            }

            if (quest.IsConditionDone(condition))
            {
                return;
            }

            Plugin.Logger.LogDebug($"Skipping condition {condition.id} on quest {quest.Id} to value {condition.value}");

            quest.ProgressCheckers[condition].SetCurrentValueGetter(_ => condition.value);
            SetConditionCurrentValue(questController, quest, condition);
        }

        internal static void FinishQuest(QuestController questController, Quest quest)
        {
            if (questController == null || quest == null)
            {
                return;
            }

            if (quest.QuestStatus != EQuestStatus.AvailableForFinish)
            {
                Plugin.Logger.LogWarning(
                    $"Tried to finish quest {quest.Id} but status is {quest.QuestStatus}, expected AvailableForFinish");
                return;
            }

            if (Plugin.Host == null)
            {
                Plugin.Logger.LogError("Plugin host missing; cannot finish quest on main thread.");
                return;
            }

            Plugin.Logger.LogInfo($"Finishing quest {quest.Id} ({quest.Template?.Name}) from Tasks menu");
            Plugin.Host.StartCoroutine(FinishQuestAndRefreshTasks(questController, quest));
        }

        private static IEnumerator FinishQuestAndRefreshTasks(QuestController questController, Quest quest)
        {
            var finishTask = questController.FinishQuest(quest, simulate: false);
            while (finishTask != null && !finishTask.IsCompleted)
            {
                yield return null;
            }

            if (finishTask == null)
            {
                Plugin.Logger.LogError($"FinishQuest returned null for quest {quest.Id}");
                yield break;
            }

            if (finishTask.IsFaulted)
            {
                Plugin.Logger.LogError($"FinishQuest failed for quest {quest.Id}: {finishTask.Exception?.Flatten().Message}");
                yield break;
            }

            yield return null;
            RefreshTasksPanel();
        }

        internal static void RefreshTasksPanel()
        {
            var panel = Object.FindObjectOfType<TasksPanel>();
            if (panel == null)
            {
                Plugin.Logger.LogDebug("TasksPanel not found; skipping Tasks menu refresh.");
                return;
            }

            Plugin.Logger.LogDebug("Refreshing TasksPanel after quest finish");
            panel.Show(_ => true);
            QuestObjectiveViewPatch.LastSeenObjectivesBlock = null;
        }

        private static void SetConditionCurrentValue(QuestController questController, Quest quest, Condition condition)
        {
            var conditionController = questController.ConditionsConnectorsManager;
            if (conditionController == null)
            {
                Plugin.Logger.LogError($"Failed to locate ConditionsConnectorsManager on {questController.GetType().Name}");
                return;
            }

            conditionController.SetConditionCurrentValue(
                conditionController.Profile,
                quest,
                condition,
                condition.value,
                true);
        }
    }
}
