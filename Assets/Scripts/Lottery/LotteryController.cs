using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;

namespace AnnualPartyLottery
{
    public sealed class LotteryController
    {
        private readonly object gate = new object();
        private readonly string eventId;
        private readonly bool allowRepeat;
        private readonly Participant[] participants;
        private readonly LotteryAward[] awards;
        private readonly ILotteryRoundStore store;
        private readonly bool fixedOrder;
        private readonly ProductionSession production;
        private readonly LotteryEngine engine = new LotteryEngine();
        private readonly HashSet<string> wonIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly int[] drawnByAward;

        private LotteryState state = LotteryState.Initializing;
        private int awardIndex;
        private int completedAwards;
        private LotteryRound round;
        private LotteryRoundResult pendingResult;
        private LotteryRoundResult committedResult;
        private LotteryActionResult? failure;

        public LotteryController(LotteryConfiguration configuration, ILotteryRoundStore store)
            : this((configuration ?? throw new ArgumentNullException(nameof(configuration))).Settings.eventId,
                configuration.Settings.allowRepeatWinning,
                configuration.Participants, configuration.Awards, store)
        {
            if (configuration.Settings.IsRehearsal)
                return;
            state = LotteryState.Validating;
            ProductionRules.ValidateAwards(configuration.Awards, configuration.Settings.allowRepeatWinning);
            if (participants.Length < ProductionRules.MinimumParticipants)
                throw new ConfigurationException("正式抽奖至少需要 24 名有效员工。");
            fixedOrder = true;
            production = store as ProductionSession;
            state = LotteryState.Ready;
            if (production != null)
                Restore();
        }

        public LotteryController(string eventId, bool allowRepeatWinning, IReadOnlyList<Participant> participants,
            IReadOnlyList<Award> awards, ILotteryRoundStore store)
        {
            if (string.IsNullOrWhiteSpace(eventId))
                throw new ArgumentException("An event ID is required.", nameof(eventId));
            this.eventId = eventId;
            allowRepeat = allowRepeatWinning;
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.participants = participants?.ToArray() ?? throw new ArgumentNullException(nameof(participants));
            LotteryEngine.ValidateCandidates(this.participants);

            if (awards == null || awards.Count == 0 || awards.Any(award => award == null ||
                string.IsNullOrWhiteSpace(award.id) || award.order <= 0 || award.totalCount <= 0 || award.drawCount <= 0))
                throw new ArgumentException("Awards must have valid identifiers, order and counts.", nameof(awards));
            this.awards = awards.OrderBy(award => award.order).Select(award => new LotteryAward(award)).ToArray();
            if (this.awards.Select(award => award.Id).Distinct(StringComparer.Ordinal).Count() != this.awards.Length ||
                this.awards.Select(award => award.Order).Distinct().Count() != this.awards.Length)
                throw new ArgumentException("Award identifiers and order values must be unique.", nameof(awards));

            drawnByAward = new int[this.awards.Length];
            state = LotteryState.Ready;
        }

        public LotteryStatus Status
        {
            get
            {
                lock (gate)
                {
                    return new LotteryStatus(state, awards[awardIndex], awardIndex, awards.Length,
                        drawnByAward[awardIndex], participants.Length, wonIds.Count, CandidateCount, round, failure, fixedOrder,
                        production == null || production.IsStarted);
                }
            }
        }

        public LotteryRoundResult CurrentResult
        {
            get { lock (gate) { return committedResult; } }
        }

        public IReadOnlyList<Participant> Participants => Array.AsReadOnly(participants);
        public IReadOnlyList<LotteryAward> Awards => Array.AsReadOnly(awards);
        public bool IsRehearsal => !fixedOrder;
        public bool WasRecovered => production?.WasRecovered == true;

        public IReadOnlyList<WinningRecord> WinningHistory()
        {
            lock (gate)
                return production?.QueryRecords() ?? rehearsalResults.AsEnumerable().Reverse()
                    .SelectMany(result => result.CreateRecords()).OrderByDescending(record =>
                        Array.FindIndex(awards, award => award.Id == record.AwardId)).ToArray();
        }

        private readonly List<LotteryRoundResult> rehearsalResults = new List<LotteryRoundResult>();

        public IReadOnlyList<Participant> CandidatesForDisplay()
        {
            lock (gate)
                return Array.AsReadOnly(participants.Where(person => allowRepeat || !wonIds.Contains(person.Id)).ToArray());
        }

        public LotteryActionResult MoveAward(int direction)
        {
            if (direction != -1 && direction != 1)
                throw new ArgumentOutOfRangeException(nameof(direction));
            lock (gate)
            {
                if (fixedOrder || (state != LotteryState.Ready && state != LotteryState.AwardCompleted))
                    return LotteryActionResult.InvalidState;
                var next = awardIndex + direction;
                if (next < 0 || next >= awards.Length)
                    return LotteryActionResult.NoAdjacentAward;

                awardIndex = next;
                UpdateIdleState();
                return LotteryActionResult.Success;
            }
        }

