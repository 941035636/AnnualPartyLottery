using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // Only created when a production session needs confirmation or startup was blocked.
    internal sealed class EntryPrompt
    {
        internal CanvasGroup Panel { get; }
        internal Button Confirm { get; }
        private readonly TMP_Text title, detail;

        internal EntryPrompt(CanvasGroup panel, UiKit ui, bool resume)
        {
            Panel = panel;
            var box = Card(panel.transform, "Session", Area(460, 325, 1000, 430), Surface);
            title = Gild(ui.Label(box, "Title", Part(.08f, .10f, .84f, .21f),
                resume ? "恢复正式抽奖" : "正式抽奖确认", 54, Ivory));
            detail = ui.Label(box, "Detail", Part(.07f, .33f, .86f, .25f),
                resume ? "将继续上次保存的进度，已公布的结果保持不变。" :
                "确认后将锁定本场名单和奖项。", 32, Muted, wrap: true);
            Confirm = ui.Button(box, "Confirm Session", Part(.29f, .67f, .42f, .20f),
                resume ? "恢复正式抽奖" : "确认进入", true);
        }

        internal void Error(string reason)
        {
            title.text = "暂时无法开始";
            detail.text = string.IsNullOrWhiteSpace(reason) ? "请检查抽奖配置后重新启动。" : reason;
            Fit(detail.rectTransform, Part(.07f, .33f, .86f, .49f));
            Confirm.gameObject.SetActive(false);
        }
    }
}
