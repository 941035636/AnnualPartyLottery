using UnityEngine;

namespace AnnualPartyLottery
{
    public sealed class LotteryEnergyEffectController : MonoBehaviour
    {
        private static readonly int Charge = Shader.PropertyToID("_Charge");
        private static readonly int Orb = Shader.PropertyToID("_Orb");
        private static readonly int Heat = Shader.PropertyToID("_Heat");
        private static readonly int Pulse = Shader.PropertyToID("_Pulse");
        private static readonly int Shock = Shader.PropertyToID("_Shock");
        private static readonly int Contraction = Shader.PropertyToID("_Contraction");
        private static readonly int LocalBloom = Shader.PropertyToID("_EnergyBloom");
        private static readonly int InversePose = Shader.PropertyToID("_InversePose");
        private static readonly int SpinAxis = Shader.PropertyToID("_SpinAxis");
        private static readonly int Surge = Shader.PropertyToID("_Surge");
        private static readonly float[] Bend = { 67, 119, 94, 42 };
        private const float GoldenAngle = 2.3999632f;
        [SerializeField] private EnergyChargeProfile profile;
        [SerializeField] private MeshRenderer orb;
        [SerializeField] private ParticleSystem stream;
        [SerializeField] private Material orbitMaterial;
        private MaterialPropertyBlock properties;
        private GalaRing[] rings;
        private Material composite;
        private SphereMotion motion;
        private ParticleSystem.Particle[] live;
        private readonly Quaternion[] curvature = new Quaternion[4];
        private float bendElapsed;
        private float fraction;
        private int ordinal, trailBucket = -1;
        private bool released;

        public EnergyChargeProfile Profile => profile;
        public EnergyVisualState State => motion?.Frame.Phase ?? EnergyVisualState.Idle;
        public float EnergyLevel => motion?.Frame.EnergyLevel ?? 0;
        public float TextOpacity => Mathf.Clamp01(profile.text.Evaluate(motion.Frame.ChargeProgress));
        public float CardOpacity => Mathf.Clamp01(profile.card.Evaluate(motion.Frame.ChargeProgress));
        public float PitchLift => profile.audio.Evaluate(EnergyLevel) * profile.maxPitchLift;
        public float AudioGain => Mathf.Lerp(.82f, 1, profile.audio.Evaluate(EnergyLevel));
        public float ReleaseSeconds => profile.releaseSeconds;
        public int LiveParticles => stream.particleCount;
        public int ParticleLimit => profile.maxParticles;
        public bool ShockFired => released;

        public void Bind(EnergyChargeProfile tuning, MeshRenderer core, ParticleSystem particles, Material ribbon)
        {
            profile = tuning;
            orb = core;
            stream = particles;
            orbitMaterial = ribbon;
        }

        public void Initialize(Material compositor, SphereMotion sharedMotion)
        {
            composite = compositor;
            motion = sharedMotion;
            properties = new MaterialPropertyBlock();
            var main = stream.main;
            main.maxParticles = profile.maxParticles;
            live = new ParticleSystem.Particle[main.maxParticles];
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var trails = stream.trails;
            trails.worldSpace = true;
            var velocity = stream.velocityOverLifetime;
            velocity.enabled = false;
            var count = Mathf.Clamp(profile.orbitCount, 2, 10);
            rings = new GalaRing[count];
            for (var i = 0; i < rings.Length; i++)
            {
                var node = new GameObject("Energy Ribbon " + (i + 1)) { layer = gameObject.layer };
                node.transform.SetParent(transform, false);
                var ring = node.AddComponent<GalaRing>();
                ring.Initialize(orbitMaterial, 2.22f + .095f * i, new Vector3(33 + i * 29, i * 49, -32 + i * 21),
                    .78f);
                rings[i] = ring;
            }
            ResetStage();
        }

        public void StartCharge()
        {
            released = false;
            fraction = 0;
            bendElapsed = 0;
            if (!stream.isPlaying)
                stream.Play();
        }

        public void BeginRelease()
        {
            released = false;
            fraction = 0;
            if (!stream.isPlaying)
                stream.Play();
        }

        public void ResetStage() => Clear();
        public void Winner() => Clear();

        private void Clear()
        {
            released = false;
            fraction = 0;
            stream.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            orb.enabled = false;
            composite.SetFloat(LocalBloom, 0);
            foreach (var ring in rings)
                ring.gameObject.SetActive(false);
        }

