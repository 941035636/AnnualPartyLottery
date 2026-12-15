using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace AnnualPartyLottery.Tests
{
    public sealed class LotteryTests
    {
        [Test]
        public void FullRosterSamplingUsesIdsAndLeavesInputIntact()
        {
            var people = People(1000);
            var original = people.ToArray();
            var engine = new LotteryEngine();
            var winners = engine.Draw(people, people.Length);
            Assert.That(winners.Select(person => person.Id), Is.EquivalentTo(original.Select(person => person.Id)));
            Assert.That(winners.Select(person => person.Name).Distinct().Count(), Is.EqualTo(1));
            Assert.That(people, Is.EqualTo(original));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(4)]
        public void SamplingRejectsInvalidCounts(int count)
        {
            Assert.That(() => new LotteryEngine().Draw(People(3), count), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void SamplingRejectsDuplicateIdentifiers()
        {
            var people = People(3);
            people[1] = new Participant(people[0].Id, "不同人名", "");
            Assert.That(() => new LotteryEngine().Draw(people, 2), Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void BatchesReduceToExactQuotaAndEndTheEventAfterAcknowledgment()
        {
            var store = new RecordingStore();
            var controller = Create(5, store, Award("lucky", 1, 5, 2));
            foreach (var expectedCount in new[] { 2, 2, 1 })
            {
                Assert.That(controller.Status.NextDrawCount, Is.EqualTo(expectedCount));
                var result = CompleteRound(controller);
                Assert.That(result.Winners.Count, Is.EqualTo(expectedCount));
                Assert.That(controller.Status.UniqueWinnerCount + controller.Status.CandidateCount, Is.EqualTo(5));
            }

            Assert.That(controller.Status.State, Is.EqualTo(LotteryState.AllCompleted));
            Assert.That(controller.Status.AwardDrawnCount, Is.EqualTo(5));
            Assert.That(controller.Status.CanStart, Is.False);
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(store.Rounds.Select(round => round.Round.Id).Distinct().Count(), Is.EqualTo(3));
            Assert.That(store.Rounds.SelectMany(round => round.Winners).Select(person => person.Id).Distinct().Count(),
                Is.EqualTo(5));
        }

        [Test]
        public void AwardNavigationUsesConfiguredOrderAndCompletedAwardsStayLocked()
        {
            var controller = Create(2, new RecordingStore(), Award("second", 2, 1, 1), Award("first", 1, 1, 1));
            Assert.That(controller.Status.Award.Id, Is.EqualTo("first"));
            Assert.That(controller.MoveAward(-1), Is.EqualTo(LotteryActionResult.NoAdjacentAward));
            CompleteRound(controller);
            Assert.That(controller.Status.State, Is.EqualTo(LotteryState.AwardCompleted));
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Status.Award.Id, Is.EqualTo("second"));
            Assert.That(controller.Status.State, Is.EqualTo(LotteryState.Ready));
            Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.NoAdjacentAward));
            Assert.That(controller.MoveAward(-1), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Status.State, Is.EqualTo(LotteryState.AwardCompleted));
            Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.Success));
            CompleteRound(controller);
            Assert.That(controller.Status.State, Is.EqualTo(LotteryState.AllCompleted));
        }

        [Test]
        public void InsufficientCandidatesDoNotOpenARoundOrWriteAnything()
        {
            var store = new RecordingStore();
            var controller = Create(2, store, Award("first", 1, 1, 1), Award("second", 2, 2, 2));
            CompleteRound(controller);
            controller.MoveAward(1);
            Assert.That(controller.Status.CandidateCount, Is.EqualTo(1));
            Assert.That(controller.Status.CanStart, Is.False);
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InsufficientCandidates));
            Assert.That(controller.Status.Round, Is.Null);
            Assert.That(controller.CurrentResult, Is.Null);
            Assert.That(store.Rounds.Count, Is.EqualTo(1));
        }

        [Test]
        public void RepeatPolicyAllowsCrossRoundWinsAndStillPreventsWithinRoundDuplicates()
        {
            var store = new RecordingStore();
            var controller = new LotteryController("event", true, People(2), new[] { Award("a", 1, 4, 2) }, store);
            var first = CompleteRound(controller);
            Assert.That(controller.Status.CandidateCount, Is.EqualTo(2));
            var second = CompleteRound(controller);
            Assert.That(first.Winners.Select(person => person.Id), Is.Unique);
            Assert.That(second.Winners.Select(person => person.Id), Is.EquivalentTo(first.Winners.Select(person => person.Id)));
            Assert.That(controller.Status.UniqueWinnerCount, Is.EqualTo(2));
            Assert.That(controller.Status.AwardDrawnCount, Is.EqualTo(4));
        }

        [Test]
        public void StaleOrRepeatedCommandsCannotAdvanceAnotherRoundOrDismissAnUnfinishedReveal()
        {
            var controller = Create(3, new RecordingStore(), Award("first", 1, 2, 1), Award("next", 2, 1, 1));
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
            var first = controller.Status.Round.Id;
            Assert.That(controller.Status.CanExit, Is.False);
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.Stop(first), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Stop(first), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.Continue(first), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.FinishReveal(first), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.Continue(first), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Status.CanExit, Is.True);
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
            var second = controller.Status.Round.Id;
            Assert.That(second, Is.Not.EqualTo(first));
            Assert.That(controller.Stop(first), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.Stop(second), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.FinishReveal(first), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.FinishReveal(second), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Continue(first), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.CurrentResult.Round.Id, Is.EqualTo(second));
        }

        [Test]
        public void FailedCommitKeepsResultPrivateAndRetriesSameRoundAfterUncertainWrite()
        {
            var store = new UncertainStore();
            var controller = Create(6, store, Award("stage", 1, 2, 2));
            controller.Start();
            var roundId = controller.Status.Round.Id;
            Assert.That(controller.Stop(roundId), Is.EqualTo(LotteryActionResult.CommitFailed));
            Assert.That(controller.Status.State, Is.EqualTo(LotteryState.Error));
            Assert.That(controller.Status.Failure, Is.EqualTo(LotteryActionResult.CommitFailed));
            Assert.That(controller.Status.CanExit, Is.False);
            Assert.That(controller.Status.AwardDrawnCount, Is.Zero);
            Assert.That(controller.Status.UniqueWinnerCount, Is.Zero);
            Assert.That(controller.Status.CandidateCount, Is.EqualTo(6));
            Assert.That(controller.CurrentResult, Is.Null);
            Assert.That(controller.Stop(roundId), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.Retry("unknown"), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(controller.Retry(roundId), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.Status.State, Is.EqualTo(LotteryState.Revealing));
            Assert.That(controller.Status.AwardDrawnCount, Is.EqualTo(2));
            Assert.That(controller.Status.UniqueWinnerCount, Is.EqualTo(2));
            Assert.That(controller.Status.Failure, Is.Null);
            Assert.That(controller.Retry(roundId), Is.EqualTo(LotteryActionResult.InvalidState));
            Assert.That(store.Attempts.Count, Is.EqualTo(2));
            Assert.That(store.Attempts[1], Is.SameAs(store.Attempts[0]));
            Assert.That(store.Saved.Count, Is.EqualTo(1));
            Assert.That(controller.CurrentResult, Is.SameAs(store.Attempts[0]));
            var records = controller.CurrentResult.CreateRecords();
            Assert.That(records.Select(record => record.RecordId), Is.Unique);
            Assert.That(records.All(record => record.RoundId == roundId && record.AwardId == "stage" &&
                record.AwardName == "测试奖" && record.PrizeName == "测试礼品" && record.EventId == "event"), Is.True);
            Assert.That(records.Select(record => record.ParticipantId), Is.EqualTo(store.Saved[roundId].Select(record => record.ParticipantId)));
            Assert.That(records.Select(record => record.DrawTime), Is.EqualTo(store.Saved[roundId].Select(record => record.DrawTime)));
            records[0].ParticipantId = "mutated";
            Assert.That(controller.CurrentResult.CreateRecords()[0].ParticipantId, Is.Not.EqualTo("mutated"));
        }

        [Test]
        public void ConcurrentInputsAllowOneStartAndOneCommit()
        {
            using (var store = new BlockingStore())
            {
                var controller = Create(2, store, Award("a", 1, 2, 2), Award("b", 2, 1, 1));
                var starts = new LotteryActionResult[12];
                Parallel.For(0, starts.Length, i => starts[i] = controller.Start());
                Assert.That(starts.Count(result => result == LotteryActionResult.Success), Is.EqualTo(1));
                var round = controller.Status.Round.Id;
                var stop = Task.Run(() => controller.Stop(round));
                try
                {
                    Assert.That(store.Entered.Wait(TimeSpan.FromSeconds(5)), Is.True, "The stop operation did not enter the store.");
                    Assert.That(controller.Status.State, Is.EqualTo(LotteryState.Committing));
                    Assert.That(controller.Status.AwardDrawnCount, Is.Zero);
                    Assert.That(controller.CurrentResult, Is.Null);
                    Assert.That(controller.Stop(round), Is.EqualTo(LotteryActionResult.InvalidState));
                    Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.InvalidState));
                    Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.InvalidState));
                    Assert.That(controller.Continue(round), Is.EqualTo(LotteryActionResult.InvalidState));
                    Assert.That(controller.Retry(round), Is.EqualTo(LotteryActionResult.InvalidState));
                }
                finally
                {
                    store.Release.Set();
                    stop.GetAwaiter().GetResult();
                }
                Assert.That(stop.Result, Is.EqualTo(LotteryActionResult.Success));
                Assert.That(store.Writes, Is.EqualTo(1));
                Assert.That(controller.Status.AwardDrawnCount, Is.EqualTo(2));
            }
        }

        [Test]
        public void ConfigurationChangesDoNotChangeTheLockedRound()
        {
            var participants = People(3);
            var award = Award("a", 1, 2, 2);
            var controller = new LotteryController("event", false, participants, new[] { award }, new RecordingStore());
            controller.Start();
            var round = controller.Status.Round;
            award.name = "变更";
            award.drawCount = 1;
            participants[0] = new Participant("changed", "替换人员", "");
            Assert.That(controller.Stop(round.Id), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(round.DrawCount, Is.EqualTo(2));
            Assert.That(round.CandidateCount, Is.EqualTo(3));
            Assert.That(round.Award.Name, Is.EqualTo("测试奖"));
            Assert.That(controller.CurrentResult.Winners.Count, Is.EqualTo(2));
            Assert.That(controller.CurrentResult.Winners.Any(person => person.Id == "changed"), Is.False);
        }

        [Test]
        public void RehearsalConfigurationSupportsAllFiveAwardsAndTheFullRoster()
        {
            var service = new ConfigService(new EventPaths(Path.GetDirectoryName(Application.dataPath)));
            var store = new RecordingStore();
            var controller = new LotteryController(service.Load(service.ReadSettings()), store);
            Assert.That(controller.Status.ParticipantCount, Is.EqualTo(1000));
            Assert.That(controller.Status.AwardCount, Is.EqualTo(5));
            while (controller.Status.State != LotteryState.AllCompleted)
            {
                if (controller.Status.State == LotteryState.AwardCompleted)
                    Assert.That(controller.MoveAward(1), Is.EqualTo(LotteryActionResult.Success));
                else
                    CompleteRound(controller);
            }
            var records = store.Rounds.SelectMany(round => round.CreateRecords()).ToArray();
            Assert.That(records.Length, Is.EqualTo(39));
            Assert.That(records.Select(record => record.ParticipantId), Is.Unique);
            Assert.That(controller.Status.CandidateCount, Is.EqualTo(961));
        }

        private static LotteryController Create(int people, ILotteryRoundStore store, params Award[] awards) =>
            new LotteryController("event", false, People(people), awards, store);

        private static Participant[] People(int count) => Enumerable.Range(1, count)
            .Select(i => new Participant(i.ToString("D4"), "虚构同名", "测试部门")).ToArray();

        private static Award Award(string id, int order, int total, int draw) => new Award
        {
            id = id, order = order, totalCount = total, drawCount = draw, name = "测试奖", prize = "测试礼品"
        };

        private static LotteryRoundResult CompleteRound(LotteryController controller)
        {
            Assert.That(controller.Start(), Is.EqualTo(LotteryActionResult.Success));
            var id = controller.Status.Round.Id;
            Assert.That(controller.Stop(id), Is.EqualTo(LotteryActionResult.Success));
            Assert.That(controller.FinishReveal(id), Is.EqualTo(LotteryActionResult.Success));
            var result = controller.CurrentResult;
            Assert.That(controller.Continue(id), Is.EqualTo(LotteryActionResult.Success));
            return result;
        }

        private sealed class RecordingStore : ILotteryRoundStore
        {
            public List<LotteryRoundResult> Rounds { get; } = new List<LotteryRoundResult>();
            public void Commit(LotteryRoundResult result) => Rounds.Add(result);
        }

        private sealed class UncertainStore : ILotteryRoundStore
        {
            public List<LotteryRoundResult> Attempts { get; } = new List<LotteryRoundResult>();
            public Dictionary<string, WinningRecord[]> Saved { get; } = new Dictionary<string, WinningRecord[]>();

            public void Commit(LotteryRoundResult result)
            {
                Attempts.Add(result);
                if (Saved.ContainsKey(result.Round.Id))
                    return;
                Saved.Add(result.Round.Id, result.CreateRecords());
                throw new IOException("Simulated interrupted confirmation after the write.");
            }
        }

        private sealed class BlockingStore : ILotteryRoundStore, IDisposable
        {
            public ManualResetEventSlim Entered { get; } = new ManualResetEventSlim();
            public ManualResetEventSlim Release { get; } = new ManualResetEventSlim();
            public int Writes { get; private set; }

            public void Commit(LotteryRoundResult result)
            {
                Writes++;
                Entered.Set();
                if (!Release.Wait(TimeSpan.FromSeconds(10)))
                    throw new IOException("The test did not release the store.");
            }

            public void Dispose()
            {
                Entered.Dispose();
                Release.Dispose();
            }
        }
    }
}
