using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace AnnualPartyLottery.Tests
{
    internal sealed class OrbFrameProbe : IDisposable
    {
        private readonly RenderTexture target = new RenderTexture(1920, 1080, 24);
        private readonly Texture2D pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        private readonly Camera screen = Camera.main;
        private readonly Camera sphere = Array.Find(Camera.allCameras, camera => camera != Camera.main &&
            camera.targetTexture != null);
        private readonly Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
        private readonly StreamWriter report;

        public OrbFrameProbe(string path)
        {
            report = new StreamWriter(path);
            report.WriteLine("wall_seconds,render_readback_ms,particles,pulse");
            target.Create();
        }

        public void Sample(LotteryEnergyEffectController effect, SphereMotionFrame current)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var previous = RenderTexture.active;
            try
            {
                sphere.Render();
                screen.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = screen;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                screen.Render();
                RenderTexture.active = target;
                pixel.ReadPixels(new Rect(960, 540, 1, 1), 0, 0, false);
            }
            finally
            {
                RenderTexture.active = previous;
                screen.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            report.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:F6},{1:F3},{2},{3:F4}",
                Time.realtimeSinceStartup, watch.Elapsed.TotalMilliseconds, effect.LiveParticles, current.PulseStrength));
        }

        public void Dispose()
        {
            report.Dispose();
            target.Release();
            UnityEngine.Object.Destroy(target);
            UnityEngine.Object.Destroy(pixel);
        }
    }
}
