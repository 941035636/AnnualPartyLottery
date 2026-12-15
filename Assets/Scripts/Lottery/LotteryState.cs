using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnnualPartyLottery
{
    public enum LotteryState
    {
        Initializing,
        Validating,
        Recovering,
        Ready,
        Rolling,
        Committing,
        Revealing,
        ShowingResult,
        AwardCompleted,
        AllCompleted,
        Error
    }

    public enum LotteryActionResult
    {
        Success,
        InvalidState,
        NoAdjacentAward,
        InsufficientCandidates,
        DrawFailed,
        CommitFailed
    }

    public sealed class LotteryAward
    {
        public string Id { get; }
        public string Name { get; }
        public string Prize { get; }
        public string Image { get; }
        public int Order { get; }
        public int TotalCount { get; }
        public int DrawCount { get; }

        internal LotteryAward(Award award)
        {
            Id = award.id;
            Name = award.name;
            Prize = award.prize;
            Image = award.image;
            Order = award.order;
            TotalCount = award.totalCount;
            DrawCount = award.drawCount;
        }
    }

    public sealed class LotteryRound
    {
        public string Id { get; }
        public LotteryAward Award { get; }
        public int CandidateCount => Candidates.Length;
        public int DrawCount { get; }
        internal Participant[] Candidates { get; }

        internal LotteryRound(LotteryAward award, Participant[] candidates, int drawCount, string id = null)
        {
            Id = id ?? Guid.NewGuid().ToString("N");
            Award = award;
            Candidates = candidates;
            DrawCount = drawCount;
        }
    }

    public sealed class LotteryStatus
    {
        public LotteryState State { get; }
        public LotteryAward Award { get; }
        public int AwardIndex { get; }
        public int AwardCount { get; }
        public int AwardDrawnCount { get; }
        public int AwardRemaining => Award.TotalCount - AwardDrawnCount;
        public int NextDrawCount => Math.Min(AwardRemaining, Award.DrawCount);
        public int ParticipantCount { get; }
        public int UniqueWinnerCount { get; }
        public int CandidateCount { get; }
        public bool CanStart => EntryConfirmed && State == LotteryState.Ready && CandidateCount >= NextDrawCount;
        public bool CanStop => State == LotteryState.Rolling;
        public bool CanContinue => State == LotteryState.ShowingResult;
        public bool IsComplete => State == LotteryState.AllCompleted;
        private bool EntryConfirmed { get; }
        public bool FixedOrder { get; }
        public bool CanExit => State == LotteryState.Ready || State == LotteryState.AwardCompleted ||
            State == LotteryState.AllCompleted;
        public LotteryRound Round { get; }
        public LotteryActionResult? Failure { get; }

        internal LotteryStatus(LotteryState state, LotteryAward award, int index, int awardCount, int drawnCount,
            int participantCount, int uniqueWinnerCount, int candidateCount, LotteryRound round,
            LotteryActionResult? failure, bool fixedOrder, bool entryConfirmed)
        {
            FixedOrder = fixedOrder;
            EntryConfirmed = entryConfirmed;
            State = state;
            Award = award;
            AwardIndex = index;
            AwardCount = awardCount;
            AwardDrawnCount = drawnCount;
            ParticipantCount = participantCount;
            UniqueWinnerCount = uniqueWinnerCount;
            CandidateCount = candidateCount;
            Round = round;
            Failure = failure;
        }
    }

    public sealed class LotteryRoundResult
    {
        public string EventId { get; }
        public LotteryRound Round { get; }
        public DateTimeOffset DrawTime { get; }
        public IReadOnlyList<Participant> Winners { get; }

        internal LotteryRoundResult(string eventId, LotteryRound round, Participant[] winners, DateTimeOffset drawTime)
        {
            EventId = eventId;
            Round = round;
            DrawTime = drawTime;
            Winners = Array.AsReadOnly(winners);
        }

        public WinningRecord[] CreateRecords()
        {
            var records = new WinningRecord[Winners.Count];
            for (var i = 0; i < records.Length; i++)
            {
                var winner = Winners[i];
                records[i] = new WinningRecord
                {
                    RecordId = Round.Id + "-" + (i + 1).ToString(CultureInfo.InvariantCulture),
                    EventId = EventId,
                    RoundId = Round.Id,
                    AwardId = Round.Award.Id,
                    AwardName = Round.Award.Name,
                    PrizeName = Round.Award.Prize,
                    ParticipantId = winner.Id,
                    ParticipantName = winner.Name,
                    Department = winner.Department,
                    DrawTime = DrawTime.ToString("O", CultureInfo.InvariantCulture)
                };
            }
            return records;
        }
    }

    public interface ILotteryRoundStore
    {
        // Return after the entire round is committed. Retrying the same round ID must be idempotent.
        // If the outcome is uncertain, throw so the controller keeps the same result for a retry.
        void Commit(LotteryRoundResult result);
    }
}
