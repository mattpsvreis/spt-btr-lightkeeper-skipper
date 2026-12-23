// SPDX-License-Identifier: GPL-3.0-or-later
using System.Linq;
using System.Reflection;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dark.BTRLightkeeperSkipper.Patches
{
    /// <summary>
    /// Adds Skip buttons to BTR Driver / Lightkeeper objectives in the Tasks menu,
    /// where Skipper intentionally does nothing because there is no handover button.
    /// </summary>
    public class QuestObjectiveViewPatch : ModulePatch
    {
        internal static GameObject LastSeenObjectivesBlock;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(QuestObjectiveView), nameof(QuestObjectiveView.Show));
        }

        [PatchPostfix]
        private static void PatchPostfix(
            QuestObjectiveView __instance,
            Quest quest,
            Condition condition,
            QuestController questController)
        {
            if (!Plugin.ModEnabled.Value || quest?.Template == null)
            {
                return;
            }

            var handoverButton = __instance._handoverButton;

            // Always remember trader-screen handover buttons so Tasks-menu rows can clone them.
            QuestSkipService.CacheButtonTemplate(handoverButton);

            if (!TraderIds.IsSupported(quest.Template.TraderId))
            {
                return;
            }

            // Skipper already handles trader screens that expose a handover button.
            if (handoverButton != null)
            {
                return;
            }

            var alreadyHasSkip = false;
            for (var i = 0; i < __instance.transform.childCount; i++)
            {
                if (__instance.transform.GetChild(i).name == Plugin.SkipButtonName)
                {
                    alreadyHasSkip = true;
                    break;
                }
            }

            if (alreadyHasSkip)
            {
                return;
            }

            var template = QuestSkipService.ResolveButtonTemplate(null, __instance.transform);
            if (template == null)
            {
                Plugin.Logger.LogWarning(
                    "Could not find a DefaultUIButton template to clone for Tasks-menu Skip button.");
                return;
            }

            LastSeenObjectivesBlock = __instance.transform.parent != null
                ? __instance.transform.parent.gameObject
                : __instance.gameObject;

            var skipButton = QuestSkipService.CreateButton(
                template,
                __instance.transform,
                Plugin.SkipButtonName,
                "SKIP");

            var alreadyDone = quest.IsConditionDone(condition);
            skipButton.gameObject.SetActive(Plugin.AlwaysDisplay.Value && !alreadyDone);

            skipButton.OnClick.AddListener(() => ItemUiContext.Instance.ShowMessageWindow(
                description: "Are you sure you want to autocomplete this quest objective?",
                acceptAction: () =>
                {
                    if (quest.IsConditionDone(condition))
                    {
                        skipButton.gameObject.SetActive(false);
                        return;
                    }

                    QuestSkipService.SkipCondition(questController, quest, condition);
                    skipButton.gameObject.SetActive(false);
                    NotesTaskDescriptionPatch.TryInjectFinishButton(__instance, quest, questController);
                },
                cancelAction: () => { },
                caption: "Confirmation"));
        }
    }
}
