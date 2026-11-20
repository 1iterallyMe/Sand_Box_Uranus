using System;
using NQuat = System.Numerics.Quaternion;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>Форма потока излучателя.</summary>
    public enum SourceShape
    {
        Omnidirectional = 0,
        Cone = 1,
        Beam = 2
    }

    /// <summary>Тип физического объекта сцены. Новый тип = новый наследник SimBody.</summary>
    public enum BodyKind
    {
        Shield = 0,
        Attenuator = 1,
        Mirror = 2,
        Moderator = 3,
        Magnet = 4,
        Dosimeter = 5,
        SecondaryEmitter = 6
    }

    /// <summary>Реакция объекта на попадание частицы.</summary>
    public enum BodyReaction
    {
        None = 0,
        Absorbed = 1,
        Reflected = 2,
        Transmitted = 3
    }

    /// <summary>Одна частица излучения. Отдельный физический примитив со своей жизнью.</summary>
    public struct Particle
    {
        public int Id;
        public NVec3 Origin;
        public NVec3 Position;
        public NVec3 Direction;
        public float Speed;
        public float Age;
        public float Lifetime;
        public float Power;
        public float Attenuation;
        public float Intensity;
        public bool Alive;
    }

    /// <summary>Результат трассировки луча по объёму/поверхности объекта.</summary>
    public struct BodyHit
    {
        public bool Hit;
        public float Distance;
        public float ExitDistance;
        public NVec3 Point;
        public NVec3 Normal;
    }

    /// <summary>Глобальные настройки симуляции. Ядро не знает ни о UI, ни о рендере.</summary>
    public struct SimulationSettings
    {
        public bool Paused;
        public float TimeScale;
        public float SubstepDistance;
        public int MaxParticles;
        public float IntensityCutoff;
        public float DoseSensitivity;
        public int Seed;

        public static SimulationSettings Default => new SimulationSettings
        {
            Paused = false,
            TimeScale = 1f,
            SubstepDistance = 0.12f,
            MaxParticles = 20000,
            IntensityCutoff = 0.015f,
            DoseSensitivity = 0.25f,
            Seed = 1337
        };
    }

    /// <summary>Снимок производительности и загрузки сцены для информационной панели.</summary>
    public struct SimulationStats
    {
        public float Fps;
        public float CpuLoadPercent;
        public float GpuLoadPercent;
        public float CpuFrameMilliseconds;
        public float GpuFrameMilliseconds;
        public float SimulationMilliseconds;
        public bool CpuLoadValid;
        public bool GpuLoadValid;
        public int ActiveParticles;
        public int ParticleCapacity;
        public int ObjectCount;
        public int BarrierCount;
    }

    /// <summary>Ортонормированный базис вокруг произвольного направления.</summary>
    public struct Basis
    {
        public NVec3 Forward;
        public NVec3 Right;
        public NVec3 Up;

        public static Basis FromForward(NVec3 forward)
        {
            NVec3 f = NVec3.Normalize(forward);
            NVec3 helper = MathF.Abs(f.Y) < 0.95f ? NVec3.UnitY : NVec3.UnitX;
            NVec3 r = NVec3.Normalize(NVec3.Cross(helper, f));
            NVec3 u = NVec3.Cross(f, r);
            return new Basis { Forward = f, Right = r, Up = u };
        }
    }

    /// <summary>Помощник для конверсии кватернионов без зависимости от UnityEngine.</summary>
    public static class SimMath
    {
        public const float Epsilon = 0.0005f;

        public static NQuat Identity => NQuat.Identity;

        public static NVec3 Reflect(NVec3 direction, NVec3 normal)
        {
            float dot = NVec3.Dot(direction, normal);
            return NVec3.Normalize(direction - 2f * dot * normal);
        }

        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
