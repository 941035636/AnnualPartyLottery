using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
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
        private readonly AudioClip[] firstPrize = new AudioClip[3];
        private readonly AudioClip[] secondPrize = new AudioClip[3];
        private AudioClip riverJourney, riverFinale, plaqueJourney, plaqueFinale;
        private bool firstReady, secondReady, featuredPlaying, featuredRevealed;
        private float musicMix = 1;
        private bool scorePlaying;
        private ResourceRequest finaleScore, leaderboardSong, inkCue, starInkCue, riverScore, gatesScore;
        private AudioSource roundMusic;
        private Coroutine leaderboardPlayback;
        private InkTheme roundTheme;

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
                if (settings.musicVolume > 0 && (app.Production != null || settings.automaticCeremony))
                    leaderboardSong = Resources.LoadAsync<AudioClip>("QiZhiShangDeZhongGuo");
                StartCoroutine(Load(app, "Welcome", clip => { ambient = clip; if (current.clip == ambientDefault) PlayAmbient(); }));
                StartCoroutine(Load(app, "Rolling", clip => rolling = clip));
                PlayAmbient();
            }
            if (settings.soundEffect)
            {
                StartCoroutine(Load(app, "Winner", clip => win = clip));
                if (settings.effectVolume > 0 && (app.Production != null || settings.automaticCeremony))
                {
                    StartCoroutine(PrepareScore());
                    finaleScore = Resources.LoadAsync<AudioClip>("JinXiuFinale");
                    inkCue = Resources.LoadAsync<AudioClip>("GildedInk");
                    starInkCue = Resources.LoadAsync<AudioClip>("StarInk");
                    riverScore = Resources.LoadAsync<AudioClip>("XingHe-LiuGuang");
                    gatesScore = Resources.LoadAsync<AudioClip>("WuFu-JinQue");
                    StartCoroutine(PrepareFeatured(FirstPrizeScore.Render, firstPrize, FirstPrizeScore.Rate, "一等奖", "Three Suns"));
                    StartCoroutine(PrepareMaster(gatesScore, SecondPrizeScore.Render, secondPrize, SecondPrizeScore.Rate, "二等奖", "Five Gates"));
                    StartCoroutine(PrepareDuo("Plaque", "四等奖", (a, b) => { plaqueJourney = a; plaqueFinale = b; }));
                    StartCoroutine(PrepareDuo("StarRiver", "三等奖", (a, b) => { riverJourney = a; riverFinale = b; }));
                }
            }
        }

        public void PlayAmbient()
        {
            StopRoundMusic();
            featuredPlaying = false;
            PlayLoop(ambient);
        }
        public void PlayRolling() => PlayLoop(rolling);

        private bool PlayFeatured(string awardId, int cue)
        {
            bool plaques = awardId == "fourth";
            if ((plaques && plaqueJourney != null && plaqueFinale != null) ||
                (awardId == "third" && riverJourney != null && riverFinale != null))
            {
                // The second clip covers both the committed transition and the reveal.
                if (cue != 2 || !featuredPlaying)
                    effects.PlayOneShot(plaques ? (cue == 0 ? plaqueJourney : plaqueFinale) :
                        (cue == 0 ? riverJourney : riverFinale), settings.effectVolume);
                featuredPlaying = true;
                featuredRevealed = cue == 2;
                return true;
            }
            var clips = awardId == "first" && firstReady ? firstPrize :
                awardId == "second" && secondReady ? secondPrize : null;
            if (clips == null) return false;
            featuredPlaying = true;
            featuredRevealed = cue == 2;
            effects.PlayOneShot(clips[cue], settings.effectVolume);
            return true;
        }

        // Render legacy cues only if the full recording cannot load.
        private IEnumerator PrepareMaster(ResourceRequest request, Func<float[][]> fallback,
            AudioClip[] clips, int rate, string tier, string title)
        {
            yield return request;
            var clip = request.asset as AudioClip;
            while (clip != null && clip.loadState == AudioDataLoadState.Loading) yield return null;
            if (clip != null && clip.loadState == AudioDataLoadState.Loaded) yield break;

            Debug.LogWarning(tier + "完整配乐未就绪，使用原有配乐。");
            yield return PrepareFeatured(fallback, clips, rate, tier, title);
        }

        private bool HasRoundMusic(InkTheme theme) =>
            roundMusic != null && roundMusic.clip != null && roundTheme == theme;

        // A single master follows the names, film and winner animation without restarting.
        private bool StartRoundMusic(InkTheme theme, float offset)
        {
            var request = theme == InkTheme.Gates ? gatesScore : theme == InkTheme.River ? riverScore : null;
            if (request == null || !request.isDone || !settings.soundEffect) return false;
            var clip = request.asset as AudioClip;
            if (clip == null || clip.loadState != AudioDataLoadState.Loaded) return false;
            if (roundMusic == null) roundMusic = AddSource(false);
            effects.Stop();
            roundTheme = theme;
            roundMusic.clip = clip;
            roundMusic.volume = settings.effectVolume;
            // Advance by the queued mixer buffers,
            // capped below the opening hit even on high-latency output devices.
            AudioSettings.GetDSPBufferSize(out int frames, out int buffers);
            float latency = frames * Mathf.Max(0, buffers - 1) / (float)Mathf.Max(1, AudioSettings.outputSampleRate);
            roundMusic.time = offset + Mathf.Min(.1f, latency);
            roundMusic.Play();
            featuredPlaying = true;
            featuredRevealed = false;
            return true;
        }

        internal void LeaveRound()
        {
            if (!HasRoundMusic(InkTheme.River) || !roundMusic.isPlaying)
            {
                StopRoundMusic();
                return;
            }
            var tail = roundMusic;
            roundMusic = null;
            roundTheme = InkTheme.None;
            featuredPlaying = featuredRevealed = false;
            StartCoroutine(FadeRiver(tail));
        }

        private IEnumerator FadeRiver(AudioSource tail)
        {
            float gain = tail.volume;
            float start = Time.unscaledTime;
            while (tail.isPlaying && Time.unscaledTime - start < .85f)
            {
                tail.volume = Mathf.SmoothStep(gain, 0, (Time.unscaledTime - start) / .85f);
                yield return null;
            }
            tail.Stop();
            Destroy(tail);
        }

        internal void StopRoundMusic()
        {
            if (roundMusic == null || roundMusic.clip == null) return;
            roundMusic.Stop();
            roundMusic.clip = null;
            roundTheme = InkTheme.None;
            featuredPlaying = featuredRevealed = false;
        }

        internal void PlayInk(InkTheme theme)
        {
            if (StartRoundMusic(theme, 0)) return;
            var cue = theme == InkTheme.River ? starInkCue : theme == InkTheme.Plaques ? inkCue : null;
            if (cue == null || !cue.isDone || !settings.soundEffect) return;
            var silk = cue.asset as AudioClip;
            if (silk == null || silk.loadState != AudioDataLoadState.Loaded) return;
            featuredPlaying = true;
            featuredRevealed = false;
            effects.PlayOneShot(silk, settings.effectVolume);
        }

        internal void PlayFinale(bool playEntrance)
        {
            StopRoundMusic();
            effects.Stop();
            leaderboardPlayback = StartCoroutine(PlayLeaderboardSong(playEntrance));
        }

        internal void LeaveFinale()
        {
            if (leaderboardPlayback != null) StopCoroutine(leaderboardPlayback);
            leaderboardPlayback = null;
            effects.Stop();
            musicMix = 1;
            PlayAmbient();
        }

        private IEnumerator PlayLeaderboardSong(bool playEntrance)
        {
            // A restored leaderboard skips the entrance and goes straight to the loop.
            if (playEntrance && finaleScore != null)
            {
                if (!finaleScore.isDone) yield return finaleScore;
                var intro = finaleScore.asset as AudioClip;
                while (intro != null && intro.loadState == AudioDataLoadState.Loading) yield return null;
                if (intro != null && intro.loadState == AudioDataLoadState.Loaded)
                {
                    featuredPlaying = featuredRevealed = true;
                    musicMix = 0;
                    current.volume = previous.volume = 0;
                    effects.PlayOneShot(intro, settings.effectVolume);
                    // The opening film ends before the audio. Wait for the full cue.
                    while (effects.isPlaying) yield return null;
                }
            }

            if (leaderboardSong == null) yield break;
            if (!leaderboardSong.isDone) yield return leaderboardSong;
            var song = leaderboardSong.asset as AudioClip;
            while (song != null && song.loadState == AudioDataLoadState.Loading) yield return null;
            if (song == null || song.loadState != AudioDataLoadState.Loaded) yield break;

            // Use the background channel so the welcome track cannot return between loops.
            if (fade != null)
            {
                StopCoroutine(fade);
                fade = null;
            }
            previous.Stop();
            previous.clip = null;
            current.Stop();
            featuredPlaying = featuredRevealed = scorePlaying = false;
            musicMix = 1;
            current.clip = song;
            current.pitch = 1;
            current.volume = settings.musicVolume;
            current.loop = true;
            current.Play();
        }

        public void PlayGather(string awardId, bool afterInk = false)
        {
            var theme = GildedInk.ThemeFor(awardId);
            if (HasRoundMusic(theme)) return;
            // If the master loaded late or the ink prelude was skipped, enter at the film cut.
            if ((theme == InkTheme.Gates || (theme == InkTheme.River && !afterInk)) &&
                StartRoundMusic(theme, GildedInk.LeadFor(theme))) return;
            if (PlayFeatured(awardId, 0)) return;
            PlayCue(awardId, Cue.Gather);
        }

        public void PlayCharge(string awardId)
        {
            // The through-composed opening already includes the climb and the silent beat.
            if (featuredPlaying && awardId != "fourth-classic") return;
            PlayRolling();
            PlayCue(awardId, Cue.Charge);
        }

        public void PlayBurst(string awardId)
        {
            var theme = GildedInk.ThemeFor(awardId);
            if (HasRoundMusic(theme))
            {
                // Keep the river crescendo continuous even when the save takes extra frames.
                var timing = AwardCeremonies.ForAward(awardId);
                float at = GildedInk.LeadFor(theme) + timing.GatherSeconds +
                    timing.ChargeSeconds + timing.PeakSeconds + timing.FocusSeconds;
                if (theme != InkTheme.River && Mathf.Abs(roundMusic.time - at) > .1f) roundMusic.time = at;
                return;
            }
            PlayAmbient();
            if (PlayFeatured(awardId, 1)) return;
            PlayCue(awardId, Cue.Burst);
        }

        public void PlayReveal(string awardId)
        {
            if (!settings.soundEffect) return;
            if (HasRoundMusic(GildedInk.ThemeFor(awardId)))
            {
                featuredRevealed = true;
                return;
            }
            if (PlayFeatured(awardId, 2))
            {
                if (win != null && win != winDefault) effects.PlayOneShot(win, settings.effectVolume * .18f);
                return;
            }
            PlayCue(awardId, Cue.Reveal);
            if (win != null) effects.PlayOneShot(win, settings.effectVolume * .18f);
        }

        private IEnumerator PrepareDuo(string prefix, string tier, Action<AudioClip, AudioClip> bind)
        {
            var opening = Resources.LoadAsync<AudioClip>(prefix + "Journey");
            var arrival = Resources.LoadAsync<AudioClip>(prefix + "Finale");
            yield return opening;
            yield return arrival;
            var intro = opening.asset as AudioClip;
            var finale = arrival.asset as AudioClip;
            if (intro == null || finale == null)
            {
                Debug.LogWarning(tier + "配乐不可用，使用原有音效。");
                yield break;
            }
            while (intro.loadState == AudioDataLoadState.Loading || finale.loadState == AudioDataLoadState.Loading)
                yield return null;
            if (intro.loadState != AudioDataLoadState.Loaded || finale.loadState != AudioDataLoadState.Loaded)
            {
                Debug.LogWarning(tier + "配乐未就绪，使用原有音效。");
                yield break;
            }
            bind(intro, finale);
        }

        private IEnumerator PrepareFeatured(Func<float[][]> compose, AudioClip[] clips, int rate,
            string tier, string title)
        {
            // Unity objects stay on the main thread. A late or unavailable score falls
            // back to the regular cues without interrupting the host's draw.
            var render = Task.Run(compose);
            while (!render.IsCompleted) yield return null;
            if (render.IsFaulted || render.IsCanceled)
            {
                Debug.LogWarning(tier + "配乐未就绪，使用原有音效。" + render.Exception?.GetBaseException().Message);
                yield break;
            }
            for (int i = 0; i < clips.Length; i++)
            {
                yield return null;
                try
                {
                    var samples = render.Result[i];
                    var clip = clips[i] = AudioClip.Create(title + " " + i, samples.Length / 2, 2, rate, false);
                    if (clip == null || !clip.SetData(samples, 0))
                        throw new InvalidOperationException("无法载入音频采样。");
                }
                catch (Exception error)
                {
                    Debug.LogWarning(tier + "配乐不可用，使用原有音效。" + error.Message);
                    yield break;
                }
            }
            if (clips == firstPrize) firstReady = true;
            else secondReady = true;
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
            if (featuredPlaying && featuredRevealed && !effects.isPlaying &&
                (roundMusic == null || !roundMusic.isPlaying)) featuredPlaying = false;
            bool roundActive = roundMusic != null && roundMusic.isPlaying;
            musicMix = Mathf.MoveTowards(musicMix, featuredPlaying ? 0f : scorePlaying ? .43f : 1f,
                Time.unscaledDeltaTime * (roundActive ? (roundTheme == InkTheme.River ? .52f : 8f) : featuredPlaying ? 1.65f : scorePlaying ? 4f : 1.1f));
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
            foreach (var clip in firstPrize)
                if (clip != null) Destroy(clip);
            foreach (var clip in secondPrize)
                if (clip != null) Destroy(clip);
            if (ambient != ambientDefault) Destroy(ambient);
            if (rolling != rollingDefault) Destroy(rolling);
            if (win != winDefault) Destroy(win);
        }
    }
}
