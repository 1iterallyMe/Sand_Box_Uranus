using System;
using System.Collections.Generic;
using System.Diagnostics;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>
    /// Математическое ядро симуляции. Не ссылается на UnityEngine: только System.Numerics.
    /// Ядро не знает о рендере и UI — наружу отдаёт события и снимки состояния.
    /// </summary>
    public sealed class SimulationCore : ISimulationWorld
    {
        private readonly List<SimBody> bodies = new List<SimBody>(64);
        private readonly List<SimBody> barriers = new List<SimBody>(64);
        private readonly List<SimBody> volumeBodies = new List<SimBody>(64);
        private readonly List<Particle> particles = new List<Particle>(8192);
        private int nextParticleId = 1;
        private int attenuatorCount;

        // Радиус, внутри которого обратные квадраты ограничены (защита от сингулярности).
        private const float MinimumDistanceSquared = 0.0625f;

        public SimulationSettings Settings { get; set; } = SimulationSettings.Default;
        public Random Random { get; private set; } = new Random(SimulationSettings.Default.Seed);
        public RadiationSource Emitter { get; } = new RadiationSource();

        public IReadOnlyList<Particle> Particles => particles;
        public IReadOnlyList<SimBody> Bodies => bodies;
        /// <summary>Твёрдые преграды: щиты, зеркала и настраиваемые бетонные блоки.</summary>
        public int BarrierCount => barriers.Count + attenuatorCount;
        public int ActiveParticles => particles.Count;
        public float LastTickMilliseconds { get; private set; }

        /// <summary>Накопленные счётчики для тестов и информационной панели.</summary>
        public int EmittedTotal { get; private set; }
        public int AbsorbedTotal { get; private set; }
        public int ReflectedTotal { get; private set; }
        public int ExpiredTotal { get; private set; }
        public int AttenuatedTotal { get; private set; }

        public event Action<SimBody> BodyRegistered;
        public void AddBody(SimBody body)
        {
            if (body == null || bodies.Contains(body))
            {
                return;
            }

            body.Id = bodies.Count;
            bodies.Add(body);
            if (body.IsBarrier)
            {
                barriers.Add(body);
            }
            if (body.Kind == BodyKind.Attenuator)
            {
                attenuatorCount++;
            }
            volumeBodies.Add(body);
            BodyRegistered?.Invoke(body);
        }

        public void ClearBodies()
        {
            bodies.Clear();
            barriers.Clear();
            volumeBodies.Clear();
            attenuatorCount = 0;
        }

        public void Reset()
        {
            particles.Clear();
            nextParticleId = 1;
            LastTickMilliseconds = 0f;
            EmittedTotal = 0;
            AbsorbedTotal = 0;
            ReflectedTotal = 0;
            ExpiredTotal = 0;
            AttenuatedTotal = 0;
            Emitter.ResetAccumulator();
            Random = new Random(Settings.Seed);
            for (int i = 0; i < bodies.Count; i++)
            {
                bodies[i].ResetState();
            }
        }

        public void Emit(NVec3 position, NVec3 direction, float speed, float power, float lifetime)
        {
            if (particles.Count >= Math.Max(1, Settings.MaxParticles))
            {
                return;
            }

            NVec3 normalized = direction.LengthSquared() > 1e-8f ? NVec3.Normalize(direction) : NVec3.UnitX;
            particles.Add(new Particle
            {
                Id = nextParticleId++,
                Origin = position,
                Position = position,
                Direction = normalized,
                Speed = MathF.Max(0.05f, speed),
                Age = 0f,
                Lifetime = MathF.Max(0.05f, lifetime),
                Power = MathF.Max(0.001f, power),
                Attenuation = 1f,
                Intensity = MathF.Max(0.001f, power),
                Alive = true
            });
            EmittedTotal++;
        }

        /// <summary>Один кадр симуляции: эмиссия, поля, трассировка лучей и подшаги.</summary>
        public void Tick(float frameDeltaTime)
        {
            if (frameDeltaTime <= 0f || Settings.Paused)
            {
                return;
            }

            float deltaTime = MathF.Min(0.1f, frameDeltaTime) * MathF.Max(0f, Settings.TimeScale);
            if (deltaTime <= 0f)
            {
                return;
            }

            long startTicks = Stopwatch.GetTimestamp();
            float maxStep = MathF.Max(0.02f, Settings.SubstepDistance);

            Emitter.Tick(this, deltaTime);
            for (int i = 0; i < volumeBodies.Count; i++)
            {
                volumeBodies[i].Tick(this, deltaTime);
            }

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle particle = particles[i];
                particle.Age += deltaTime;
                if (particle.Age >= particle.Lifetime)
                {
                    ExpiredTotal++;
                    SwapRemove(i);
                    continue;
                }

                float remaining = particle.Speed * deltaTime;
                int guard = 0;
                while (remaining > 0.0001f && guard++ < 256)
                {
                    StepParticle(ref particle, ref remaining, maxStep);
                    if (!particle.Alive)
                    {
                        break;
                    }
                }

                if (!particle.Alive)
                {
                    SwapRemove(i);
                    continue;
                }

                particles[i] = particle;
            }

            double elapsedTicks = Stopwatch.GetTimestamp() - startTicks;
            LastTickMilliseconds = (float)(elapsedTicks * 1000.0 / Stopwatch.Frequency);
        }

        private void SwapRemove(int index)
        {
            int last = particles.Count - 1;
            if (last < 0)
            {
                return;
            }
            if (index != last)
            {
                particles[index] = particles[last];
            }
            particles.RemoveAt(last);
        }

        private void StepParticle(ref Particle particle, ref float remaining, float maxStep)
        {
            if (particle.Intensity <= Settings.IntensityCutoff)
            {
                AttenuatedTotal++;
                particle.Alive = false;
                return;
            }

            for (int i = 0; i < volumeBodies.Count; i++)
            {
                SimBody body = volumeBodies[i];
                // Broad-phase отсечение: тело влияет только внутри своей охватывающей сферы.
                float radius = body.BoundingRadius;
                if (NVec3.DistanceSquared(particle.Position, body.WorldPosition) > radius * radius)
                {
                    continue;
                }
                body.ApplyVolumeEffect(this, ref particle, MathF.Min(remaining, maxStep));
            }

            float step = MathF.Min(remaining, maxStep);
            SimBody nearest = null;
            BodyHit nearestHit = default;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < barriers.Count; i++)
            {
                SimBody body = barriers[i];
                if (!body.Enabled)
                {
                    continue;
                }

                if (body.TryTrace(particle.Position, particle.Direction, step, out BodyHit hit) &&
                    hit.Distance < nearestDistance)
                {
                    nearest = body;
                    nearestHit = hit;
                    nearestDistance = hit.Distance;
                }
            }

            if (nearest != null)
            {
                NVec3 origin = particle.Position;
                BodyReaction reaction = nearest.Apply(this, ref particle, nearestHit, out float travel);
                switch (reaction)
                {
                    case BodyReaction.Absorbed:
                        AbsorbedTotal++;
                        particle.Alive = false;
                        return;
                    case BodyReaction.Reflected:
                        float entrance = MathF.Max(0f, MathF.Min(travel, step));
                        particle.Position = origin + particle.Direction * entrance + nearestHit.Normal * 0.004f;
                        remaining -= MathF.Max(entrance, 0.001f);
                        particle.Direction = SimMath.Reflect(particle.Direction, nearestHit.Normal);
                        ReflectedTotal++;
                        RefreshIntensity(ref particle);
                        return;
                    case BodyReaction.Transmitted:
                        float consumed = MathF.Max(0f, MathF.Min(travel, step));
                        particle.Position = origin + particle.Direction * (consumed + 0.004f);
                        remaining -= MathF.Max(consumed, 0.001f);
                        RefreshIntensity(ref particle);
                        return;
                    default:
                        break;
                }
            }

            particle.Position += particle.Direction * step;
            remaining -= step;
            RefreshIntensity(ref particle);
        }

        private void RefreshIntensity(ref Particle particle)
        {
            // Закон обратных квадратов + накопленный коэффициент ослабления преградами.
            // Вблизи источника знаменатель ограничен r0² = 0.0625 (r0 = 0.25 м).
            float distanceSquared = NVec3.DistanceSquared(particle.Position, particle.Origin);
            particle.Intensity = particle.Power * particle.Attenuation /
                MathF.Max(MinimumDistanceSquared, distanceSquared);
        }
    }
}

