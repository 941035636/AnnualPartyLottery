using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.Video;
using static AnnualPartyLottery.UiKit;

namespace AnnualPartyLottery
{
    // Both films are free of personal data. A stalled decoder must never
    // block the show clock, decide the draw or postpone the committed result.
    internal sealed class FirstPrizeFilm : MonoBehaviour
    {
        internal sealed class Layer
        {
            private readonly VideoPlayer player;
            private readonly RenderTexture texture;
            private readonly RawImage image;
            private bool requested, failed, hasFrame, stopped;

            internal Layer(RawImage output, string file, bool loop)
            {
                image = output;
                image.enabled = image.raycastTarget = false;
                texture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
                    { name = file, wrapMode = TextureWrapMode.Clamp };
                if (!texture.Create()) throw new System.InvalidOperationException("无法创建视频画面。");
                image.texture = texture;
                player = image.gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.renderMode = VideoRenderMode.RenderTexture;
                player.targetTexture = texture;
                player.isLooping = loop;
                player.source = VideoSource.Url;
                player.url = Path.Combine(Application.streamingAssetsPath, file).Replace('\\', '/');
                player.frameReady += OnFrame;
                player.errorReceived += OnError;
                player.waitForFirstFrame = true;
                player.Prepare();
            }

            internal bool Ready => !failed && player.isPrepared;
            internal bool Failed => failed;
            internal bool Visible => image.enabled;
            internal void PrepareAgain()
            {
                if (!stopped || failed) return;
                stopped = false;
                player.Prepare();
            }

            internal void Play()
            {
                if (requested || failed) return;
                requested = true;
                player.sendFrameReadyEvents = true;
                player.Play();
            }

            private void OnFrame(VideoPlayer source, long index)
            {
                hasFrame = true;
                source.sendFrameReadyEvents = false;
            }

            private void OnError(VideoPlayer source, string error)
            {
                failed = true;
                image.enabled = false;
                Debug.LogWarning("开奖背景播放失败，保留原有舞台。" + error);
            }

            internal void Display(float alpha)
            {
                image.enabled = requested && hasFrame && alpha > 0 && !failed;
                image.color = new Color(1, 1, 1, alpha);
            }

            internal void Hide()
            {
                image.enabled = false;
                if (!requested) return;
                requested = hasFrame = false;
                stopped = true;
                player.Stop();
            }

            internal void Release()
            {
                if (player != null)
                {
                    player.frameReady -= OnFrame;
                    player.errorReceived -= OnError;
                    player.Stop();
                    player.targetTexture = null;
                }
                texture.Release();
                Object.Destroy(texture);
            }
        }

        private Layer opening, sunrise;
        private float embroideryStart = -1;
        private FirstSilkWipe resultImage;
        private TMP_FontAsset font;
        private float startTime, unveilAt, duration;
        private bool showing, unveiling;
        private RawImage lakeStill;

        internal TMP_FontAsset PrepareTypography(LotteryConfiguration config)
        {
            var source = Resources.Load<Font>("NotoSerifCJKsc-SemiBold");
            if (source == null) return null;
            font = TMP_FontAsset.CreateFontAsset(source, 134, 12, GlyphRenderMode.SDFAA, 2048, 2048);
            if (font != null)
            {
                font.name = "First Prize Inscription";
                font.TryAddCharacters(config.Settings.annualTitle + "一等奖二等奖三等奖四等奖" +
                    AwardCeremonies.ForAward("third").Theme + "鎏金聚福" +
                    string.Concat(config.Participants.Select(person => person.Name)));
            }
            return font;
        }

        internal bool Gates { get; set; }
        internal bool River { get; set; }
        internal bool Plaques { get; set; }
        internal bool Available => (River && lakeStill != null && lakeStill.texture != null) || opening != null && sunrise != null &&
            (!Plaques || (!opening.Failed && !sunrise.Failed));

