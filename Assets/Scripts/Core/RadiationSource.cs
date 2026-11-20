using System;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>
    /// Источник излучения. Поддерживает три формы потока, случайное время жизни частиц
    /// и мощность, по которой ядро считает закон обратных квадратов.
    /// </summary>
    public sealed class RadiationSource
    {
        public bool Enabled = true;
        public NVec3 Position;
        public NVec3 Direction = NVec3.UnitX;
        public SourceShape Shape = SourceShape.Omnidirectional;
        public float ConeHalfAngleDegrees = 18f;
        public float BeamJitterDegrees = 1.2f;
        public float Rate = 140f;
        public float Speed = 6f;
        public float Power = 30f;
        public float Lifetime = 4f;
        public float LifetimeVariation = 0.35f;
        public float EmissionRadius = 0.18f;

        private float accumulator;

        public void ResetAccumulator()
        {
            accumulator = 0f;
        }

        public void Tick(ISimulationWorld world, float deltaTime)
        {
            if (!Enabled || deltaTime <= 0f || Rate <= 0f)
            {
                return;
            }

            accumulator += Rate * deltaTime;
            int count = (int)accumulator;
            if (count <= 0)
            {
                return;
            }

            accumulator -= count;
            count = Math.Min(count, 512);

            for (int i = 0; i < count; i++)
            {
                NVec3 direction = SampleDirection(world.Random);
                float jitter = 1f + LifetimeVariation * ((float)world.Random.NextDouble() * 2f - 1f);
                world.Emit(Position + direction * EmissionRadius, direction, Speed, Power,
                    MathF.Max(0.1f, Lifetime * jitter));
            }
        }

        private NVec3 SampleDirection(Random random)
        {
            NVec3 axis = Direction.LengthSquared() > 1e-6f ? NVec3.Normalize(Direction) : NVec3.UnitX;
            switch (Shape)
            {
                case SourceShape.Omnidirectional:
                    return SimGeometry.SampleSphere(random);
                case SourceShape.Cone:
                    return SimGeometry.SampleCone(axis, MathF.Max(0.5f, ConeHalfAngleDegrees) * MathF.PI / 180f, random);
                default:
                    return SimGeometry.SampleCone(axis,
                        MathF.Max(0.05f, BeamJitterDegrees) * MathF.PI / 180f, random);
            }
        }
    }
}
