#if UNITY_EDITOR
using UnityEditor.Media;
using UnityEngine;

namespace AnnualPartyLottery.Tests
{
    [DefaultExecutionOrder(30000)]
    public sealed class OrbVideoCapture : MonoBehaviour
    {
        private const int Width = 1280, Height = 720, Rate = 30;
        private MediaEncoder encoder;
        private RenderTexture target;
        private Texture2D pixels;
        private Canvas canvas;
        private Camera screen, sphere;
        private float start;
        private int lastSlot = -1;
        public int CapturedFrames { get; private set; }
        public float RecordedSeconds { get; private set; }
        public bool Failed { get; private set; }

        public void Begin(string output)
        {
            screen = Camera.main;
            sphere = Camera.allCameras.Length > 1
                ? System.Array.Find(Camera.allCameras, camera => camera != screen && camera.targetTexture != null)
                : null;
            canvas = FindObjectOfType<Canvas>();
            target = new RenderTexture(Width, Height, 24);
            pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            encoder = new MediaEncoder(output, new VideoTrackAttributes
            {
                width = Width, height = Height, frameRate = new MediaRational(Rate, 1)
            });
            start = Time.realtimeSinceStartup;
        }

        private void LateUpdate()
        {
            if (encoder == null || Failed) return;
            int slot = Mathf.FloorToInt((Time.realtimeSinceStartup - start) * Rate);
            if (slot <= lastSlot) return;
            var prior = RenderTexture.active;
            try
            {
                if (sphere != null && sphere.enabled) sphere.Render();
                screen.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = screen;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                screen.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                Failed = !encoder.AddFrame(pixels, new MediaTime(slot, Rate, 1));
                if (!Failed) CapturedFrames++;
                lastSlot = slot;
            }
            finally
            {
                RenderTexture.active = prior;
                screen.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
        }

        public void Finish()
        {
            if (encoder == null) return;
            RecordedSeconds = lastSlot / (float)Rate;
            encoder.Dispose();
            encoder = null;
            target.Release();
            Destroy(target);
            Destroy(pixels);
        }

        private void OnDestroy() => Finish();
    }
}
#endif
