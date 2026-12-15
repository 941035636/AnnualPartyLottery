using UnityEngine;

namespace AnnualPartyLottery
{
    public enum EnergyVisualState { Idle, Accelerating, EnergyCharging, HighSpeed, LimitCharging, Overdrive, EnergyRelease, WinnerReveal }

    public sealed class EnergyChargeProfile : ScriptableObject
    {
        [Min(.25f)] public float chargeSeconds = 15;
        [Min(.8f)] public float releaseSeconds = 2.65f;
        [Range(90, 1800)] public float maxRotation = 1260;
        [Range(30, 1000)] public float maxEmission = 700;
        [Range(64, 1200)] public int maxParticles = 780;
        [Range(.5f, 6)] public float hdrPeak = 4.5f;
        [Range(.5f, 16)] public float maxFlightSpeed = 7.8f;
        [Range(2, 10)] public int orbitCount = 6;
        [Range(0, .5f)] public float maxPitchLift = .15f;
        [Range(3, 5)] public float pulseInterval = 4.2f;
        [Range(.6f, 1.5f)] public float pulseDuration = 1.10f;
        public Vector3 rotationAxis = new Vector3(.15f, .965f, -.22f);
        public AnimationCurve rotation = Curve(0, 0, .2f, .045f, .4f, .175f, 8f / 15, .345f, 2f / 3, .598f, .8f, .849f, 1, 1);
        public AnimationCurve energy = Curve(0, 0, .2f, .03f, .4f, .12f, 8f / 15, .25f, 2f / 3, .50f, .8f, .80f, 1, 1);
        public AnimationCurve text = Curve(0, 1, .2f, 1, .4f, .90f, 8f / 15, .75f, 2f / 3, .45f, .8f, .15f, 1, 0);
        public AnimationCurve card = Curve(0, 1, .4f, 1, 2f / 3, .82f, .8f, .50f, 1, 0);
        public AnimationCurve orb = Curve(0, 0, .2f, .025f, .4f, .16f, .6f, .41f, .8f, .73f, 1, 1);
        public AnimationCurve emission = Curve(0, 0, .2f, .06f, .4f, .23f, .6f, .51f, .8f, .81f, 1, 1);
        public AnimationCurve flight = Curve(0, .05f, .2f, .19f, .6f, .59f, 1, 1);
        public AnimationCurve trails = Curve(0, .08f, .2f, .22f, .65f, .69f, 1, 1);
        public AnimationCurve orbit = Curve(0, 0, .2f, .08f, .6f, .57f, 1, 1);
        public AnimationCurve pulse = Curve(0, 0, .54f, .21f, 1, .68f);
        public AnimationCurve bloom = Curve(0, 0, .25f, .04f, .70f, .47f, 1, 1);
        public AnimationCurve audio = Curve(0, 0, .25f, .22f, .70f, .74f, 1, 1);

        private static AnimationCurve Curve(params float[] points)
        {
            var keys = new Keyframe[points.Length / 2];
            for (int i = 0; i < keys.Length; i++)
            {
                float time = points[2 * i], value = points[2 * i + 1], tangent = 0;
                if (i > 0 && i + 1 < keys.Length)
                {
                    var before = (value - points[2 * i - 1]) / (time - points[2 * i - 2]);
                    var after = (points[2 * i + 3] - value) / (points[2 * i + 2] - time);
                    if (before * after > 0) tangent = 2 * before * after / (before + after);
                }
                keys[i] = new Keyframe(time, value, tangent, tangent);
            }
            return new AnimationCurve(keys);
        }
    }
}