        public void Tick(float focus = 0, bool staged = false)
        {
            if (State == EnergyVisualState.Idle || State == EnergyVisualState.WinnerReveal)
                return;

            var dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            var frame = motion.Frame;
            BendStorm(frame, dt);
            if (State == EnergyVisualState.EnergyRelease)
            {
                if (staged)
                {
                    if (!released) { released = true; Burst(228); }
                    float u = frame.ReleaseProgress;
                    float fade = 1 - Mathf.SmoothStep(0, 1, u / .62f);
                    Apply(fade, profile.hdrPeak * fade, .23f + u * 1.75f, -1, .84f * fade, 0, 0);
                    return;
                }
                RenderRelease(frame, dt);
                return;
            }

            var e = frame.ChargeProgress;
            float surge = staged ? e * (.5f - .5f * Mathf.Cos(frame.ElapsedTime * 5)) : frame.PulseStrength;
            Apply(profile.orb.Evaluate(e), profile.hdrPeak * profile.orb.Evaluate(e) * Mathf.Lerp(.78f, 1, surge),
                1 - .77f * focus, -1, profile.bloom.Evaluate(e) * Mathf.Lerp(.79f, 1, surge), profile.pulse.Evaluate(e), surge);
            UpdateTrails(profile.trails.Evaluate(e) * Mathf.Lerp(.68f, 1, surge));
            if (focus > 0)
            {
                int n = stream.GetParticles(live);
                for (int i = 0; i < n; i++)
                    live[i].velocity = Vector3.Lerp(live[i].velocity, (transform.position - live[i].position) * 6, focus);
                stream.SetParticles(live, n);
            }
            Emit(profile.maxEmission * profile.emission.Evaluate(e) * Mathf.Lerp(.80f, 1, surge) * (1 - focus),
                profile.maxFlightSpeed * profile.flight.Evaluate(e), dt);
        }

        private void RenderRelease(SphereMotionFrame frame, float dt)
        {
            var e = frame.ReleaseProgress;
            var collapse = Mathf.SmoothStep(0, 1, e / SphereMotion.ShockThreshold);
            var dissipate = 1 - Mathf.InverseLerp(.30f, .79f, e);
            var charge = Mathf.Lerp(profile.orb.Evaluate(frame.ChargeProgress), 1, collapse);
            if (e >= SphereMotion.ShockThreshold && !released)
            {
                released = true;
                Burst(118 + Mathf.RoundToInt(frame.ChargeProgress * 138));
            }

            var halo = Mathf.Lerp(profile.bloom.Evaluate(frame.ChargeProgress), .93f, collapse) * dissipate;
            var contraction = Mathf.Lerp(1, .25f, collapse);
            var wave = e >= SphereMotion.ShockThreshold && e < .71f ? Mathf.InverseLerp(SphereMotion.ShockThreshold, .71f, e) : -1;
            Apply(Mathf.Min(1, charge) * dissipate, profile.hdrPeak * charge * dissipate, contraction,
                wave, halo, .32f * dissipate, 0);
            if (e < SphereMotion.ShockThreshold)
                Emit(profile.maxEmission * profile.emission.Evaluate(frame.ChargeProgress) * (1 - collapse),
                    profile.maxFlightSpeed * profile.flight.Evaluate(frame.ChargeProgress), dt);
        }

        private void Apply(float opacity, float intensity, float radius, float wave, float bloom, float pulse, float surge)
        {
            orb.enabled = opacity > .002f || wave >= 0;
            properties.SetFloat(Charge, EnergyLevel);
            properties.SetFloat(Orb, opacity);
            properties.SetFloat(Heat, intensity);
            properties.SetFloat(Pulse, pulse * (.65f + .35f * Mathf.Sin(Time.unscaledTime * 3.2f)));
            properties.SetFloat(Shock, wave);
            properties.SetFloat(Contraction, radius);
            var pose = motion.Frame.Orientation;
            properties.SetMatrix(InversePose, Matrix4x4.Rotate(Quaternion.Inverse(pose)));
            properties.SetVector(SpinAxis, motion.Frame.RotationAxis);
            properties.SetFloat(Surge, surge);
            orb.SetPropertyBlock(properties);
            composite.SetFloat(LocalBloom, bloom);
            float orbit = Mathf.Clamp01(profile.orbit.Evaluate(EnergyLevel));
            for (int i = 0; i < rings.Length; i++)
            {
                var ring = rings[i];
                bool active = orbit > .05f + .07f * i;
                if (ring.gameObject.activeSelf != active)
                    ring.gameObject.SetActive(active);
                if (active)
                    ring.SetPose(pose, Mathf.Clamp01(orbit * 2 - i * .12f), radius * (1 + surge * (.035f + .004f * i)));
            }
        }

