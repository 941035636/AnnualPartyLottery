using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace AnnualPartyLottery
{
    // This layer sits above the still artwork and below the welcome panel.
    [RequireComponent(typeof(RawImage))]
    internal sealed class WelcomeBackdropVideo : MonoBehaviour
    {
        private RawImage layer;
        private VideoPlayer player;
        private RenderTexture target;

        private void OnEnable()
        {
            layer = GetComponent<RawImage>();
            layer.raycastTarget = false;
            layer.enabled = false;
            var path = Path.Combine(Application.streamingAssetsPath, "WelcomeGoldenRam.mp4");
            if (!File.Exists(path))
                return;

            try
            {
                target = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
                {
                    name = "Welcome Film",
                    wrapMode = TextureWrapMode.Clamp
                };
                if (!target.Create())
                    throw new System.InvalidOperationException("无法创建视频画面。");

                player = gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.renderMode = VideoRenderMode.RenderTexture;
                player.targetTexture = target;
                player.isLooping = true;
                player.errorReceived += OnError;
                player.frameReady += OnFirstFrame;
                player.sendFrameReadyEvents = true;
                player.url = path.Replace('\\', '/');
                player.Play();
            }
            catch (System.Exception error)
            {
                OnError(player, error.Message);
            }
        }

        private void OnFirstFrame(VideoPlayer source, long index)
        {
            if (source != player || !isActiveAndEnabled) return;
            source.frameReady -= OnFirstFrame;
            source.sendFrameReadyEvents = false;
            // Preparing the decoder alone doesn't guarantee that a frame is visible.
            layer.texture = target;
            layer.enabled = true;
            layer.canvasRenderer.SetAlpha(0);
            layer.CrossFadeAlpha(1, .35f, true);
        }

        private void OnError(VideoPlayer source, string message)
        {
            if (source != player) return;
            Debug.LogWarning("首页背景视频不可用，已保留静态背景。" + message);
            Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            layer.enabled = false;
            layer.texture = null;
            if (player != null)
            {
                player.frameReady -= OnFirstFrame;
                player.errorReceived -= OnError;
                player.Stop();
                player.targetTexture = null;
                Destroy(player);
                player = null;
            }
            if (target != null)
            {
                target.Release();
                Destroy(target);
                target = null;
            }
        }
    }
}
