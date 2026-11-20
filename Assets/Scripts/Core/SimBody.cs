using System;
using NQuat = System.Numerics.Quaternion;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>
    /// Мост «объект → ядро». Позволяет объектам порождать частицы и сообщать о дозе,
    /// не зная ничего о MonoBehaviour-слое.
    /// </summary>
    public interface ISimulationWorld
    {
        SimulationSettings Settings { get; }
        Random Random { get; }
        void Emit(NVec3 position, NVec3 direction, float speed, float power, float lifetime);
    }

    /// <summary>
    /// Базовый физический объект. Чтобы добавить новый тип преграды достаточно
    /// унаследоваться от SimBody (или от BoxBody) и реализовать TryTrace/Apply.
    /// </summary>
    public abstract class SimBody
    {
        public int Id { get; internal set; } = -1;
        public string Name = "Body";
        public bool Enabled = true;
        protected NVec3 Position;
        protected NQuat Rotation = NQuat.Identity;

        public abstract BodyKind Kind { get; }
        public virtual bool IsBarrier => false;
        public virtual float BoundingRadius => 1f;

        /// <summary>Позиция в мире (для визуализации и UI).</summary>
        public NVec3 WorldPosition => Position;

        /// <summary>Синхронизация трансформа из визуального слоя в ядро.</summary>
        public virtual void SetTransform(NVec3 position, NQuat rotation)
        {
            Position = position;
            Rotation = rotation;
        }

        /// <summary>Трассировка луча по объекту. По умолчанию объект не перекрывает луч.</summary>
        public virtual bool TryTrace(NVec3 origin, NVec3 direction, float maxDistance, out BodyHit hit)
        {
            hit = default;
            return false;
        }

        /// <summary>Реакция на попадание. travelDistance — куда переместить частицу вдоль луча.</summary>
        public virtual BodyReaction Apply(ISimulationWorld world, ref Particle particle, in BodyHit hit,
            out float travelDistance)
        {
            travelDistance = hit.Distance;
            return BodyReaction.None;
        }

        /// <summary>Объёмный эффект (магнитное поле, газ, счётчик дозы). Вызывается на каждом подшаге.</summary>
        public virtual void ApplyVolumeEffect(ISimulationWorld world, ref Particle particle, float stepDistance)
        {
        }

        /// <summary>Сердцебиение объекта (вторичная эмиссия и т.п.).</summary>
        public virtual void Tick(ISimulationWorld world, float deltaTime)
        {
        }

        /// <summary>Сброс накопленного состояния при перезапуске сценария (доза, эмиссия и т.п.).</summary>
        public virtual void ResetState()
        {
        }
    }

    /// <summary>Бокс-объект с готовым OBB-трейсом — база для преград/зеркал.</summary>
    public abstract class BoxBody : SimBody
    {
        public NVec3 HalfExtents = new NVec3(0.5f, 0.5f, 0.5f);

        public override float BoundingRadius => HalfExtents.Length();

        /// <summary>Проверка точки внутри OBB (для объёмного ослабления).</summary>
        public bool Contains(NVec3 point)
        {
            NVec3 local = NVec3.Transform(point - Position, NQuat.Inverse(Rotation));
            return Math.Abs(local.X) <= HalfExtents.X &&
                   Math.Abs(local.Y) <= HalfExtents.Y &&
                   Math.Abs(local.Z) <= HalfExtents.Z;
        }

        public override bool TryTrace(NVec3 origin, NVec3 direction, float maxDistance, out BodyHit hit)
        {
            if (!Enabled)
            {
                hit = default;
                return false;
            }

            // Broad-phase: сначала проверяем охватывающую сферу, затем точный OBB-тест.
            if (!SimGeometry.RayHitsSphere(origin, direction, Position, BoundingRadius, maxDistance))
            {
                hit = default;
                return false;
            }

            return SimGeometry.RayBox(origin, direction, Position, Rotation, HalfExtents, maxDistance, out hit);
        }
    }

    /// <summary>Сферический объёмный объект (дозиметр, магнит, газ, вторичный излучатель).</summary>
    public abstract class SphereBody : SimBody
    {
        public float Radius = 0.5f;

        public override float BoundingRadius => Radius;

        protected bool Contains(NVec3 point)
        {
            return SimGeometry.Contains(point, Position, Radius);
        }
    }
}