        private void BendStorm(SphereMotionFrame frame, float dt)
        {
            bendElapsed += dt;
            if (bendElapsed < .033f) return;
            float step = Mathf.Min(bendElapsed, .066f);
            bendElapsed = 0;
            int count = stream.GetParticles(live);
            var axis = transform.TransformDirection(frame.RotationAxis);
            for (int i = 0; i < Bend.Length; i++)
                curvature[i] = Quaternion.AngleAxis(Bend[i] * step, axis);
            for (int i = 0; i < count; i++)
            {
                var spark = live[i];
                if ((spark.randomSeed & 4u) == 0 && spark.remainingLifetime > spark.startLifetime * .22f)
                {
                    spark.velocity = curvature[spark.randomSeed & 3u] * spark.velocity;
                    live[i] = spark;
                }
            }
            stream.SetParticles(live, count);
        }

        private void UpdateTrails(float amount)
        {
            int bucket = Mathf.RoundToInt(Mathf.Clamp01(amount) * 8);
            if (bucket == trailBucket) return;
            trailBucket = bucket;
            var trails = stream.trails;
            trails.lifetime = Mathf.Lerp(.11f, .62f, bucket / 8f);
        }

        private void Emit(float perSecond, float velocity, float dt)
        {
            fraction += perSecond * dt;
            var emit = Mathf.FloorToInt(fraction);
            fraction -= emit;
            for (int i = 0; i < emit; i++)
                EmitOne(velocity, false);
        }

        private void Burst(int amount)
        {
            for (int i = 0; i < amount; i++)
                EmitOne(profile.maxFlightSpeed, true);
        }

        private void EmitOne(float speed, bool burst)
        {
            ordinal = (ordinal + 1) % 65521;
            var axis = ordinal * GoldenAngle;
            var y = Mathf.Repeat(ordinal * .7548777f, 1) * 2 - 1;
            var horizontal = Mathf.Sqrt(Mathf.Max(0, 1 - y * y));
            var frame = motion.Frame;
            var outward = frame.Orientation * new Vector3(Mathf.Cos(axis) * horizontal, y, Mathf.Sin(axis) * horizontal);
            float variation = Mathf.Repeat(ordinal * .731f, 1);
            var start = burst ? .33f + .46f * variation : 1.75f + .58f * variation;
            var position = outward * start;
            var omega = frame.RotationAxis * (frame.AngularVelocity * Mathf.Deg2Rad);
            var tangent = Vector3.Cross(omega, position);
            var roll = ordinal % 29;
            uint kind = roll < 15 ? 0u : roll < 22 ? 1u : roll < 24 ? 2u : 3u;
            float speedScale = kind == 2 ? 1.14f : kind == 3 ? .47f : Mathf.Lerp(.69f, 1, variation);
            var scatter = frame.RotationAxis * ((variation - .5f) * speed * .20f);
            var velocity = burst ? outward * speed * Mathf.Lerp(.54f, 1.10f, variation) :
                Vector3.ClampMagnitude(tangent, speed * speedScale) + outward * speed * .13f + scatter;
            float heat = burst ? 1 : EnergyLevel;
            stream.Emit(new ParticleSystem.EmitParams
            {
                position = transform.TransformPoint(position),
                velocity = transform.TransformDirection(velocity),
                startLifetime = kind == 0 ? Mathf.Lerp(.23f, .47f, variation) : Mathf.Lerp(.45f, .91f, variation),
                startSize = (kind == 0 ? .028f : kind == 1 ? .056f : kind == 2 ? .086f : .022f) *
                    Mathf.Lerp(.60f, 1.16f, variation) * Mathf.Lerp(.48f, 1, heat),
                startColor = Color.Lerp(new Color(1, .59f, .22f, .57f), new Color(1, .95f, .74f, 1), variation),
                randomSeed = (uint)(ordinal + 1) * 8 + (burst ? 4u : 0u) + kind
            }, 1);
        }
    }
}
