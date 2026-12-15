using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace AnnualPartyLottery
{
    public sealed class LotteryEngine
    {
        public IReadOnlyList<Participant> Draw(IReadOnlyList<Participant> candidates, int count)
        {
            if (candidates == null)
                throw new ArgumentNullException(nameof(candidates));
            if (count <= 0 || count > candidates.Count)
                throw new ArgumentOutOfRangeException(nameof(count));

            var pool = candidates.ToArray();
            ValidateCandidates(pool);
            return Array.AsReadOnly(Sample(pool, count));
        }

        internal static void ValidateCandidates(IReadOnlyList<Participant> candidates)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (candidates.Any(person => person == null || string.IsNullOrWhiteSpace(person.Id) || !ids.Add(person.Id)))
                throw new ArgumentException("Candidate identifiers must be nonempty and unique.", nameof(candidates));
        }

        internal Participant[] Draw(LotteryRound round) => Sample((Participant[])round.Candidates.Clone(), round.DrawCount);

        private static Participant[] Sample(Participant[] pool, int count)
        {
            var winners = new Participant[count];
            using (var random = RandomNumberGenerator.Create())
            {
                var bytes = new byte[sizeof(uint)];
                for (var index = 0; index < count; index++)
                {
                    var selected = index + UniformIndex(random, bytes, pool.Length - index);
                    winners[index] = pool[selected];
                    pool[selected] = pool[index];
                }
            }
            return winners;
        }

        private static int UniformIndex(RandomNumberGenerator random, byte[] bytes, int count)
        {
            var bound = (uint)count;
            // Discard the incomplete bucket before reducing a full-width random value modulo bound.
            var cutoff = unchecked(0u - bound) % bound;
            uint value;
            do
            {
                random.GetBytes(bytes);
                value = BitConverter.ToUInt32(bytes, 0);
            } while (value < cutoff);
            return (int)(value % bound);
        }
    }
}
