using System;
using System.Collections.Generic;

namespace AnnualPartyLottery
{
    public sealed class Participant
    {
        public string Id { get; }
        public string Name { get; }
        public string Department { get; }

        public Participant(string id, string name, string department)
        {
            Id = id;
            Name = name;
            Department = department;
        }
    }

    [Serializable]
    public sealed class Award
    {
        public string id;
        public int order;
        public string name;
        public string prize;
        public int totalCount;
        public int drawCount;
        public string image;
    }

    [Serializable]
    public sealed class AppSettings
    {
        public string eventId;
        public string companyName = "";
        public string annualTitle;
        public string lotteryTitle;
        public string runMode = "rehearsal";
        public bool allowRepeatWinning;
        public bool automaticCeremony;
        public bool fullscreen = true;
        public int resolutionWidth = 1920;
        public int resolutionHeight = 1080;
        public bool backgroundMusic = true;
        public bool soundEffect = true;
        public float musicVolume = 0.6f;
        public float effectVolume = 0.8f;
        public float idleRotationSpeed = 8;
        public float lotteryRotationSpeed = 120;
        public float decelerationDuration = 2.5f;
        public int maxVisibleCards = 180;

        public bool IsRehearsal => runMode == "rehearsal";
    }

    [Serializable]
    public sealed class WinningRecord
    {
        public string RecordId;
        public string EventId;
        public string RoundId;
        public string AwardId;
        public string AwardName;
        public string PrizeName;
        public string ParticipantId;
        public string ParticipantName;
        public string Department;
        public string DrawTime;
    }

    public sealed class LotteryConfiguration
    {
        public AppSettings Settings { get; }
        public IReadOnlyList<Participant> Participants { get; }
        public IReadOnlyList<Award> Awards { get; }
        public string RosterDigest { get; }

        internal LotteryConfiguration(AppSettings settings, IReadOnlyList<Participant> participants,
            IReadOnlyList<Award> awards, string rosterDigest = null)
        {
            Settings = settings;
            Participants = participants;
            Awards = awards;
            RosterDigest = rosterDigest;
        }
    }
}
