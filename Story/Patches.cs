// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Reflection;
using EFT.Quests;
using EFT.UI.Quests;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace Dark.BTRLightkeeperSkipper
{
    internal static class StoryRows
    {
        internal static void Attach(MainQuestTaskView row)
        {
            if (!Plugin.ModEnabled.Value || row == null)
            {
                return;
            }

            try
            {
                MainQuest quest = row._quest;
                Condition condition = row._condition;
                if (quest == null || condition == null)
                {
                    return;
                }

                IChaptersViewController viewController = row._viewController;
                QuestController controller = ControllerFor(row, viewController);
                Quest owner = SkipCore.OwnerQuest(quest, condition, controller) ?? quest;
                Condition owned = SkipCore.MatchCondition(owner, condition) ?? condition;
                SkipButton button = SkipButton.Ensure(row);
                button?.Bind(owner, owned, controller, ChapterOver(quest, viewController), viewController);
            }
            catch (Exception e)
            {
                SkipButton.WarnOnce("spawn", "Could not add a Skip button to a STORY tab row: " + e);
            }
        }

        internal static void AttachTree(UnityEngine.Component root)
        {
            if (root == null)
            {
                return;
            }

            foreach (MainQuestTaskView row in root.GetComponentsInChildren<MainQuestTaskView>(true))
            {
                if (row != null && row.isActiveAndEnabled)
                {
                    Attach(row);
                }
            }
        }

        internal static QuestController ControllerFor(MainQuestTaskView view, IChaptersViewController viewController)
        {
            if (viewController?.QuestController != null)
            {
                return viewController.QuestController;
            }

            return view != null ? view._questController : null;
        }

        internal static bool ChapterOver(MainQuest quest, IChaptersViewController viewController)
        {
            QuestChapter chapter = quest?.Chapter ?? viewController?.SelectedChapter;
            return chapter != null && (chapter.IsComplete || chapter.IsFailed);
        }
    }

    internal class MainQuestTaskViewShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestTaskView), nameof(MainQuestTaskView.Show));
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestTaskView __instance)
        {
            StoryRows.Attach(__instance);
        }
    }

    internal class MainQuestTaskViewUpdateVisibilityPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestTaskView), "UpdateVisibility");
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestTaskView __instance)
        {
            StoryRows.Attach(__instance);
        }
    }

    internal class MainQuestTaskListViewShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestTaskListView), nameof(MainQuestTaskListView.Show));
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestTaskListView __instance)
        {
            StoryRows.AttachTree(__instance);
        }
    }

    internal class MainQuestChapterTasksViewUpdatePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestChapterTasksView), "UpdateConditions");
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestChapterTasksView __instance)
        {
            StoryRows.AttachTree(__instance);
        }
    }

    internal class MainQuestChapterTasksViewShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestChapterTasksView), nameof(MainQuestChapterTasksView.Show));
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestChapterTasksView __instance)
        {
            StoryRows.AttachTree(__instance);
        }
    }

    internal class MainQuestChapterTasksViewShowConditionsPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestChapterTasksView), "ShowConditions");
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestChapterTasksView __instance)
        {
            StoryRows.AttachTree(__instance);
        }
    }

    internal class MainQuestTaskViewUpdateStatusPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestTaskView), "UpdateConditionStatus");
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestTaskView __instance)
        {
            StoryRows.Attach(__instance);
        }
    }

    internal class MainQuestTabViewDialogStartPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestTabView), nameof(MainQuestTabView.DialogStartHandler));
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestTabView __instance)
        {
            StoryRows.AttachTree(__instance);
        }
    }

    internal class MainQuestTabViewSelectChapterPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MainQuestTabView), nameof(MainQuestTabView.SelectChapter));
        }

        [PatchPostfix]
        private static void PatchPostfix(MainQuestTabView __instance)
        {
            StoryRows.AttachTree(__instance);
        }
    }

    internal class NarrateGameHidePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EFT.NarrateGame), nameof(EFT.NarrateGame.Hide));
        }

        [PatchPostfix]
        private static void PatchPostfix()
        {
            Raid.NoteVisitEnded();
        }
    }

    internal class NarrateGameStopPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EFT.NarrateGame), nameof(EFT.NarrateGame.Stop));
        }

        [PatchPostfix]
        private static void PatchPostfix()
        {
            Raid.NoteVisitEnded();
        }
    }

    internal class NarrateControllerHidePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EFT.TarkovApplication.NarrateController), "Hide");
        }

        [PatchPostfix]
        private static void PatchPostfix()
        {
            Raid.NoteVisitEnded();
        }
    }
}
