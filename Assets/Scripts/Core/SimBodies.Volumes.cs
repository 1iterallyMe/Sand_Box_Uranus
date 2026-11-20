using System;
using System.Collections.Generic;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>Дозиметр: накапливает дозу и считает попадания, цвет визуализируется по Dose01.</summary>
    public class DosimeterBody : SphereBody
    {
        public float CriticalThreshold = 30f;
        public float Sensitivity = 1f;
        public float HitWindowSeconds = 1f;

        private readonly Dictionary<int, float> lastSeen = new Dictionary<int, float>(512);
        private readonly Queue<float> hitTimes = new Queue<float>(256);
        private float clock;

        public float Dose { get; protected set; }
        public float HitRate => hitTimes.Count / MathF.Max(0.1f, HitWindowSeconds);
        public bool IsCritical => Dose >= CriticalThreshold;

        public float Dose01 => CriticalThreshold <= 0f ? 0f : SimMath.Clamp01(Dose / CriticalThreshold);

        public override BodyKind Kind => BodyKind.Dosimeter;

        public void ResetDose()
        {
            Dose = 0f;
            lastSeen.Clear();
            hitTimes.Clear();
        }

        /// <summary>Сброс при перезапуске сценария: доза и окно попаданий.</summary>
        public override void ResetState()
        {
            ResetDose();
        }

        public override void ApplyVolumeEffect(ISimulationWorld world, ref Particle particle, float stepDistance)
        {
            if (!Enabled || !Contains(particle.Position))
            {
                return;
            }

            float deltaTime = particle.Speed > 0.001f ? stepDistance / particle.Speed : 0f;
            Dose += particle.Intensity * world.Settings.DoseSensitivity * Sensitivity * deltaTime;

            if (!lastSeen.ContainsKey(particle.Id))
            {
                hitTimes.Enqueue(clock);
            }

            lastSeen[particle.Id] = clock;
        }

        public override void Tick(ISimulationWorld world, float deltaTime)
        {
            clock += deltaTime;
            while (hitTimes.Count > 0 && clock - hitTimes.Peek() > HitWindowSeconds)
            {
                hitTimes.Dequeue();
            }

            if (lastSeen.Count > 4096)
            {
                lastSeen.Clear();
            }
        }
    }

    /// <summary>
    /// Объект с критической дозой (графитовый стержень): после накопления порога
    /// становится локальным всенаправленным источником излучения.
    /// </summary>
    public sealed class SecondaryEmitterBody : DosimeterBody
    {
        public float EmissionRate = 90f;
        public float EmissionPower = 18f;
        public float EmissionSpeed = 3.5f;
        public float EmissionLifetime = 2.5f;

        private float emissionAccumulator;

        public override BodyKind Kind => BodyKind.SecondaryEmitter;

        public override void Tick(ISimulationWorld world, float deltaTime)
        {
            base.Tick(world, deltaTime);
            if (!Enabled || !IsCritical || deltaTime <= 0f)
            {
                return;
            }

            emissionAccumulator += EmissionRate * deltaTime;
            int count = (int)emissionAccumulator;
            emissionAccumulator -= count;
            // Защита от «взрыва» эмиссии при длинном кадре: не более 256 частиц за тик.
            if (count > 256)
            {
                count = 256;
            }

            for (int i = 0; i < count; i++)
            {
                NVec3 direction = SimGeometry.SampleSphere(world.Random);
                NVec3 offset = direction * (Radius * 1.05f + 0.01f);
                float lifetime = EmissionLifetime * (0.8f + 0.4f * (float)world.Random.NextDouble());
                world.Emit(Position + offset, direction, EmissionSpeed, EmissionPower, lifetime);
            }
        }

        /// <summary>После перезапуска вторичный источник снова «холодный».</summary>
        public override void ResetState()
        {
            base.ResetState();
            emissionAccumulator = 0f;
        }
    }
}
