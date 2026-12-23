// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using EFT.Quests;

namespace Dark.BTRLightkeeperSkipper
{
    /// <summary>
    /// Story Skipper skip logic, originally written by Kaz. Kept free of UI code.
    /// It does what Skipper does for a trader-screen objective:
    /// the objective's progress checker is told the target value is reached, and the quest controller's
    /// condition counter is set to that value, which makes the game re-test the quest. When every required
    /// objective of a story step passes, the step turns "ready" and the native story flow can hand it in.
    /// </summary>
    internal static class SkipCore
    {
        private const int MaxDepth = 8;

        /// <summary>Whether a row should offer a Skip button.</summary>
        internal static bool CanSkip(Quest quest, Condition cond, QuestController controller, bool chapterOver, bool inRaid)
        {
            quest = OwnerQuest(quest, cond, controller) ?? quest;
            if (quest == null || cond == null || controller == null || inRaid || chapterOver || quest.InRaid || controller.InRaid)
            {
                return false;
            }
            if (quest.QuestStatus != EQuestStatus.Started)
            {
                return false;
            }
            try
            {
                Condition owned = MatchCondition(quest, cond);
                if (owned == null)
                {
                    return false;
                }
                return !quest.IsConditionDone(owned);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// The row's condition object is not always the instance stored on the quest. After a trader
        /// visit the story tab can show a newly revealed objective by id.
        /// </summary>
        internal static Condition MatchCondition(Quest quest, Condition cond)
        {
            if (quest?.ProgressCheckers == null || cond == null)
            {
                return null;
            }

            try
            {
                if (quest.ProgressCheckers.ContainsKey(cond))
                {
                    return cond;
                }
            }
            catch
            {
            }

            try
            {
                string id = cond.id.ToString();
                foreach (var pair in quest.ProgressCheckers)
                {
                    Condition key = pair.Key;
                    if (key != null && key.id.ToString() == id)
                    {
                        return key;
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        /// <summary>
        /// Story rows can show a later objective whose progress checker lives on the chapter
        /// sub-quest, not on the quest object the row was first bound to.
        /// </summary>
        internal static Quest OwnerQuest(Quest shown, Condition cond, QuestController controller)
        {
            if (HasChecker(shown, cond))
            {
                return shown;
            }

            MainQuest main = shown as MainQuest;
            QuestChapter chapter = main?.Chapter;
            QuestBook book = controller?.Quests;
            if (chapter != null && book != null)
            {
                try
                {
                    var ids = chapter.SubQuests;
                    if (ids != null)
                    {
                        for (int i = 0; i < ids.Count; i++)
                        {
                            Quest sub = book.GetConditional(ids[i].ToString());
                            if (HasChecker(sub, cond))
                            {
                                return sub;
                            }
                        }
                    }
                }
                catch
                {
                }

                if (HasChecker(chapter, cond))
                {
                    return chapter;
                }
            }

            return shown;
        }

        private static bool HasChecker(Quest quest, Condition cond)
        {
            return MatchCondition(quest, cond) != null;
        }

        /// <summary>
        /// Skips one objective and the required sub-objectives under it. Returns how many objectives were
        /// set to done. <paramref name="setCounter"/> stands for the quest controller's
        /// SetConditionCurrentValue.
        /// </summary>
        internal static int Skip(Quest quest, Condition cond, Action<Quest, Condition, double> setCounter, Action<string> warn)
        {
            if (quest == null || cond == null)
            {
                return 0;
            }
            int count = 0;
            SkipOne(quest, cond, setCounter, warn, 0, ref count);
            if (count > 0 && quest.QuestStatus == EQuestStatus.Started)
            {
                // SetConditionCurrentValue only re-tests the quest when the stored counter changes. If the
                // counter already held the target value (a find-item objective, say), re-test here.
                quest.CheckForStatusChange(EQuestStatus.AvailableForFinish, true, true, false, true);
            }
            return count;
        }

        private static void SkipOne(Quest quest, Condition cond, Action<Quest, Condition, double> setCounter, Action<string> warn, int depth, ref int count)
        {
            if (depth > MaxDepth)
            {
                return;
            }
            if (cond.ChildConditions != null)
            {
                var children = new List<Condition>();
                for (int i = 0; i < cond.ChildConditions.Count; i++)
                {
                    children.Add(cond.ChildConditions[i]);
                }
                foreach (Condition child in children)
                {
                    if (child != null && child.IsNecessary && !IsDone(quest, child))
                    {
                        SkipOne(quest, child, setCounter, warn, depth + 1, ref count);
                    }
                }
            }
            Condition owned = MatchCondition(quest, cond);
            if (owned == null || quest.ProgressCheckers == null || !quest.ProgressCheckers.TryGetValue(owned, out ConditionProgressChecker checker) || checker == null)
            {
                warn?.Invoke("objective " + cond.id + " of quest " + quest.Id + " has no progress checker, left as it is");
                return;
            }
            if (checker.HasGetter() && checker.Test())
            {
                return;
            }
            double target = TargetValue(owned);
            checker.SetCurrentValueGetter(_ => target);
            setCounter?.Invoke(quest, owned, target);
            if (!owned.IsNecessary && quest.CompletedConditions != null && !quest.CompletedConditions.Contains(owned))
            {
                // The game only lists required objectives as completed, but some story steps hide their
                // next objective until an optional sub-objective is listed there.
                quest.CompletedConditions.Add(owned);
            }
            count++;
        }

        /// <summary>
        /// A value that passes the objective's own test. Skipper always uses the objective's value, which never
        /// passes a strict test: several story steps wait for a global variable "&gt; 0", for example.
        /// </summary>
        internal static double TargetValue(Condition cond)
        {
            double v = cond.value;
            try
            {
                double success = CompareMethodExtensions.GetSuccessValue(cond.compareMethod, v);
                if (cond.compareMethod.Compare(success, v))
                {
                    return success;
                }
            }
            catch (ArgumentOutOfRangeException)
            {
            }
            foreach (double candidate in new[] { v, v + 1, v - 1, Math.Floor(v) + 1, Math.Ceiling(v) - 1 })
            {
                try
                {
                    if (cond.compareMethod.Compare(candidate, v))
                    {
                        return candidate;
                    }
                }
                catch (ArgumentOutOfRangeException)
                {
                    break;
                }
            }
            return v;
        }

        private static bool IsDone(Quest quest, Condition cond)
        {
            try
            {
                return quest.IsConditionDone(cond);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>The real counter setter: the out-of-raid quest controller's conditions manager.</summary>
        internal static Action<Quest, Condition, double> CounterSetterFor(QuestController controller, Action<string> warn)
        {
            var manager = controller?.ConditionsConnectorsManager;
            if (manager != null)
            {
                return (q, c, v) => manager.SetConditionCurrentValue(manager.Profile, q, c, v, true);
            }
            warn?.Invoke("the quest controller (" + (controller?.GetType().Name ?? "none") + ") has no conditions manager; the skip is kept in memory only");
            return null;
        }
    }

    internal static class Raid
    {
        private static bool _inVisit;
        private static bool _pendingVisitRescan;

        /// <summary>True in a real raid. Hideout and trader-visit narrate worlds are not raids.</summary>
        internal static bool Now
        {
            get
            {
                var world = Comfort.Common.Singleton<EFT.GameWorld>.Instance;
                if (world == null || world.MainPlayer == null)
                {
                    return false;
                }
                if (world.MainPlayer is EFT.HideoutPlayer || world.MainPlayer is EFT.NarratePlayer)
                {
                    return false;
                }
                return world is not NarrateGameWorld;
            }
        }

        internal static bool InVisit
        {
            get
            {
                var world = Comfort.Common.Singleton<EFT.GameWorld>.Instance;
                if (world is NarrateGameWorld)
                {
                    return true;
                }
                return world?.MainPlayer is EFT.NarratePlayer;
            }
        }

        internal static void NoteVisitEnded()
        {
            _inVisit = false;
            _pendingVisitRescan = true;
        }

        /// <summary>
        /// Watch the trader-visit narrate raid. After it ends, attach SKIP buttons once
        /// the STORY tab is on screen. This is a leave-visit check, not a repeating scan.
        /// </summary>
        internal static void WatchVisit()
        {
            bool visit = InVisit;
            if (visit)
            {
                _inVisit = true;
            }
            else if (_inVisit)
            {
                NoteVisitEnded();
            }

            if (!_pendingVisitRescan || visit)
            {
                return;
            }

            if (!SkipButton.StoryTabVisible())
            {
                return;
            }

            SkipButton.AttachVisible();
            SkipButton.RefreshAll();
            _pendingVisitRescan = false;
        }
    }
}
