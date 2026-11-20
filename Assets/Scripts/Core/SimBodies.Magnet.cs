using System;
using System.Collections.Generic;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>Замедлитель: газовая зона, снижающая скорость частиц экспоненциально по пути.</summary>
    public sealed class ModeratorBody : SphereBody
    {
        public float GasDensity = 1.6f;
        public float SlowingCoefficient = 0.35f;
        public float MinimumSpeed = 1.5f;

        public override BodyKind Kind => BodyKind.Moderator;

        public override void ApplyVolumeEffect(ISimulationWorld world, ref Particle particle, float stepDistance)
        {
            if (!Enabled || !Contains(particle.Position))
            {
                return;
            }

            float factor = MathF.Exp(-MathF.Max(0f, GasDensity) * SlowingCoefficient * stepDistance);
            particle.Speed = MathF.Max(MinimumSpeed, particle.Speed * factor);
        }
    }

    /// <summary>Магнит: область поля, в которой сила Лоренца искривляет траекторию заряда.</summary>
    public sealed class MagnetBody : SphereBody
    {
        public float FieldStrength = 2.5f;
        public float ChargeToMass = 2.5f;
        public NVec3 LocalFieldDirection = new NVec3(0f, 1f, 0f);

        public override BodyKind Kind => BodyKind.Magnet;

        public override void ApplyVolumeEffect(ISimulationWorld world, ref Particle particle, float stepDistance)
        {
            if (!Enabled || FieldStrength <= 0f)
            {
                return;
            }

            float distance = NVec3.Distance(particle.Position, Position);
            if (distance > Radius)
            {
                return;
            }

            float influence = 1f - distance / MathF.Max(0.001f, Radius);
            influence *= influence;
            NVec3 field = NVec3.Normalize(NVec3.Transform(LocalFieldDirection, Rotation));
            float deltaTime = particle.Speed > 0.001f ? stepDistance / particle.Speed : 0f;
            particle.Direction = SimGeometry.LorentzTurn(
                particle.Direction, field, ChargeToMass, FieldStrength, influence, deltaTime);
        }
    }
}
