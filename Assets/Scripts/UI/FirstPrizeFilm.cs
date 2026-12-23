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
        private sealed class Layer
        {
            private readonly VideoPlayer player;
            private readonly RenderTexture texture;
            private readonly RawImage image;
            private bool requested, failed, hasFrame;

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
            internal bool Visible => image.enabled;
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
        private FirstSilkWipe resultImage;
        private TMP_FontAsset font;
        private float startTime, unveilAt, duration;
        private bool showing, unveiling;

        internal TMP_FontAsset PrepareTypography(LotteryConfiguration config)
        {
            var source = Resources.Load<Font>("NotoSerifCJKsc-SemiBold");
            if (source == null) return null;
            font = TMP_FontAsset.CreateFontAsset(source, 134, 12, GlyphRenderMode.SDFAA, 2048, 2048);
            if (font != null)
            {
                font.name = "First Prize Inscription";
                font.TryAddCharacters(config.Settings.annualTitle + "一等奖二等奖" +
                    string.Concat(config.Participants.Select(person => person.Name)));
            }
            return font;
        }

        internal bool Gates { get; set; }
        internal bool Available => opening != null && sunrise != null;

        internal void Prepare()
        {
            var introFile = Gates ? "FiveGates.mp4" : "FirstWeave.mp4";
            var loopFile = Gates ? "FiveBlessings.mp4" : "FirstSunrise.mp4";
            if (opening != null || !File.Exists(Path.Combine(Application.streamingAssetsPath, introFile))
                || !File.Exists(Path.Combine(Application.streamingAssetsPath, loopFile))) return;
            var intro = Place(transform, "Embroidered Landscape", ScreenRect).gameObject.AddComponent<RawImage>();
            opening = new Layer(intro, introFile, false);
            resultImage = Place(transform, "Sunrise", ScreenRect).gameObject.AddComponent<FirstSilkWipe>();
            sunrise = new Layer(resultImage, loopFile, true);
        }

        internal bool Begin()
        {
            if (opening == null || sunrise == null || !opening.Ready || !sunrise.Ready) return false;
            opening.Play();
            startTime = Time.unscaledTime;
            showing = true;
            return true;
        }

        // Decode the empty plate under the hero shot. It stays hidden until commit.
        internal void PrerollResult() => sunrise?.Play();

        internal void Unveil(float seconds)
        {
            if (sunrise == null) return;
            sunrise.Play();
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
            if (showing)
                opening.Display(Mathf.SmoothStep(0, 1, (Time.unscaledTime - startTime) / 1.4f));
            if (!unveiling) return;
            var t = duration <= 0 ? 1 : Mathf.Clamp01((Time.unscaledTime - unveilAt) / duration);
            // Both gate plates share the same axes and threshold. Settle into
            // the loop without sweeping across the five open doorways.
            resultImage.SetProgress(Gates ? 1 : t);
            sunrise.Display(Gates ? Mathf.SmoothStep(0, 1, t) : 1);
            if (t < 1) return;
            if (showing)
            {
                showing = false;
                opening.Hide();
            }
            if (sunrise.Visible) unveiling = false;
        }

        internal void Hide()
        {
            showing = unveiling = false;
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
