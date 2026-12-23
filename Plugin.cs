// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using Dark.BTRLightkeeperSkipper.Patches;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using EFT.UI;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace Dark.BTRLightkeeperSkipper
{
    /// <summary>
    /// Skipper - Extended: Skipper-style SKIP buttons for BTR Driver and Lightkeeper quests in the
    /// Tasks menu, plus Story Skipper SKIP buttons on the native STORY tab. Story Skipper was
    /// originally created by Kaz.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("com.terkoiz.skipper", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("com.sptushonka.core")]
    [BepInProcess("EscapeFromTarkov.exe")]
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "com.dark.btrlightkeeperskipper";
        public const string PluginName = "Skipper - Extended";
        public const string PluginVersion = "3.0.0";

        internal const string SkipButtonName = "BTRLightkeeperSkipper_SkipButton";
        internal const string FinishButtonName = "BTRLightkeeperSkipper_FinishButton";

        internal static Plugin Instance { get; private set; }
        internal static ManualLogSource Logger { get; private set; }
        internal static SkipperExtendedComponent Host { get; private set; }

        private const string MainSectionName = "Main";
        internal static ConfigEntry<bool> ModEnabled;
        internal static ConfigEntry<bool> AlwaysDisplay;
        internal static ConfigEntry<bool> ShowFinishButton;
        internal static ConfigEntry<KeyboardShortcut> DisplayHotkey;

        /// <summary>True while the display hotkey is held.</summary>
        internal static bool Held;

        public override void Load()
        {
            Instance = this;
            Logger = Log;
            InitConfiguration();

            ClassInjector.RegisterTypeInIl2Cpp<SkipButton>();
            ClassInjector.RegisterTypeInIl2Cpp<SkipperExtendedComponent>();

            new QuestObjectiveViewPatch().Enable();
            new NotesTaskDescriptionPatch().Enable();

            new MainQuestTaskViewShowPatch().Enable();
            new MainQuestTaskViewUpdateVisibilityPatch().Enable();
            new MainQuestTaskListViewShowPatch().Enable();
            new MainQuestChapterTasksViewUpdatePatch().Enable();
            new MainQuestChapterTasksViewShowPatch().Enable();
            new MainQuestChapterTasksViewShowConditionsPatch().Enable();
            new MainQuestTaskViewUpdateStatusPatch().Enable();
            new MainQuestTabViewDialogStartPatch().Enable();
            new MainQuestTabViewSelectChapterPatch().Enable();
            new NarrateGameHidePatch().Enable();
            new NarrateGameStopPatch().Enable();
            new NarrateControllerHidePatch().Enable();

            Host = AddComponent<SkipperExtendedComponent>();

            Logger.LogInfo("Skipper - Extended loaded. Hold " + DisplayHotkey.Value + " to show Skip buttons on BTR/Lightkeeper Tasks and the STORY tab.");
            Logger.LogInfo("STORY tab skip is from Story Skipper, originally created by Kaz.");
        }

        private void InitConfiguration()
        {
            ModEnabled = Config.Bind(
                MainSectionName,
                "1. Enabled",
                true,
                "Enable Skip/Finish buttons for BTR Driver and Lightkeeper quests in the Tasks menu, and Skip buttons on the STORY tab.");

            AlwaysDisplay = Config.Bind(
                MainSectionName,
                "2. Always display buttons",
                false,
                "If enabled, Skip/Finish buttons are always visible. Otherwise hold the hotkey.");

            DisplayHotkey = Config.Bind(
                MainSectionName,
                "3. Display hotkey",
                new KeyboardShortcut(KeyCode.LeftControl),
                "Holding this key reveals Skip/Finish buttons (same idea as Skipper).");

            ShowFinishButton = Config.Bind(
                MainSectionName,
                "4. Show Finish button",
                true,
                "When a BTR/Lightkeeper quest is ready to turn in, show a Finish button in the Tasks menu description.");
        }

        internal static void Tick()
        {
            if (ModEnabled == null || !ModEnabled.Value)
            {
                return;
            }

            Raid.WatchVisit();

            KeyboardShortcut hk = DisplayHotkey.Value;
            if (!Held && hk.IsDown())
            {
                Held = true;
                SkipButton.AttachVisible();
                SkipButton.RefreshAll();
                ChangeButtonVisibility(true);
            }
            else if (Held && (hk.IsUp() || !Input.GetKey(hk.MainKey)))
            {
                Held = false;
                SkipButton.RefreshAll();
                if (!AlwaysDisplay.Value)
                {
                    ChangeButtonVisibility(false);
                }
            }
        }

        private static void ChangeButtonVisibility(bool setVisibilityTo)
        {
            if (QuestObjectiveViewPatch.LastSeenObjectivesBlock == null ||
                !QuestObjectiveViewPatch.LastSeenObjectivesBlock.activeSelf)
            {
                return;
            }

            foreach (var button in QuestObjectiveViewPatch.LastSeenObjectivesBlock
                         .GetComponentsInChildren<DefaultUIButton>(includeInactive: true))
            {
                if (button.name != SkipButtonName && button.name != FinishButtonName)
                {
                    continue;
                }

                button.gameObject.SetActive(setVisibilityTo);
            }
        }
    }

    public class SkipperExtendedComponent : MonoBehaviour
    {
        public SkipperExtendedComponent(IntPtr pointer) : base(pointer)
        {
        }

        private void Update()
        {
            Plugin.Tick();
        }
    }
}
