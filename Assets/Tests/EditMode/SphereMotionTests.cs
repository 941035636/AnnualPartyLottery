using NUnit.Framework;
using UnityEngine;

namespace AnnualPartyLottery.Tests
{
    public sealed class SphereMotionTests
    {
        [Test]
        public void IntegratesAngleWithoutResetAndPreservesRotationThroughStop()
        {
            var tuning = ScriptableObject.CreateInstance<EnergyChargeProfile>();
            try
            {
                var motion = new SphereMotion(tuning, 8, 120);
                motion.Advance(1);
                var angle = motion.Frame.RotationAngle;
                motion.StartCharge();
                Assert.That(motion.Frame.RotationAngle, Is.EqualTo(angle));
                const float step = .02f;
                for (int i = 0; i < 800; i++)
                {
                    var before = motion.Frame;
                    motion.Advance(step);
                    var after = motion.Frame;
                    Assert.That(after.RotationAngle - before.RotationAngle,
                        Is.EqualTo((before.AngularVelocity + after.AngularVelocity) * .5 * step).Within(.001));
                    Assert.That(after.AngularVelocity, Is.GreaterThanOrEqualTo(before.AngularVelocity - .002f));
                }
                Assert.That(motion.Frame.AngularVelocity, Is.EqualTo(tuning.maxRotation).Within(.01f));
                var final = motion.Frame;
                motion.BeginRelease(2.65f);
                Assert.That(motion.Frame.RotationAngle, Is.EqualTo(final.RotationAngle));
                Assert.That(motion.Frame.AngularVelocity, Is.EqualTo(final.AngularVelocity));
                motion.Advance(.20f);
                Assert.That(motion.Frame.AngularAcceleration, Is.LessThan(0));
            }
            finally { Object.DestroyImmediate(tuning); }
        }
    }
}