        internal void Prepare()
        {
            if (River && lakeStill == null)
            {
                lakeStill = Place(transform, "Lake safety plate", ScreenRect).gameObject.AddComponent<RawImage>();
                lakeStill.raycastTarget = false;
                lakeStill.texture = Resources.Load<Texture2D>("RiverStill");
                lakeStill.enabled = false;
            }
            var introFile = Plaques ? "PlaqueJourney.mp4" : River ? "RiverJourney.mp4" : Gates ? "FiveGates.mp4" : "FirstWeave.mp4";
            var loopFile = Plaques ? "PlaqueGlory.mp4" : River ? "RiverLanterns.mp4" : Gates ? "FiveBlessings.mp4" : "FirstSunrise.mp4";
            if (opening != null)
            {
                opening.PrepareAgain();
                sunrise?.PrepareAgain();
                return;
            }
            if (!File.Exists(Path.Combine(Application.streamingAssetsPath, introFile))
                || !File.Exists(Path.Combine(Application.streamingAssetsPath, loopFile))) return;
            var intro = Place(transform, "Embroidered Landscape", ScreenRect).gameObject.AddComponent<RawImage>();
            opening = new Layer(intro, introFile, false);
            if (River) lakeStill.transform.SetAsLastSibling();
            resultImage = Place(transform, "Sunrise", ScreenRect).gameObject.AddComponent<FirstSilkWipe>();
            sunrise = new Layer(resultImage, loopFile, true);
            if (River) resultImage.SetProgress(1);
        }

        internal bool Ready => opening != null && sunrise != null && opening.Ready && sunrise.Ready;

        internal bool Begin()
        {
            if (!Ready) return false;
            opening.Play();
            startTime = Time.unscaledTime;
            showing = true;
            return true;
        }

        // Decode the empty plate under the hero shot. It stays hidden until commit.
        internal void PrerollResult()
        {
            // PlaqueGlory starts with the first flip after the commit. Its
            // fourth second is phase-matched to the last frame of PlaqueJourney.
            if (!Plaques) sunrise?.Play();
        }

        internal void Unveil(float seconds)
        {
            if (River)
            {
                // Keep the final 44 frames of rising lanterns until ShowResult.
                // On recovery, start the lake directly without replaying the journey.
                sunrise?.Play();
                if (seconds > 0) return;
                showing = false;
                unveiling = true;
                opening?.Hide();
                return;
            }
            if (sunrise == null) return;
            sunrise.Play();
            if (Plaques && showing)
            {
                if (unveiling) return;
                unveiling = true;
                unveilAt = Time.unscaledTime;
                duration = AwardCeremonies.PlaqueRevealSeconds;
                return;
            }
            unveiling = true;
            duration = seconds;
            unveilAt = Time.unscaledTime;
        }

        internal void ShowResult()
        {
            Unveil(0);
            Update();
        }

        private void Update()
        {
            if (River && unveiling)
            {
                sunrise?.Display(1);
                if (lakeStill != null)
                    lakeStill.enabled = lakeStill.texture != null && (sunrise == null || !sunrise.Visible);
                return;
            }
            if (showing)
                opening.Display(Mathf.SmoothStep(0, 1, (Time.unscaledTime - startTime) / 1.4f));
            if (Plaques && embroideryStart >= 0)
            {
                float elapsed = Time.unscaledTime - embroideryStart;
                resultImage.SetEmbroideryInset(Mathf.SmoothStep(0, 30, elapsed / 1.15f));
                if (elapsed >= 1.15f) embroideryStart = -1;
            }
            if (!unveiling) return;
            var t = duration <= 0 ? 1 : Mathf.Clamp01((Time.unscaledTime - unveilAt) / duration);
            // Keep the original moving plaque faces under the live labels.
            // A restored draw has no opening in progress and skips the flips.
            if (Plaques && showing && t < 1 && !opening.Failed) return;
            resultImage.SetProgress(Gates || Plaques ? 1 : t);
            sunrise.Display(Gates ? Mathf.SmoothStep(0, 1, t) : 1);
            if (Plaques && !sunrise.Visible) return;
            if (t < 1) return;
            if (showing)
            {
                showing = false;
                opening.Hide();
            }
            if (Plaques && sunrise.Visible) embroideryStart = Time.unscaledTime;
            if (sunrise.Visible) unveiling = false;
        }

        internal void Hide()
        {
            embroideryStart = -1;
            if (Plaques && resultImage != null) resultImage.SetEmbroideryInset(0);
            showing = unveiling = false;
            if (lakeStill != null) lakeStill.enabled = false;
            opening?.Hide();
            sunrise?.Hide();
        }

        private void OnDestroy()
        {
            opening?.Release();
            sunrise?.Release();
            if (font != null)
            {
                foreach (var atlas in font.atlasTextures)
                    if (atlas != null) Destroy(atlas);
                Destroy(font.material);
                Destroy(font);
            }
        }
    }
}
