using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    public sealed class WelcomeScreen : MonoBehaviour
    {
        [SerializeField] private TMP_Text annualTitle;
        [SerializeField] private TMP_Text lotteryTitle;
        [SerializeField] private TMP_Text company;
        [SerializeField] private TMP_Text mark;
        [SerializeField] private RawImage logo;
        [field: SerializeField] public Button Enter { get; private set; }

        public void Build(UiKit ui)
        {
            var logoFrame = Card(transform, "Logo", Area(906, 148, 108, 108), Insets);
            mark = ui.Label(logoFrame, "Placeholder", ScreenRect, "礼", 59, Gold);
            logo = ui.Picture(Place(logoFrame, "Logo Margin", Part(.10f, .10f, .80f, .80f)), "Artwork", ScreenRect);
            logo.gameObject.SetActive(false);
            company = ui.Label(transform, "Company", Area(610, 277, 700, 55), "", 28, Muted);
            Fill(transform, "Upper rule", Area(808, 343, 304, 2), Line);
            annualTitle = Gild(ui.Label(transform, "Annual Title", Area(180, 369, 1560, 194),
                "2027年会盛典", 135, Ivory), 6);
            lotteryTitle = ui.Label(transform, "Lottery Title", Area(260, 562, 1400, 110),
                "幸运大抽奖", 56, Gold, wrap: true);
            Enter = ui.Button(transform, "Welcome Start", Area(782, 730, 356, 90), "开始抽奖", true);
        }

        public void Show(AppSettings settings, string error, Texture artwork, bool resuming = false)
        {
            annualTitle.text = settings?.annualTitle ?? "暂时无法开始";
            lotteryTitle.text = error ?? settings?.lotteryTitle ?? "";
            if (settings != null && !settings.IsRehearsal && error == null)
            {
                lotteryTitle.text = resuming ? "正式模式 · 恢复已保存会话" : "正式模式 · 确认后锁定名单及奖项";
                Enter.GetComponentInChildren<TMP_Text>().text = resuming ? "恢复正式抽奖" : "确认正式抽奖";
            }
            company.text = settings?.companyName ?? "";
            mark.enabled = artwork == null;
            logo.gameObject.SetActive(artwork != null);
            Display(logo, artwork, 1);
            Enter.interactable = settings != null && error == null;
        }
    }
}
