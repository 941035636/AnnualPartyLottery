using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    internal sealed class WinnerLeaderboard
    {
        private readonly UiKit ui;
        private readonly RectTransform grid;
        public CanvasGroup Panel { get; }

        internal WinnerLeaderboard(Transform parent, TMP_FontAsset font)
        {
            ui = new UiKit(font);
            var root = Place(parent, "Winner Leaderboard", ScreenRect);
            Panel = root.gameObject.AddComponent<CanvasGroup>();
            Gild(ui.Label(root, "Title", Area(305, 62, 1310, 126), "中奖总榜", 88, Ivory), 6);
            Fill(root, "Title rule", Area(808, 194, 304, 2), Line);
            grid = Place(root, "Award results", Area(104, 244, 1712, 713));
            root.gameObject.SetActive(false);
        }

        internal void Show(IReadOnlyList<WinningRecord> records, IReadOnlyCollection<string> duplicateNames)
        {
            bool populated = grid.childCount > 0;
            if (populated)
                return;
            var groups = records.GroupBy(record => record.AwardId).ToArray();
            float width = .236f;
            for (int index = 0; index < groups.Length; index++)
            {
                var winners = groups[index].ToArray();
                var panel = Card(grid, groups[index].Key, Part(index * .254f, 0, width, 1), Surface);
                Glow(panel, "Award light", Part(.02f, 0, .96f, .22f), new Color(.95f, .51f, .23f, .39f));
                Gild(ui.Label(panel, "Award", Part(.05f, .024f, .9f, .10f), winners[0].AwardName, 50, Ivory), 3);
                Fill(panel, "Award rule", Part(.12f, .146f, .76f, .002f), Line);
                for (int row = 0; row < winners.Length; row++)
                {
                    var winner = winners[row];
                    float top = .177f + row * .075f;
                    var label = duplicateNames.Contains(winner.ParticipantName) ?
                        winner.ParticipantName + "  ·  " + winner.ParticipantId : winner.ParticipantName;
                    ui.Label(panel, "Winner", Part(.07f, top, .86f, .071f), label, 35, Ivory, wrap: false);
                }
            }
        }
    }
}
