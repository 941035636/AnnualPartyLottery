using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace AnnualPartyLottery
{
    public sealed class ProductionSession : ILotteryRoundStore, IDisposable
    {
        [Serializable]
        private sealed class Person
        {
            public string id, name, department;
        }

        [Serializable]
        private sealed class Round
        {
            public string id;
            public WinningRecord[] records;
        }

        [Serializable]
        private sealed class Snapshot
        {
            public int schemaVersion = 1;
            public int revision;
            public string mode = "production";
            public string eventId, sessionId, title, createdUtc, rosterSha256, state;
            public Person[] roster;
            public Award[] awards;
            public Round[] rounds = Array.Empty<Round>();
            public int confirmed;
        }

        [Serializable]
        private sealed class Envelope
        {
            public string parent, payload, sha256;
        }

        private readonly string eventDirectory, activeSession;
        private string directory, primary, pending, previous, marker, head, intent;
        private readonly FileStream lease;
        private Snapshot snapshot;
        private Envelope current;
        private string completedId, completedHash;

        public string DirectoryPath => directory;
        public bool IsStarted => current != null;
        public bool WasRecovered { get; }
        internal int Confirmed => snapshot.confirmed;
        public LotteryConfiguration Configuration { get; }

        public ProductionSession(string root, AppSettings settings, Func<LotteryConfiguration> loadNew)
        {
            if (settings.runMode != "production" || settings.allowRepeatWinning)
                throw new ConfigurationException("正式会话要求正式模式并禁止重复中奖。");
            ProductionRules.ValidateEventId(settings.eventId);
            eventDirectory = Path.Combine(root, "Production", settings.eventId.ToLowerInvariant());
            activeSession = Path.Combine(eventDirectory, "active-session");
            try
            {
                Directory.CreateDirectory(eventDirectory);
                // One lease covers the entire event, including the switch to another draw.
                lease = new FileStream(Path.Combine(eventDirectory, "session.lock"), FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None);
                string active = null;
                if (Exists(activeSession))
                {
                    active = File.ReadAllText(activeSession);
                    if (!Guid.TryParseExact(active, "N", out _))
                        throw new InvalidDataException("Invalid active session.");
                    BindFiles(Path.Combine(eventDirectory, "Sessions", active), Path.Combine(root, "session-" + active + ".head"));
                    if (!Exists(primary)) throw new InvalidDataException("Missing active session.");
                }
                else
                {
                    // Only the first draw session lives directly in the event folder.
                    // Falling back to it after a relaunch could reopen an unfinished award.
                    var sessions = Path.Combine(eventDirectory, "Sessions");
                    if (Exists(sessions) && Directory.EnumerateFileSystemEntries(sessions).Any())
                        throw new ConfigurationException("正式场次索引丢失，无法确认抽奖进度。已暂停开奖，请保留存档并联系技术人员。");
                    BindFiles(eventDirectory, Path.Combine(root, "production-" + settings.eventId.ToLowerInvariant() + ".head"));
                }
                var probe = Path.Combine(directory, "write-probe");
                AtomicFile.Write(probe, "ok");
                File.Delete(probe);
                if (Exists(primary))
                {
                    Reload(settings.eventId);
                    if (active != null && snapshot.sessionId != active)
                        throw new InvalidDataException("Active session mismatch.");
                    if (snapshot.state == "completed")
                    {
                        // A crash can occur between the final acknowledgement and the board export.
                        if (!Exists(Path.Combine(directory, "中奖汇总.xlsx"))) ExportResults();
                        completedId = snapshot.sessionId;
                        completedHash = current.sha256;
                        current = null;
                    }
                    else WasRecovered = true;
                }
                else if (Exists(marker) || Exists(previous) || Exists(pending) || Exists(head) || Exists(intent))
                    throw new InvalidDataException("Missing authoritative session.");

                if (!IsStarted)
                {
                    var config = loadNew();
                    snapshot = new Snapshot
                    {
                        eventId = settings.eventId,
                        title = settings.annualTitle,
                        sessionId = Guid.NewGuid().ToString("N"),
                        createdUtc = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                        rosterSha256 = config.RosterDigest,
                        roster = config.Participants.Select(p => new Person
                            { id = p.Id, name = p.Name, department = p.Department }).ToArray(),
                        awards = config.Awards.ToArray(),
                        state = "ready"
                    };
                    Validate(snapshot, settings.eventId);
                }
                settings.annualTitle = snapshot.title;
                Configuration = new LotteryConfiguration(settings, Array.AsReadOnly(snapshot.roster.Select(
                    p => new Participant(p.id, p.name, p.department)).ToArray()),
                    Array.AsReadOnly(JsonUtility.FromJson<Snapshot>(JsonUtility.ToJson(snapshot)).awards),
                    snapshot.rosterSha256);
            }
            catch (Exception error)
            {
                lease?.Dispose();
                if (error is ConfigurationException)
                    throw;
                if (error is InvalidDataException || error is ArgumentException)
                    throw new ConfigurationException("正式会话记录损坏或不一致，已停止开奖。请保留记录并联系技术人员。", error);
                if (error is IOException || error is UnauthorizedAccessException)
                    throw new ConfigurationException("无法打开或写入正式存储目录，请检查权限、磁盘空间和其他客户端实例。", error);
                throw;
            }
        }

        private void BindFiles(string folder, string headPath)
        {
            directory = folder;
            head = headPath;
            primary = Path.Combine(directory, "session.json");
            pending = Path.Combine(directory, "pending.json");
            previous = Path.Combine(directory, "session.previous.json");
            marker = Path.Combine(directory, "initialized");
            intent = Path.Combine(directory, "draw.intent");
        }

        // Only a launch that found a finished session can enter this path. Keep the
        // previous journal active until the host confirms and all new files are durable.
        private void ConfirmNextSession()
        {
            var first = snapshot;
            try
            {
                Reload(first.eventId);
                if (snapshot.state != "completed" || snapshot.sessionId != completedId ||
                    current.sha256 != completedHash || (directory == eventDirectory ? Exists(activeSession) :
                    File.ReadAllText(activeSession) != completedId))
                    throw new InvalidDataException("The completed session changed.");
            }
            finally
            {
                snapshot = first;
                current = null;
            }

            var initial = Pack(first, "");
            var folder = Path.Combine(eventDirectory, "Sessions", first.sessionId);
            var pin = Path.Combine(Path.GetDirectoryName(head), "session-" + first.sessionId + ".head");
            if (Directory.Exists(folder) || Exists(pin))
                throw new IOException("Session already exists.");
            Directory.CreateDirectory(folder);
            AtomicFile.Write(Path.Combine(folder, "initialized"), "v2:" + first.sessionId);
            AtomicFile.Write(Path.Combine(folder, "session.json"), JsonUtility.ToJson(initial));
            AtomicFile.Write(pin, initial.sha256);
            AtomicFile.Write(activeSession, first.sessionId);
            BindFiles(folder, pin);
            current = initial;
        }

        public void ConfirmEntry()
        {
            EnsureOpen();
            if (IsStarted)
                return;
            if (completedId != null)
            {
                ConfirmNextSession();
                return;
            }
            if (Exists(primary))
            {
                Reload(snapshot.eventId);
                return;
            }
            var next = Pack(snapshot, "");
            if (Exists(marker) && File.ReadAllText(marker) != snapshot.sessionId)
                throw new InvalidDataException("Cannot initialize over an existing session.");
            AtomicFile.Write(marker, snapshot.sessionId);
            AtomicFile.Write(primary, JsonUtility.ToJson(next));
            Reload(snapshot.eventId);
        }

        // Seal the round before the random draw so an interrupted prepare cannot authorize a different draw.
        internal void BeginDraw(string roundId)
        {
            EnsureOpen();
            Reload(snapshot.eventId, roundId);
            if (snapshot.confirmed != snapshot.rounds.Length || snapshot.confirmed >= snapshot.awards.Length)
                throw new InvalidDataException("There is no award available to draw.");
            if (!Exists(intent))
                AtomicFile.Write(intent, roundId + "\n" + current.sha256);
        }

        public void Commit(LotteryRoundResult result)
        {
            EnsureOpen();
            Reload(snapshot.eventId, result.Round.Id);
            var records = result.CreateRecords();
            var existing = snapshot.rounds.SingleOrDefault(round => round.id == result.Round.Id);
            var completed = new Round { id = result.Round.Id, records = records };
            if (existing != null)
            {
                if (JsonUtility.ToJson(existing) != JsonUtility.ToJson(completed))
                    throw new InvalidDataException("Conflicting contents for an existing round.");
                return;
            }
            if (snapshot.confirmed != snapshot.rounds.Length || snapshot.confirmed >= snapshot.awards.Length ||
                result.Round.Award.Id != snapshot.awards[snapshot.confirmed].id || !Exists(intent))
                throw new InvalidDataException("Wrong round or award.");
            var next = Copy();
            next.rounds = next.rounds.Concat(new[] { completed }).ToArray();
            next.state = "saved";
            Publish(next);
        }

        internal void Acknowledge(string roundId)
        {
            EnsureOpen();
            Reload(snapshot.eventId);
            if (snapshot.rounds.LastOrDefault()?.id != roundId)
                throw new InvalidDataException("Cannot acknowledge another round.");
            if (snapshot.confirmed == snapshot.rounds.Length)
                return;
            var next = Copy();
            next.confirmed++;
            next.state = next.confirmed == next.awards.Length ? "completed" : "ready";
            Publish(next);
        }

        internal IReadOnlyList<WinningRecord[]> GetRounds() => snapshot.rounds.Select(round =>
            JsonUtility.FromJson<Round>(JsonUtility.ToJson(round)).records).ToArray();

        public IReadOnlyList<WinningRecord> QueryRecords() => GetRounds().Reverse().SelectMany(records => records).ToArray();

        public string ExportResults()
        {
            EnsureOpen();
            if (!IsStarted) throw new InvalidOperationException("Confirm entry before exporting results.");
            var path = Path.Combine(directory, "中奖汇总.xlsx");
            ResultWorkbook.Write(path, QueryRecords());
            return path;
        }

        private void EnsureOpen()
        {
            if (lease.SafeFileHandle.IsClosed)
                throw new ObjectDisposedException(nameof(ProductionSession));
        }

        private Snapshot Copy() => JsonUtility.FromJson<Snapshot>(current.payload);

        private void Publish(Snapshot next)
        {
            next.revision++;
            Validate(next, snapshot.eventId);
            var envelope = Pack(next, current.sha256);
            AtomicFile.Write(pending, JsonUtility.ToJson(envelope));
            Reload(snapshot.eventId);
        }

        private void Reload(string eventId, string retryRoundId = null)
        {
            var main = Read(primary, eventId, out var saved);
            var recordedSession = File.ReadAllText(marker);
            bool legacy = recordedSession == saved.sessionId;
            if (!legacy && recordedSession != "v2:" + saved.sessionId)
                throw new InvalidDataException("Session marker does not match.");
            if (current != null && (saved.revision < snapshot.revision ||
                (saved.revision == snapshot.revision && main.sha256 != current.sha256)))
                throw new InvalidDataException("The authoritative session regressed.");

            var prepared = Exists(pending) ? Read(pending, eventId, out _) : null;
            var pinnedHead = Exists(head) ? File.ReadAllText(head) : null;
            if ((pinnedHead == null && !legacy) || (pinnedHead != null && pinnedHead != main.sha256 &&
                (prepared?.sha256 != main.sha256 || pinnedHead != main.parent)))
                throw new InvalidDataException("The authoritative session does not match its published revision.");

            if (saved.revision == 0)
            {
                if (!string.IsNullOrEmpty(main.parent) || Exists(previous))
                    throw new InvalidDataException("An initial session cannot have a previous revision.");
            }
            else
            {
                if (!Exists(previous))
                    throw new InvalidDataException("The previous revision is missing.");
                var prior = Read(previous, eventId, out var backup);
                if (prior.sha256 != main.parent)
                    throw new InvalidDataException("Previous revision does not match the authoritative record.");
                ValidateAdvance(backup, saved);
            }

            bool hasIntent = Exists(intent);
            if (hasIntent)
            {
                var draw = File.ReadAllLines(intent);
                if (draw.Length != 2 || !Guid.TryParseExact(draw[0], "N", out _))
                    throw new InvalidDataException("Invalid draw intent.");
                bool committed = saved.rounds.LastOrDefault()?.id == draw[0] && main.parent == draw[1] &&
                    saved.confirmed < saved.rounds.Length;
                if (!committed)
                {
                    if (draw[1] != main.sha256)
                        throw new InvalidDataException("Draw intent belongs to another revision.");
                    if (prepared == null && retryRoundId != draw[0])
                        throw new InvalidDataException("The last draw was interrupted before its winners were durably saved.");
                    if (prepared != null)
                    {
                        var preparedDraw = JsonUtility.FromJson<Snapshot>(prepared.payload);
                        if (preparedDraw.rounds.LastOrDefault()?.id != draw[0] ||
                            preparedDraw.rounds.Length != saved.rounds.Length + 1)
                            throw new InvalidDataException("Prepared draw does not match the recorded intent.");
                    }
                }
            }
            if (prepared != null)
            {
                var next = JsonUtility.FromJson<Snapshot>(prepared.payload);
                if (prepared.sha256 != main.sha256)
                {
                    if (prepared.parent != main.sha256)
                        throw new InvalidDataException("Prepared record does not belong to the current revision.");
                    ValidateAdvance(saved, next);
                    if (!legacy && !hasIntent && next.rounds.Length > saved.rounds.Length)
                        throw new InvalidDataException("The prepared draw has no matching intent.");
                    AtomicFile.Write(primary, JsonUtility.ToJson(prepared), previous);
                    main = Read(primary, eventId, out saved);
                    if (main.sha256 != prepared.sha256)
                        throw new InvalidDataException("Published record does not match the prepared record.");
                }
            }

            if (pinnedHead != main.sha256)
                AtomicFile.Write(head, main.sha256);
            if (legacy)
                AtomicFile.Write(marker, "v2:" + saved.sessionId);
            if (Exists(intent) && saved.rounds.LastOrDefault()?.id == File.ReadAllLines(intent)[0])
                File.Delete(intent);
            if (prepared != null)
                File.Delete(pending);
            snapshot = saved;
            current = main;
        }

        private static bool Exists(string path)
        {
            try
            {
                File.GetAttributes(path);
                return true;
            }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }

        private static void ValidateAdvance(Snapshot before, Snapshot after)
        {
            if (after.revision != before.revision + 1 || after.sessionId != before.sessionId ||
                after.createdUtc != before.createdUtc || after.title != before.title ||
                after.rosterSha256 != before.rosterSha256 ||
                after.rounds.Length < before.rounds.Length || after.confirmed < before.confirmed)
                throw new InvalidDataException("Invalid session transition.");

            // Compare the immutable snapshot and the prefix of already awarded rounds.
            var newRounds = after.rounds;
            int newRevision = after.revision, newConfirmed = after.confirmed;
            var newState = after.state;
            try
            {
                after.rounds = newRounds.Take(before.rounds.Length).ToArray();
                after.revision = before.revision;
                after.confirmed = before.confirmed;
                after.state = before.state;
                if (JsonUtility.ToJson(after) != JsonUtility.ToJson(before))
                    throw new InvalidDataException("An established roster, award or winner was changed.");
            }
            finally
            {
                after.rounds = newRounds;
                after.revision = newRevision;
                after.confirmed = newConfirmed;
                after.state = newState;
            }
        }

        private static Envelope Read(string path, string eventId, out Snapshot data)
        {
            var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path));
            if (envelope == null || string.IsNullOrEmpty(envelope.payload) ||
                envelope.sha256 != Digest(envelope.parent + "\n" + envelope.payload))
                throw new InvalidDataException("Session checksum mismatch.");
            data = JsonUtility.FromJson<Snapshot>(envelope.payload);
            Validate(data, eventId);
            return envelope;
        }

        private static Envelope Pack(Snapshot document, string parent)
        {
            var payload = JsonUtility.ToJson(document);
            return new Envelope { parent = parent, payload = payload, sha256 = Digest(parent + "\n" + payload) };
        }

        private static string Digest(string text)
        {
            using (var hash = SHA256.Create())
                return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }

        private static void Validate(Snapshot data, string eventId)
        {
            if (data == null || data.schemaVersion != 1 || data.mode != "production" || data.eventId != eventId ||
                !Guid.TryParseExact(data.sessionId, "N", out _) || !IsUtc(data.createdUtc) ||
                string.IsNullOrWhiteSpace(data.title) || string.IsNullOrWhiteSpace(data.rosterSha256) ||
                data.roster == null || data.roster.Length < ProductionRules.MinimumParticipants ||
                data.rounds == null || data.confirmed < 0 || data.confirmed > data.rounds.Length ||
                data.rounds.Length - data.confirmed > 1 || data.revision != data.rounds.Length + data.confirmed)
                throw new InvalidDataException("Invalid session snapshot.");
            ProductionRules.ValidateAwards(data.awards, false);
            if (data.rounds.Length > data.awards.Length || data.state !=
                (data.confirmed == data.awards.Length ? "completed" : data.confirmed < data.rounds.Length ? "saved" : "ready"))
                throw new InvalidDataException("Invalid session progress.");
            var candidates = new Dictionary<string, Person>(StringComparer.Ordinal);
            foreach (var person in data.roster)
            {
                if (person == null || string.IsNullOrWhiteSpace(person.id) || string.IsNullOrWhiteSpace(person.name) ||
                    candidates.ContainsKey(person.id))
                    throw new InvalidDataException("Invalid participant snapshot.");
                candidates.Add(person.id, person);
            }
            var roundIds = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < data.rounds.Length; index++)
            {
                var round = data.rounds[index];
                var award = data.awards[index];
                if (round == null || !Guid.TryParseExact(round.id, "N", out _) || !roundIds.Add(round.id) ||
                    round.records == null || round.records.Length != award.totalCount)
                    throw new InvalidDataException("Invalid round quota.");
                for (var i = 0; i < round.records.Length; i++)
                {
                    var record = round.records[i];
                    if (record == null || record.ParticipantId == null ||
                        !candidates.TryGetValue(record.ParticipantId, out var person) ||
                        record.RecordId != round.id + "-" + (i + 1).ToString(CultureInfo.InvariantCulture) ||
                        record.EventId != eventId || record.RoundId != round.id || record.AwardId != award.id ||
                        record.AwardName != award.name || record.PrizeName != award.prize ||
                        record.ParticipantName != person.name || (record.Department ?? "") != (person.department ?? "") ||
                        !IsUtc(record.DrawTime) || record.DrawTime != round.records[0].DrawTime)
                        throw new InvalidDataException("Invalid or duplicate winner.");
                    candidates.Remove(record.ParticipantId);
                }
            }
        }

        private static bool IsUtc(string time) => DateTimeOffset.TryParseExact(time, "O", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var value) && value.Offset == TimeSpan.Zero;

        public void Dispose() => lease.Dispose();
    }

    internal static class AtomicFile
    {
        internal static void Write(string path, string text, string backup = null)
        {
            var data = Encoding.UTF8.GetBytes(text);
            Write(path, stream => stream.Write(data, 0, data.Length), backup);
        }

        internal static void Write(string path, Action<Stream> write, string backup = null)
        {
            var temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(temp, path, backup);
            else
                File.Move(temp, path);
        }
    }
}
