using System;
using UnityEngine;

namespace AnnualPartyLottery
{
    public enum SphereMotionEvent { Started, HighSpeedEntered, OverdriveEntered, Stopped, EnergyReleased, WinnerRevealed, EnergyPulse }

    public readonly struct SphereMotionFrame
    {
        public Vector3 RotationAxis { get; }
        public double RotationAngle { get; }
        public float AngularVelocity { get; }
        public float AngularAcceleration { get; }
        public float EnergyLevel { get; }
        public float ElapsedTime { get; }
        public float ChargeProgress { get; }
        public float ReleaseProgress { get; }
        public float PulseStrength { get; }
        public EnergyVisualState Phase { get; }
        public Quaternion Orientation => AtAngle(RotationAngle);

        internal SphereMotionFrame(Vector3 axis, double angle, float speed, float acceleration, float energy,
            float elapsed, float charge, float release, float pulse, EnergyVisualState phase)
        {
            RotationAxis = axis;
            RotationAngle = angle;
            AngularVelocity = speed;
            AngularAcceleration = acceleration;
            EnergyLevel = energy;
            ElapsedTime = elapsed;
            ChargeProgress = charge;
            ReleaseProgress = release;
            PulseStrength = pulse;
            Phase = phase;
        }

        public Quaternion PastOrientation(float seconds)
        {
            var distance = Math.Max(0, AngularVelocity * seconds - .5 * AngularAcceleration * seconds * seconds);
            return AtAngle(RotationAngle - distance);
        }

        private Quaternion AtAngle(double angle) => Quaternion.AngleAxis((float)(angle % 360), RotationAxis);
    }

    public sealed class SphereMotion
    {
        public const float ShockThreshold = .27f;
        private readonly EnergyChargeProfile profile;
        private readonly Vector3 axis;
        private readonly float idle, fallbackMaximum;
        private double angle;
        private float speed, elapsed, charge, energy, release, releaseElapsed, releaseDuration, releaseSpeed, releaseEnergy;
        private float pulse;
        private float chargeDuration;
        private int pulseNumber;
        private EnergyVisualState phase;

        public SphereMotionFrame Frame { get; private set; }
        public event Action<SphereMotionEvent, SphereMotionFrame> Milestone;

        public SphereMotion(EnergyChargeProfile tuning, float idleSpeed, float fallbackMaximumSpeed)
        {
            profile = tuning;
            axis = tuning != null && tuning.rotationAxis.sqrMagnitude > .01f
                ? tuning.rotationAxis.normalized : Vector3.up;
            idle = idleSpeed;
            fallbackMaximum = fallbackMaximumSpeed;
            speed = idle;
            Publish(0);
        }

        public void StartCharge(float seconds = 0)
        {
            elapsed = charge = energy = release = 0;
            chargeDuration = Mathf.Max(.25f, seconds > 0 ? seconds : profile != null ? profile.chargeSeconds : 15);
            pulse = 0;
            pulseNumber = 0;
            phase = EnergyVisualState.Accelerating;
            Publish(0);
            Milestone?.Invoke(SphereMotionEvent.Started, Frame);
        }

        public void BeginRelease(float duration)
        {
            releaseElapsed = release = 0;
            releaseDuration = Mathf.Max(.19f, duration);
            releaseSpeed = speed;
            releaseEnergy = energy;
            pulse = 0;
            phase = EnergyVisualState.EnergyRelease;
            Publish(0);
            Milestone?.Invoke(SphereMotionEvent.Stopped, Frame);
        }

        public void Winner()
        {
            phase = EnergyVisualState.WinnerReveal;
            Publish(0);
            Milestone?.Invoke(SphereMotionEvent.WinnerRevealed, Frame);
        }

        public void Idle()
        {
            phase = EnergyVisualState.Idle;
            elapsed = charge = energy = release = 0;
            pulse = 0;
            Publish(0);
        }

        public void Advance(float delta)
        {
            if (delta <= 0) return;
            var previousSpeed = speed;
            var previousCharge = charge;
            var previousRelease = release;
            var previousPulse = pulseNumber;
            if (phase == EnergyVisualState.EnergyRelease)
            {
                releaseElapsed += delta;
                release = Mathf.Clamp01(releaseElapsed / releaseDuration);
                speed = Mathf.Lerp(releaseSpeed, idle, Mathf.SmoothStep(0, 1, release / .24f));
                energy = releaseEnergy * (1 - Mathf.SmoothStep(0, 1, release / .46f));
            }
            else if (phase != EnergyVisualState.Idle && phase != EnergyVisualState.WinnerReveal)
            {
                elapsed += delta;
                charge = Mathf.Clamp01(elapsed / chargeDuration);
                energy = profile != null ? Mathf.Clamp01(profile.energy.Evaluate(charge)) : charge;
                var proportion = profile != null ? Mathf.Clamp01(profile.rotation.Evaluate(charge)) : charge;
                speed = Mathf.Lerp(idle, profile != null ? profile.maxRotation : fallbackMaximum, proportion);
                phase = charge >= 1 ? EnergyVisualState.Overdrive : charge >= 2f / 3 ? EnergyVisualState.LimitCharging :
                    charge >= .4f ? EnergyVisualState.HighSpeed : charge >= .2f ? EnergyVisualState.EnergyCharging : EnergyVisualState.Accelerating;
                if (phase == EnergyVisualState.Overdrive && profile != null)
                {
                    var held = Mathf.Max(0, elapsed - chargeDuration);
                    float interval = Mathf.Max(3, profile.pulseInterval);
                    pulseNumber = Mathf.FloorToInt(held / interval);
                    float position = (held - pulseNumber * interval) / Mathf.Max(.6f, profile.pulseDuration);
                    pulse = pulseNumber == 0 ? 0 : Mathf.SmoothStep(0, 1, position / .28f) *
                        (1 - Mathf.SmoothStep(0, 1, (position - .28f) / .72f));
                }
            }
            else
            {
                speed = Mathf.Lerp(speed, idle, 1 - Mathf.Exp(-4 * delta));
            }

            angle += .5 * (previousSpeed + speed) * delta;
            Publish((speed - previousSpeed) / delta);
            if (previousCharge < .4f && charge >= .4f)
                Milestone?.Invoke(SphereMotionEvent.HighSpeedEntered, Frame);
            if (previousCharge < 1 && charge >= 1)
                Milestone?.Invoke(SphereMotionEvent.OverdriveEntered, Frame);
            if (previousRelease < ShockThreshold && release >= ShockThreshold)
                Milestone?.Invoke(SphereMotionEvent.EnergyReleased, Frame);
            if (pulseNumber > previousPulse)
                Milestone?.Invoke(SphereMotionEvent.EnergyPulse, Frame);
        }

        private void Publish(float acceleration) => Frame = new SphereMotionFrame(axis, angle, speed, acceleration,
            energy, elapsed, charge, release, pulse, phase);
    }
}
