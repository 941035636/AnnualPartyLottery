using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using Cue = AnnualPartyLottery.CeremonyScore.Cue;

namespace AnnualPartyLottery
{
    public sealed class GalaAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip ambientDefault, rollingDefault, winDefault;
        private AudioClip ambient, rolling, win;
        private AudioSource current, previous, effects;
        private Coroutine fade;
        private AppSettings settings;
        private readonly AudioClip[,] score = new AudioClip[4, 4];
        private float musicMix = 1;
        private bool scorePlaying;

        public void Bind(AudioClip welcome, AudioClip draw, AudioClip winner)
        {
            ambientDefault = welcome;
            rollingDefault = draw;
            winDefault = winner;
        }

        public void Initialize(AppManager app)
        {
            settings = app.Configuration.Settings;
            ambient = ambientDefault;
            rolling = rollingDefault;
            win = winDefault;
            current = AddSource(true);
            previous = AddSource(true);
            effects = AddSource(false);
            if (settings.backgroundMusic)
            {
                StartCoroutine(Load(app, "Welcome", clip => { ambient = clip; if (current.clip == ambientDefault) PlayAmbient(); }));
                StartCoroutine(Load(app, "Rolling", clip => rolling = clip));
                PlayAmbient();
            }
            if (settings.soundEffect)
            {
                StartCoroutine(Load(app, "Winner", clip => win = clip));
                if (settings.effectVolume > 0 && (app.Production != null || settings.automaticCeremony))
                    StartCoroutine(PrepareScore());
            }
        }

        public void PlayAmbient() => PlayLoop(ambient);
        public void PlayRolling() => PlayLoop(rolling);

        public void PlayGather(string awardId) => PlayCue(awardId, Cue.Gather);

        public void PlayCharge(string awardId)
        {
            PlayRolling();
            PlayCue(awardId, Cue.Charge);
        }

        public void PlayBurst(string awardId)
        {
            PlayAmbient();
            PlayCue(awardId, Cue.Burst);
        }

        public void PlayReveal(string awardId)
        {
            if (!settings.soundEffect) return;
            PlayCue(awardId, Cue.Reveal);
            if (win != null) effects.PlayOneShot(win, settings.effectVolume * .18f);
        }

        // Pre-render mono clips once across successive welcome frames. Reuse on every draw.
        private IEnumerator PrepareScore()
        {
            for (int tier = 0; tier < score.GetLength(0); tier++)
                for (int cue = 0; cue < score.GetLength(1); cue++)
                {
                    yield return null;
                    GetCue(tier, (Cue)cue);
                }
        }

        private AudioClip GetCue(int tier, Cue cue)
        {
            int index = (int)cue;
            if (score[tier, index] != null) return score[tier, index];
            var samples = CeremonyScore.Render(tier, cue);
            var clip = AudioClip.Create($"Gala {tier} {cue}", samples.Length, 1, CeremonyScore.Rate, false);
            if (clip != null && clip.SetData(samples, 0)) return score[tier, index] = clip;
            if (clip != null) Destroy(clip);
            return null;
        }

        private void PlayCue(string awardId, Cue cue)
        {
            if (!settings.soundEffect || settings.effectVolume <= 0) return;
            var clip = GetCue(CeremonyScore.Tier(awardId), cue);
            if (clip == null) return;
            effects.PlayOneShot(clip, settings.effectVolume);
            scorePlaying = true;
        }

        public void SetCharge(float lift, float gain)
        {
            if (current == null || current.clip == null)
                return;
            bool charging = current.clip == rolling;
            // Keep the accompaniment in tune under the scored drum rolls and bells.
            scorePlaying = scorePlaying && effects.isPlaying;
            musicMix = Mathf.MoveTowards(musicMix, scorePlaying ? .43f : 1f,
                Time.unscaledDeltaTime * (scorePlaying ? 4f : 1.1f));
            current.pitch = charging && !scorePlaying ? 1 + lift : 1;
            if (fade == null)
                current.volume = settings.musicVolume * musicMix * (charging ? gain : 1f);
        }

        public void PlayWinner()
        {
            if (settings.soundEffect && win != null)
            {
                effects.Stop();
                effects.PlayOneShot(win, settings.effectVolume);
            }
        }

        private AudioSource AddSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            return source;
        }

        private void PlayLoop(AudioClip clip)
        {
            if (!settings.backgroundMusic || clip == null || current.clip == clip)
                return;
            if (fade != null)
                StopCoroutine(fade);
            var output = previous;
            previous = current;
            current = output;
            current.Stop();
            current.clip = clip;
            current.pitch = 1;
            current.volume = 0;
            current.Play();
            fade = StartCoroutine(Crossfade());
        }

        private IEnumerator Crossfade()
        {
            var originalLevel = previous.volume;
            float elapsed = 0;
            while (elapsed < .42f)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / .42f);
                current.volume = progress * settings.musicVolume * musicMix;
                previous.volume = (1 - progress) * originalLevel;
                yield return null;
            }
            previous.Stop();
            previous.clip = null;
            fade = null;
        }

        private static IEnumerator Load(AppManager app, string filename, Action<AudioClip> loaded)
        {
            var path = app.Paths.Resource("Music/" + filename + ".wav");
            var type = AudioType.WAV;
            if (!File.Exists(path))
            {
                path = app.Paths.Resource("Music/" + filename + ".ogg");
                type = AudioType.OGGVORBIS;
            }
            if (!File.Exists(path))
                yield break;

            using (var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type))
            {
                yield return request.SendWebRequest();
                var clip = request.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(request) : null;
                if (clip == null)
                    app.Log.Write("warn", "audio.unavailable", "已使用内置音频");
                else
                {
                    loaded(clip);
                    app.Log.Write("info", "audio.replacement.loaded", filename);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var clip in score)
                if (clip != null) Destroy(clip);
            if (ambient != ambientDefault) Destroy(ambient);
            if (rolling != rollingDefault) Destroy(rolling);
            if (win != winDefault) Destroy(win);
        }
    }
}
