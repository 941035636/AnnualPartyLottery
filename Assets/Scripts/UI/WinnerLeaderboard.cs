using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // The films contain only the embroidery. All lettering comes from the saved session.
    internal sealed class WinnerLeaderboard
    {
        private const float HoldAt = 8.5f;
        private readonly UiKit ui;
        private readonly RectTransform stage;
        private readonly List<Inscription> entries = new List<Inscription>();
        private TMP_FontAsset display;
        private FirstPrizeFilm.Layer opening, hold;
        private bool running, settled, prepared;
        private int headingCount;
        private float start;
        public CanvasGroup Panel { get; }

        private sealed class Inscription
        {
            internal RectTransform Rect;
            internal CanvasGroup Fade;
            internal float At, Duration, Lift, Spread;

            internal void Pose(float t)
            {
                float k = Mathf.Clamp01((t - At) / Duration);
                float ease = (1 - k) * (1 - k) * (1 - k);
                Fade.alpha = Mathf.SmoothStep(0, 1, k * 1.4f);
                Rect.anchoredPosition = new Vector2(Spread, -Lift) * ease;
                Rect.localScale = Vector3.one * (1 - .08f * ease);
            }
        }

        internal WinnerLeaderboard(Transform parent, TMP_FontAsset font)
        {
            ui = new UiKit(font);
            stage = Place(parent, "Embroidered Scroll", ScreenRect);
            var root = Place(parent, "Winner Leaderboard", ScreenRect);
            Panel = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.SetActive(false);
        }

        internal void Configure(Transform dialog, AppSettings settings)
        {
            stage.SetSiblingIndex(dialog.GetSiblingIndex());
            Panel.transform.SetSiblingIndex(dialog.GetSiblingIndex());
            var company = (settings.companyName ?? "").Trim();
            var theme = settings.annualTitle.Trim();
            if (company.Length > 0 && !theme.Contains(company)) theme = company + theme;
            Heading("Annual Title", theme, 960, 55, 306, 36, 3.0f, 3);
            Heading("Title", "中奖总榜", 960, 137, 454, 98, 3.12f, 11);
            headingCount = entries.Count;
        }

        internal void Typography(TMP_FontAsset font)
        {
            display = font;
            foreach (var label in Panel.GetComponentsInChildren<TMP_Text>(true))
                Typeset(label);
        }

        internal void Prepare()
        {
            if (prepared)
            {
                opening?.PrepareAgain();
                hold?.PrepareAgain();
                return;
            }
            prepared = true;
            opening = Film("JinXiuOpen.mp4", false);
            hold = Film("JinXiuHold.mp4", true);
        }

        private FirstPrizeFilm.Layer Film(string file, bool loop)
        {
            if (!File.Exists(Path.Combine(Application.streamingAssetsPath, file))) return null;
            var image = Place(stage, file, ScreenRect).gameObject.AddComponent<RawImage>();
            return new FirstPrizeFilm.Layer(image, file, loop);
        }

        private RectTransform Group(string name, float x, float y, float width, float height,
            float at, float duration, float lift, float spread = 0)
        {
            var rect = Place(Panel.transform, name, Area(x - width / 2, y - height / 2, width, height));
            var fade = rect.gameObject.AddComponent<CanvasGroup>();
            fade.interactable = fade.blocksRaycasts = false;
            entries.Add(new Inscription { Rect = rect, Fade = fade, At = at, Duration = duration,
                Lift = lift, Spread = spread });
            return rect;
        }

        private void Typeset(TMP_Text label)
        {
            if (display != null && display.HasCharacters(label.text, out uint[] _, false, true))
            {
                label.font = display;
                label.fontStyle = FontStyles.Normal;
            }
            label.alignment = TextAlignmentOptions.MidlineGeoAligned;
            label.fontSizeMin = 12;
            label.overflowMode = TextOverflowModes.Overflow;
        }

        private void Heading(string role, string text, float x, float y, float width, int size, float at, int spacing)
        {
            var line = Group(role + " Entrance", x, y, width, size * 1.65f, at, .84f, 23);
            var label = Gild(ui.Label(line, role, ScreenRect, text, size, Ivory), spacing);
            Typeset(label);
        }

        private void Name(WinningRecord record, bool duplicate, float x, float y, float width,
            int size, float at, float spread, bool hero = false)
        {
            var cell = Group("Inscription", x, y, width, size * 1.57f, at, hero ? .97f : .6f,
                hero ? 42 : 21, spread);
            var name = ui.Label(cell, "Winner", duplicate ? Part(0, -.095f, 1, .94f) : ScreenRect,
                record.ParticipantName, size, new Color32(255, 241, 206, 255),
                wrap: record.ParticipantName.Length > (hero ? 8 : 6));
            Typeset(name);
            name.characterSpacing = record.ParticipantName.Length <= 2 ? 15 : 3;
            if (hero)
            {
                Gild(name, record.ParticipantName.Length <= 2 ? 20 : 9);
                name.colorGradient = new VertexGradient(new Color32(255,255,225,255),
                    new Color32(255,249,198,255), new Color32(255,195,85,255), new Color32(255,221,131,255));
            }
            if (duplicate)
            {
                var id = ui.Label(cell, "Identity", Part(0, .72f, 1, .42f), record.ParticipantId,
                    hero ? 28 : 21, Muted);
                Typeset(id);
            }
        }

        // Reserve more room for long names without breaking column alignment
        // between the two rows or moving the divider between awards.
        private static float[] ColumnWidths(WinningRecord[] people, int columns, float step, bool flexible)
        {
            var widths = Enumerable.Repeat(step, columns).ToArray();
            if (!flexible) return widths;
            for (int i = 0; i < people.Length; i++)
            {
                int extra = Mathf.Clamp(people[i].ParticipantName.Length - 3, 0, 4);
                int column = i % columns;
                widths[column] = Mathf.Max(widths[column], step * (1 + .16f * extra));
            }
            float scale = columns * step / widths.Sum();
            for (int i = 0; i < widths.Length; i++) widths[i] *= scale;
            return widths;
        }

        private void Populate(IReadOnlyList<WinningRecord> records, IReadOnlyCollection<string> duplicateNames)
        {
            foreach (var group in records.GroupBy(w => w.AwardId))
            {
                var people = group.ToArray();
                bool first = group.Key == "first", second = group.Key == "second", third = group.Key == "third";
                float x = first || second ? 960 : third ? 495 : 1335;
                int columns = first ? 1 : third ? 4 : 5;
                float step = first ? 566 : second ? 300 : 186;
                var widths = ColumnWidths(people, columns, step, !first && !second);
                float y = first ? 249 : second ? 463 : 674;
                float at = first ? 3.86f : second ? 4.82f : third ? 5.79f : 5.98f;
                Heading("Award", people[0].AwardName, x, y, 170, first ? 46 : 43, at, 10);
                for (int i = 0; i < people.Length; ++i)
                {
                    int row = i / columns;
                    int column = i % columns;
                    float offset = column - (columns - 1) * .5f;
                    float center = x - columns * step * .5f + widths.Take(column).Sum() + widths[column] * .5f;
                    float delay = second ? Mathf.Abs(offset) * .11f : row * .19f + i % columns * .042f;
                    Name(people[i], duplicateNames.Contains(people[i].ParticipantName),
                        center, first ? 343 : second ? 551 : 747 + row * 91,
                        widths[column] - 22, first ? 124 : second ? 64 : 48, at + .23f + delay,
                        second ? -55 * offset : 0, first);
                }
            }
        }

        internal bool Show(IReadOnlyList<WinningRecord> records, IReadOnlyCollection<string> duplicates, bool animate)
        {
            // Only the two permanent headings carry over to the next draw.
            for (int i = entries.Count - 1; i >= headingCount; --i)
            {
                Object.Destroy(entries[i].Rect.gameObject);
                entries.RemoveAt(i);
            }
            Populate(records, duplicates);
            running = true;
            settled = false;
            // Restoration skips the theatrical entrance. Never wait on a decoder to show results.
            bool play = animate && opening != null && opening.Ready;
            start = Time.unscaledTime - (play ? 0 : HoldAt);
            if (play) opening.Play();
            Tick();
            return play;
        }

        internal void Tick()
        {
            if (!running) return;
            float t = Time.unscaledTime - start;
            if (!settled)
            {
                foreach (var entry in entries) entry.Pose(t);
                settled = t >= 7.6f;
            }
            if (t < HoldAt)
            {
                opening?.Display(Mathf.SmoothStep(0, 1, t / .16f));
                return;
            }
            hold?.Play();
            hold?.Display(1);
            if (hold == null || hold.Failed || hold.Visible)
            {
                if (hold != null && hold.Visible) opening?.Hide();
                running = false;
            }
        }

        internal void Hide()
        {
            running = false;
            opening?.Hide();
            hold?.Hide();
        }

        internal void Release()
        {
            opening?.Release();
            hold?.Release();
        }
    }
}