        public LotteryActionResult Start()
        {
            lock (gate)
            {
                if (state != LotteryState.Ready || (production != null && !production.IsStarted))
                    return LotteryActionResult.InvalidState;

                var award = awards[awardIndex];
                var count = Math.Min(award.DrawCount, award.TotalCount - drawnByAward[awardIndex]);
                if (CandidateCount < count)
                    return LotteryActionResult.InsufficientCandidates;

                var pool = participants.Where(person => allowRepeat || !wonIds.Contains(person.Id)).ToArray();
                round = new LotteryRound(award, pool, count);
                state = LotteryState.Rolling;
                return LotteryActionResult.Success;
            }
        }

        public LotteryActionResult Stop(string roundId) => BeginCommit(roundId, LotteryState.Rolling);

        public LotteryActionResult Retry(string roundId) => BeginCommit(roundId, LotteryState.Error);

        public LotteryActionResult FinishReveal(string roundId)
        {
            lock (gate)
            {
                if (!Matches(LotteryState.Revealing, roundId))
                    return LotteryActionResult.InvalidState;
                state = LotteryState.ShowingResult;
                return LotteryActionResult.Success;
            }
        }

        public LotteryActionResult Continue(string roundId)
        {
            lock (gate)
            {
                if (!Matches(LotteryState.ShowingResult, roundId))
                    return LotteryActionResult.InvalidState;
                try { production?.Acknowledge(roundId); }
                catch (Exception) { return LotteryActionResult.CommitFailed; }
                round = null;
                committedResult = null;
                if (fixedOrder && completedAwards < awards.Length)
                    awardIndex = completedAwards;
                UpdateIdleState();
                return LotteryActionResult.Success;
            }
        }

        private int CandidateCount => allowRepeat ? participants.Length : participants.Length - wonIds.Count;

        private void Restore()
        {
            state = LotteryState.Recovering;
            var roster = participants.ToDictionary(person => person.Id, StringComparer.Ordinal);
            foreach (var records in production.GetRounds())
            {
                var winners = records.Select(record => roster[record.ParticipantId]).ToArray();
                if (completedAwards == production.Confirmed)
                {
                    round = new LotteryRound(awards[completedAwards],
                        participants.Where(person => !wonIds.Contains(person.Id)).ToArray(), winners.Length, records[0].RoundId);
                    committedResult = new LotteryRoundResult(eventId, round, winners,
                        DateTimeOffset.ParseExact(records[0].DrawTime, "O", CultureInfo.InvariantCulture));
                }
                drawnByAward[completedAwards++] = winners.Length;
                foreach (var winner in winners)
                    wonIds.Add(winner.Id);
            }
            awardIndex = Math.Min(production.Confirmed, awards.Length - 1);
            if (committedResult != null)
                state = LotteryState.ShowingResult;
            else
                UpdateIdleState();
        }

        private LotteryActionResult BeginCommit(string roundId, LotteryState expectedState)
        {
            LotteryRound lockedRound;
            LotteryRoundResult result;
            lock (gate)
            {
                if (!Matches(expectedState, roundId))
                    return LotteryActionResult.InvalidState;
                state = LotteryState.Committing;
                failure = null;
                lockedRound = round;
                result = pendingResult;
            }

            if (result == null)
            {
                try { production?.BeginDraw(lockedRound.Id); }
                catch (Exception) { return Fail(LotteryActionResult.CommitFailed); }
                try
                {
                    result = new LotteryRoundResult(eventId, lockedRound, engine.Draw(lockedRound), DateTimeOffset.UtcNow);
                }
                catch (Exception e) when (e is CryptographicException || e is PlatformNotSupportedException)
                {
                    return Fail(LotteryActionResult.DrawFailed);
                }

                lock (gate)
                    pendingResult = result;
            }

            try
            {
                store.Commit(result);
            }
            catch (Exception)
            {
                return Fail(LotteryActionResult.CommitFailed);
            }

            lock (gate)
            {
                foreach (var winner in result.Winners)
                    wonIds.Add(winner.Id);
                drawnByAward[awardIndex] += result.Winners.Count;
                if (drawnByAward[awardIndex] == awards[awardIndex].TotalCount)
                    completedAwards++;
                pendingResult = null;
                committedResult = result;
                if (IsRehearsal)
                    rehearsalResults.Add(result);
                state = LotteryState.Revealing;
                return LotteryActionResult.Success;
            }
        }

        private LotteryActionResult Fail(LotteryActionResult reason)
        {
            lock (gate)
            {
                failure = reason;
                state = LotteryState.Error;
                return reason;
            }
        }

        private bool Matches(LotteryState expectedState, string roundId) =>
            state == expectedState && round != null && round.Id == roundId;

        private void UpdateIdleState()
        {
            if (completedAwards == awards.Length)
                state = LotteryState.AllCompleted;
            else
                state = drawnByAward[awardIndex] == awards[awardIndex].TotalCount
                    ? LotteryState.AwardCompleted : LotteryState.Ready;
        }
    }
}
