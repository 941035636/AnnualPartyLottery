using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AnnualPartyLottery
{
    public sealed class NameSphere : MonoBehaviour
    {
        private const int FlightCapacity = 6;
        public const int MaxStageCards = 106;
        private const int RenderLayer = 30;
        private const float Radius = 2.3f;
        private const float GoldenAngle = Mathf.PI * (3 - 2.23606798f);
        [SerializeField] private Camera viewCamera;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Shader goldShader, outputShader;
        [SerializeField] private LotteryEnergyEffectController energy;
        private readonly List<NameCard> cards = new List<NameCard>();
        private readonly NameCard[] flights = new NameCard[FlightCapacity];
        private readonly Vector3[] origins = new Vector3[FlightCapacity];
        private readonly Vector3[] destinations = new Vector3[FlightCapacity];
        private readonly List<string> revealedIds = new List<string>();
        private IReadOnlyList<Participant> candidates = Array.Empty<Participant>();
        private Transform field;
        private RenderTexture texture;
        private Mesh quad;
        private Material plates, sparks, orbitMaterial, composite, afterimages;
        private SphereMotionTrail motionTrail;
        private ParticleSystem dust, burstLeft, burstRight;
        private AppSettings settings;
        private float mapAt;
        private SphereMotion motion;
        private int offset, displayCount;
        private bool rolling, stageVisible, highlighting;
        private readonly List<GalaRing> ambientRings = new List<GalaRing>();
        private Vector3[] positions = Array.Empty<Vector3>();
        private NameStarfield starfield;
        private IdleStarlight starlight;
        private PrizeStage ceremony;
        private Vector3 idleCamera;
        private ParticleSystem starDust;
        private Matrix4x4 cameraToField;
        private Vector2 frustum;
        private Shuttle[] shuttles;
        private readonly Vector3[] threadPath = new Vector3[15];
        private float weaveStart;
        private GildedInk ink, plaqueInk, riverInk, gateInk, firstInk;
        private bool writing;
        internal bool InkReady => ink != null && ink.Ready;

        internal void PrepareInk(InkTheme theme)
        {
            bool river = theme == InkTheme.River, gates = theme == InkTheme.Gates;
            bool first = theme == InkTheme.First;
            ink = first ? firstInk : gates ? gateInk : river ? riverInk : plaqueInk;
            if (starfield == null) return;
            if (ink == null)
            {
                var shader = Resources.Load<Shader>(first ? "FirstInk" : gates ? "GateInk" : river ? "StarInkRiver" : "GildedInkWeave");
                var strokes = Resources.Load<TextAsset>(first ? "FirstBrush" : gates ? "GateBrush" : river ? "RiverBrush" : "FourthBrush");
                if (shader == null || !shader.isSupported || strokes == null) return;
                ink = new GildedInk(field, RenderLayer, font, shader, strokes, theme);
                if (first) firstInk = ink;
                else if (gates) gateInk = ink;
                else if (river) riverInk = ink;
                else plaqueInk = ink;
            }
            ink.Prepare(candidates);
        }

        public bool FirstWeave { get; set; }
        public IReadOnlyList<string> RevealedIds => revealedIds.AsReadOnly();
        public int VisibleCardCount => displayCount;
        public IReadOnlyList<string> GetDisplayedParticipantIds()
        {
            var ids = new string[displayCount];
            for (int index = 0; index < ids.Length; index++)
                ids[index] = cards[index].ParticipantId;
            return Array.AsReadOnly(ids);
        }
        public LotteryEnergyEffectController Effects => energy;
        public SphereMotionFrame Motion => motion != null ? motion.Frame : default;
        public event Action<SphereMotionEvent, SphereMotionFrame> MotionMilestone;

        public void Bind(Camera camera, TMP_FontAsset typeface, Shader shader, Shader compositor)
        {
            viewCamera = camera;
            font = typeface;
            goldShader = shader;
            outputShader = compositor;
        }

        public void BindEnergy(LotteryEnergyEffectController effect) => energy = effect;

        public void Initialize(AppSettings configuration, RawImage stage, RawImage celebration, bool fullscreenNames = false)
        {
            settings = configuration;
            motion = new SphereMotion(energy != null ? energy.Profile : null,
                settings.idleRotationSpeed, settings.lotteryRotationSpeed);
            motion.Milestone += (name, frame) => MotionMilestone?.Invoke(name, frame);
            field = new GameObject("Billboard Pool").transform;
            field.SetParent(transform, false);
            viewCamera.cullingMask = 1 << RenderLayer;
            bool hdr = energy != null && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            if (fullscreenNames)
            {
                starfield = new NameStarfield();
                // Keep the formed orb clear of the header even with full-screen stage compositing.
                viewCamera.fieldOfView = 39f;
                // The deepest stars travel beyond the original orb camera's 30-unit limit.
                viewCamera.farClipPlane = 60f;
                viewCamera.transform.localPosition += Vector3.up * .26f;
                idleCamera = viewCamera.transform.localPosition;
            }
            texture = new RenderTexture(fullscreenNames ? 1920 : 1152, fullscreenNames ? 1080 : 768,
                24, hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32)
                { name = "Lottery Stage Output", wrapMode = TextureWrapMode.Clamp };
            texture.Create();
            viewCamera.targetTexture = texture;
            stage.texture = texture;
            stage.enabled = true;
            celebration.texture = texture;
            celebration.enabled = true;
            composite = new Material(outputShader);
            stage.material = composite;
            celebration.material = composite;
            plates = new Material(goldShader);
            sparks = new Material(goldShader);
            sparks.SetFloat("_Particle", 1);
            quad = CreateQuad();
            dust = CreateParticles("Gold Orbit", false);
            if (starfield != null)
            {
                starDust = CreateStarDust();
                starlight = new IdleStarlight(field, sparks, RenderLayer);
                ceremony = new PrizeStage(field, goldShader, composite, RenderLayer);
            }
            burstLeft = MakeCelebrationSide(-1);
            burstRight = MakeCelebrationSide(1);
            orbitMaterial = new Material(goldShader);
            orbitMaterial.SetFloat("_Particle", 2);
            if (energy != null)
            {
                afterimages = new Material(goldShader);
                afterimages.SetFloat("_Particle", 3);
                motionTrail = new SphereMotionTrail(field, afterimages, RenderLayer);
                energy.Initialize(composite, motion);
            }
            MakeOrbit("Rising Gold Orbit", 2.63f, new Vector3(68, 14, -27), .93f);
            MakeOrbit("Crossing Gold Orbit", 2.49f, new Vector3(51, -25, 34), .55f);
            for (int i = 0; i < flights.Length; i++)
            {
                flights[i] = new NameCard(transform, font, plates, quad, RenderLayer);
                flights[i].Active(false);
            }
        }

        public void SetCandidates(IReadOnlyList<Participant> people)
        {
            candidates = people;
            offset = 0;
            var count = starfield != null ? people.Count :
                Mathf.Min(Mathf.Clamp(settings.maxVisibleCards, 1, MaxStageCards), people.Count);
            if (starfield != null)
            {
                cameraToField = field.worldToLocalMatrix * viewCamera.transform.localToWorldMatrix;
                float halfHeight = Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad / 2);
                frustum = new Vector2(halfHeight * texture.width / texture.height, halfHeight);
                starlight.Reset(cameraToField, 540f / halfHeight, count);
                var emission = starDust.emission;
                emission.rateOverTime = Mathf.Lerp(24f, 15f, Mathf.InverseLerp(100, 1000, count));
                starDust.Simulate(7, false, true);
                starDust.Play(false);
            }
            while (cards.Count < count)
                cards.Add(new NameCard(field, font, plates, quad, RenderLayer, withPlate: starfield == null));
            if (positions.Length != count)
            {
                positions = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    var y = 1f - 2f * (i + .5f) / count;
                    var radius = Mathf.Sqrt(1 - y * y);
                    var theta = i * GoldenAngle;
                    positions[i] = Radius * new Vector3(Mathf.Cos(theta) * radius, y, Mathf.Sin(theta) * radius);
                }
            }
            displayCount = count;
            for (var i = 0; i < cards.Count; i++)
                cards[i].Active(i < displayCount);
            for (var i = 0; i < displayCount; i++)
                cards[i].SetPerson(candidates[i]);
            starfield?.Reset(cards, count, frustum, cameraToField);
        }

        public void ShowStage(bool visible)
        {
            if (ceremony != null)
            {
                ceremony.Reset();
                viewCamera.transform.localPosition = idleCamera;
            }
            stageVisible = visible;
            viewCamera.enabled = visible;
            if (!visible)
            {
                FirstWeave = false;
                writing = false;
                ink?.Clear();
                energy?.ResetStage();
                dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                burstLeft.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                burstRight.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (starDust != null)
                    starDust.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }
            field.gameObject.SetActive(true);
            highlighting = false;
            SetRolling(false);
            if (!dust.isPlaying)
                dust.Play();
        }

        internal void BeginCeremony(IAwardCeremony cue, bool withInk = false)
        {
            writing = withInk && FirstWeave && InkReady;
            if (writing)
            {
                ceremony.Reset();
                weaveStart = Time.unscaledTime;
                starfield.BeginGather(cue.GatherSeconds + ink.Lead, 0);
                ink.Begin(cards, candidates, starfield, frustum.y / 540f);
            }
            else if (FirstWeave)
            {
                ceremony.Reset();
                BeginWeave(cue.GatherSeconds, cue.Shape);
            }
            else
            {
                ceremony.Start(cue);
                starfield.BeginGather(cue.GatherSeconds, cue.Shape == PrizeShape.Vortex ? 5.5f :
                    cue.Shape == PrizeShape.Galaxy ? 3.6f : cue.Shape == PrizeShape.Sphere ? 1.52f : .94f);
            }
            if (starDust != null)
                starDust.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        // Project each idle lane onto the moving silk. The head and all the tail
        // samples use the same curve, including the motion after landing.
        private struct Shuttle
        {
            public Vector2 Origin, Drift, Bend;
            public float Depth, LandingX, Arrival, Handover, Trail;
            public PrizeShape Shape;

            public Vector2 Sample(float seconds)
            {
                float t = Mathf.Max(0, seconds);
                float travel = Mathf.SmoothStep(0, 1, t / Arrival);
                float coast = Mathf.Min(.54f, t);
                var launch = Origin + Drift * (coast * (1 - coast / 1.08f));
                float x = LandingX + 105 * (t - 3.17f) * Mathf.SmoothStep(0, 1, t / 2.25f);
                // FirstWeave's moving gold thread, relative to the camera centre.
                float y = -75 - 65 * Mathf.Sin((960 + x) / 248 + .6f * t);
                if (Shape == PrizeShape.Sphere)
                {
                    // Upper embroidered hem in Studio/Plaques/satin.vert. The
                    // screen-space y axis here points up instead of down.
                    x = LandingX + 89 * (t - 2.42f);
                    float phase = x / 307 - .96f * t;
                    float growth = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.45f, 3.34f, t));
                    float halfWidth = (4 + 126 * growth) * (.89f + .15f * Mathf.Cos(1.6f * phase + .2f * t));
                    y = -60 - 144 * Mathf.Sin(phase) + .14f * x + .97f * halfWidth;
                }
                else if (Shape == PrizeShape.Galaxy)
                {
                    // Same first bend and pinhole camera as Studio/River/journey.glsl.
                    float distance = LandingX + (t - 2.54f) * .94f;
                    float lateral = 4.5f - 8.5f * Mathf.Cos((distance - 5) * Mathf.PI / 10);
                    float scale = 1150f / (distance * Mathf.Cos(.29f) + 3.4f * Mathf.Sin(.29f));
                    x = lateral * scale;
                    y = (distance * Mathf.Sin(.29f) - 3.4f * Mathf.Cos(.29f)) * scale;
                }
                var path = Vector2.Lerp(launch, new Vector2(x, y), travel);
                return path + Bend * (4 * travel * (1 - travel));
            }
        }

        private void BeginWeave(float seconds, PrizeShape shape)
        {
            // Assign each name a landing spot in its current left-to-right order.
            // Only the visual index is sorted. The roster and transforms stay intact.
            weaveStart = Time.unscaledTime;
            starfield.BeginGather(seconds, 0);
            shuttles = new Shuttle[displayCount];
            var order = new int[displayCount];
            var screenX = new float[displayCount];
            for (int i = 0; i < displayCount; i++)
            {
                ref Shuttle yarn = ref shuttles[i];
                starfield.ThreadOrigin(i, out yarn.Origin, out yarn.Drift, out yarn.Depth);
                screenX[i] = yarn.Origin.x;
                order[i] = i;
            }
            Array.Sort(screenX, order);
            for (int k = 0; k < displayCount; k++)
            {
                float u = (k + .5f + .2f * Mathf.Sin(k * GoldenAngle)) / displayCount;
                ref Shuttle yarn = ref shuttles[order[k]];
                float phase = (k + 1) * GoldenAngle;
                float variation = .5f + .5f * Mathf.Sin(phase);
                yarn.LandingX = Mathf.Lerp(-805, 812, u);
                yarn.Bend = new Vector2(34 * Mathf.Cos(phase) + yarn.Origin.y * .084f, 47 * Mathf.Sin(phase * 1.37f));
                yarn.Arrival = 2.22f + .96f * u + .31f * variation;
                yarn.Trail = .42f + .26f * Mathf.Repeat(k * .618034f, 1);
                yarn.Handover = 3.29f + .63f * u + .065f * variation;
                yarn.Shape = shape;
                if (shape == PrizeShape.Sphere)
                {
                    yarn.Arrival = 1.48f + .91f * u + .21f * variation;
                    yarn.Handover = yarn.Arrival + .53f;
                    yarn.Bend = new Vector2(69 * Mathf.Cos(phase), 111 * Mathf.Sin(phase * 1.37f));
                }
                else if (shape == PrizeShape.Galaxy)
                {
                    yarn.LandingX = Mathf.Lerp(5.33f, 11.9f, u);
                    yarn.Arrival = 1.87f + .68f * u + .19f * variation;
                    yarn.Handover = 2.6f + .53f * u + .08f * variation;
                    yarn.Bend.y += 58 * Mathf.Cos(phase * .71f);
                }
            }
        }

        private void DrawWeave()
        {
            starfield.Advance(Time.unscaledDeltaTime);
            starlight.Draw(Time.unscaledDeltaTime, starfield);
            float t = Time.unscaledTime - weaveStart;
            float pixel = frustum.y / 540f;
            ceremony.BeginThreads();
            for (int i = 0; i < displayCount; i++)
            {
                ref Shuttle yarn = ref shuttles[i];
                float travel = Mathf.SmoothStep(0, 1, t / yarn.Arrival);
                float depth = yarn.Depth * (1 - .09f * Mathf.Sin(travel * Mathf.PI));
                float unit = pixel * depth;
                float fold = Mathf.SmoothStep(0, 1, (t - yarn.Arrival + .82f) / .76f);
                float transfer = Mathf.SmoothStep(1, 0, (t - yarn.Handover + .55f) / .55f);
                var head = yarn.Sample(t);
                threadPath[0] = cameraToField.MultiplyPoint3x4(new Vector3(head.x * unit, head.y * unit, depth));
                float width = starfield.ThreadInk(cards[i], i, threadPath[0], travel, fold) / depth;
                if (transfer <= 0 || travel < .06f) continue;
                for (int j = 1; j < threadPath.Length; j++)
                {
                    var p = yarn.Sample(t - yarn.Trail * j / (threadPath.Length - 1));
                    threadPath[j] = cameraToField.MultiplyPoint3x4(new Vector3(p.x * unit, p.y * unit, depth));
                }
                ceremony.DrawThread(threadPath, unit, width, travel, fold, transfer);
            }
            ceremony.EndThreads();
        }

        internal void PauseCeremony()
        {
            rolling = false;
            ceremony.Pause();
            energy?.ResetStage();
        }

        public void SetRolling(bool value, float chargeSeconds = 0)
        {
            rolling = value;
            var emission = dust.emission;
            emission.rateOverTime = value ? 42 : 14;
            if (value)
            {
                revealedIds.Clear();
                motion.StartCharge(chargeSeconds);
            }
            else
                motion.Idle();
            if (energy != null)
            {
                if (value && (ceremony == null || !ceremony.Active || ceremony.IsSphere)) energy.StartCharge();
                else energy.ResetStage();
            }
        }

        private void LateUpdate()
        {
            if (!stageVisible || !field.gameObject.activeSelf)
                return;
            motion.Advance(Time.unscaledDeltaTime);
            if (writing)
            {
                starfield.Advance(Time.unscaledDeltaTime);
                starlight.Draw(Time.unscaledDeltaTime, starfield);
                ink.Draw(Time.unscaledTime - weaveStart, frustum.y / 540f, cameraToField, ceremony);
                return;
            }
            if (FirstWeave && shuttles != null)
            {
                DrawWeave();
                return;
            }
            if (ceremony != null && ceremony.Active)
            {
                starfield.Advance(Time.unscaledDeltaTime);
                starlight.Draw(Time.unscaledDeltaTime, starfield);
                viewCamera.transform.localPosition = idleCamera + Vector3.up * (.38f * starfield.GatherProgress);
                ceremony.Draw(motion.Frame, starfield, positions, cards, cameraToField, motionTrail, energy);
                return;
            }
            energy?.Tick();
            var sample = motion.Frame;
            var spin = sample.Orientation;
            var releaseMask = sample.Phase == EnergyVisualState.EnergyRelease && energy != null
                ? 1 - Mathf.InverseLerp(0, .36f, sample.ReleaseProgress) : 1;
            var textOpacity = (energy != null ? energy.TextOpacity : 1) * releaseMask;
            var cardOpacity = (energy != null ? energy.CardOpacity : 1) * releaseMask;
            starfield?.Advance(Time.unscaledDeltaTime);
            starlight?.Draw(Time.unscaledDeltaTime, starfield);
            bool showingStarfield = starfield != null && !starfield.HasGathered;
            bool showRings = starfield == null || (!showingStarfield && sample.ChargeProgress > .35f);
            foreach (var ring in ambientRings)
                if (ring.gameObject.activeSelf != showRings)
                    ring.gameObject.SetActive(showRings);
            if (!showingStarfield)
            {
                foreach (var ring in ambientRings)
                    ring.SetPose(spin, 1);
                float trailMask = starfield == null ? releaseMask :
                    releaseMask * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, .63f, sample.ChargeProgress));
                motionTrail?.Draw(positions, sample, trailMask);
            }
            for (var i = 0; i < displayCount; i++)
            {
                var point = spin * positions[i];
                var near = Mathf.InverseLerp(Radius, -Radius, point.z);
                var front = Mathf.Pow(Mathf.InverseLerp(.09f, .94f, near), 2.7f);
                var opacity = front * (highlighting ? .15f : 1);
                float scale = Mathf.Lerp(.27f, .78f, Mathf.Pow(near, 1.55f));
                if (showingStarfield)
                    starfield.Pose(cards[i], i, cameraToField, point, scale, opacity);
                else
                {
                    if (starfield != null && textOpacity > .01f)
                        opacity *= starfield.FieldClearance(point);
                    cards[i].Pose(point, scale, opacity, false, textOpacity, cardOpacity, sample.EnergyLevel);
                }
            }
            if (showingStarfield)
                motionTrail?.DrawGather(starfield, positions, spin);
            if (rolling && textOpacity > .09f && candidates.Count > displayCount && Time.unscaledTime >= mapAt)
            {
                mapAt = Time.unscaledTime + .11f;
                offset = (offset + 7) % candidates.Count;
                for (var i = 0; i < displayCount; i++)
                    cards[i].SetPerson(candidates[(offset + i) % candidates.Count]);
            }
        }

        public IEnumerator Reveal(LotteryRoundResult result)
        {
            rolling = false;
            var emission = dust.emission;
            emission.rateOverTime = 14;
            var duration = energy != null ? energy.ReleaseSeconds : settings.decelerationDuration;
            var lead = energy != null ? .45f : 1 - Mathf.Min(.72f, duration) / Mathf.Max(.19f, duration);
            motion.BeginRelease(duration);
            energy?.BeginRelease();
            while (motion.Frame.ReleaseProgress < lead)
                yield return null;
            highlighting = true;

            revealedIds.Clear();
            // The 3D lead-in previews the first cards. The full round enters the results grid next.
            yield return FlyBatch(result.Winners, Mathf.Min(FlightCapacity, result.Winners.Count),
                Mathf.Max(.19f, duration * (1 - lead)));
        }

        public IEnumerator ReleaseCeremony(float seconds)
        {
            rolling = false;
            motion.BeginRelease(seconds);
            ceremony.Release();
            if (ceremony.IsSphere) energy?.BeginRelease();
            yield return new WaitForSecondsRealtime(seconds);
        }

        private IEnumerator FlyBatch(IReadOnlyList<Participant> winners, int count, float duration)
        {
            for (var i = count; i < flights.Length; i++)
                flights[i].Active(false);
            for (var i = 0; i < count; i++)
            {
                var winner = winners[i];
                float spread = energy != null ? .30f : 1.8f;
                var origin = new Vector3(Mathf.Sin(i * 1.4f) * spread, Mathf.Cos(i * 1.4f) * spread, -1.6f);
                for (var j = 0; energy == null && j < displayCount; j++)
                    if (cards[j].ParticipantId == winner.Id)
                    {
                        origin = cards[j].Position;
                        break;
                    }
                revealedIds.Add(winner.Id);
                var column = i % Mathf.Min(count, 3);
                var rowCount = Mathf.Min(3, count - i / 3 * 3);
                origins[i] = origin;
                destinations[i] = new Vector3((column - (rowCount - 1) * .5f) * 1.59f,
                    count > 3 ? .61f - (i / 3) * .83f : .2f, -3.9f);
                flights[i].SetPerson(winner);
                flights[i].Pose(origin, .28f, 0, true);
                flights[i].Active(true);
            }

            float flight = 0;
            while (flight < duration)
            {
                flight += Time.unscaledDeltaTime;
                var fraction = Mathf.Clamp01(flight / duration);
                float progress = Mathf.SmoothStep(0, 1, fraction / .79f);
                for (var i = 0; i < count; i++)
                {
                    var position = Vector3.Lerp(origins[i], destinations[i], progress);
                    position.y += .34f * Mathf.Sin(Mathf.PI * progress);
                    float appearance = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f + i * .027f, .35f + i * .027f, fraction));
                    flights[i].Pose(position, Mathf.Lerp(.28f, 1.20f, progress), appearance, true);
                }
                yield return null;
            }
        }

        public void Celebrate(bool finale = false)
        {
            ceremony?.Reset();
            motion.Winner();
            energy?.Winner();
            field.gameObject.SetActive(false);
            foreach (var card in flights)
                card.Active(false);
            var emission = dust.emission;
            emission.rateOverTime = 7;
            Fire(burstLeft);
            Fire(burstRight);
            if (starDust != null)
            {
                var stars = starDust.emission;
                stars.rateOverTime = finale ? 18 : 8;
                starDust.Play(false);
                if (finale) StartCoroutine(FinaleShowers());
            }
        }

        private IEnumerator FinaleShowers()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSecondsRealtime(.68f);
                if (!stageVisible || field.gameObject.activeSelf) yield break;
                (i == 1 ? burstLeft : burstRight).Emit(46);
                if (i == 2) burstLeft.Emit(46);
            }
        }

        private static void Fire(ParticleSystem source)
        {
            source.Clear();
            source.Play();
            source.Emit(84);
        }

        private ParticleSystem MakeCelebrationSide(int side)
        {
            var burst = CreateParticles(side < 0 ? "Left Gold Fountain" : "Right Gold Fountain", true);
            burst.transform.localPosition = new Vector3(side * 3.75f, -1.93f, .32f);
            burst.transform.localRotation = Quaternion.LookRotation(new Vector3(-side * .70f, 1, -.16f));
            var shape = burst.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25;
            shape.radius = .14f;
            return burst;
        }

        private void MakeOrbit(string label, float radius, Vector3 tilt, float strength)
        {
            var orbital = new GameObject(label) { layer = RenderLayer };
            orbital.transform.SetParent(field, false);
            var ring = orbital.AddComponent<GalaRing>();
            ring.Initialize(orbitMaterial, radius, tilt, strength);
            ambientRings.Add(ring);
        }

        private ParticleSystem CreateParticles(string label, bool celebration)
        {
            var node = new GameObject(label) { layer = RenderLayer };
            node.transform.SetParent(transform, false);
            var particles = node.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.loop = !celebration;
            main.startLifetime = new ParticleSystem.MinMaxCurve(celebration ? 1.15f : 2.4f, celebration ? 2.3f : 4.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(celebration ? 1.2f : .12f, celebration ? 4.1f : .48f);
            main.startSize = new ParticleSystem.MinMaxCurve(.024f, celebration ? .16f : .075f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .57f, .21f, .46f), new Color(1, .89f, .58f, .92f));
            main.gravityModifier = celebration ? .12f : 0;
            main.maxParticles = celebration ? 96 : 150;
            var emission = particles.emission;
            emission.rateOverTime = celebration ? 0 : 14;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = celebration ? 1.55f : 2.3f;
            shape.radiusThickness = celebration ? .8f : .24f;
            var lifetime = particles.colorOverLifetime;
            lifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.8f, .55f), new GradientAlphaKey(0, 1) });
            lifetime.color = gradient;
            node.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparks;
            return particles;
        }

        private ParticleSystem CreateStarDust()
        {
            var particles = CreateParticles("Perspective gold dust", false);
            particles.transform.position = viewCamera.transform.position + viewCamera.transform.forward * 20f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(23f, 8.2f, 20f);
            shape.randomDirectionAmount = .8f;
            var main = particles.main;
            main.maxParticles = 208;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.075f, .24f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .112f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .65f, .22f, .46f),
                new Color(1f, .86f, .52f, .85f));
            particles.useAutoRandomSeed = false;
            particles.randomSeed = 289u;
            particles.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            return particles;
        }

        private static Mesh CreateQuad() => new Mesh
        {
            name = "Name Backplate",
            vertices = new[] { new Vector3(-.55f, -.205f), new Vector3(-.55f, .205f),
                new Vector3(.55f, .205f), new Vector3(.55f, -.205f) },
            uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };

        private void OnDestroy()
        {
            if (texture != null)
                texture.Release();
            Destroy(texture);
            Destroy(quad);
            Destroy(plates);
            Destroy(sparks);
            Destroy(orbitMaterial);
            Destroy(composite);
            Destroy(afterimages);
            motionTrail?.Dispose();
            starlight?.Dispose();
            plaqueInk?.Dispose();
            riverInk?.Dispose();
            gateInk?.Dispose();
            firstInk?.Dispose();
            ceremony?.Dispose();
        }
    }
}
