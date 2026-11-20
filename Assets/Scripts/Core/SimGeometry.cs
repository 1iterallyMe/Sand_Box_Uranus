using System;
using NQuat = System.Numerics.Quaternion;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>
    /// Аналитическая геометрия ядра: пересечения луча со сферой и ориентированным боксом (OBB).
    /// Используется вместо физического движка, чтобы логика не зависела от визуализации.
    /// </summary>
    public static class SimGeometry
    {
        /// <summary>Быстрая проверка пересечения луча со сферой (broad-phase отсечение).</summary>
        public static bool RayHitsSphere(NVec3 origin, NVec3 direction, NVec3 center, float radius,
            float maxDistance)
        {
            NVec3 toCenter = center - origin;
            float centerProjection = NVec3.Dot(toCenter, direction);
            float distanceSqr = NVec3.Dot(toCenter, toCenter);
            float radiusSqr = radius * radius;
            if (distanceSqr <= radiusSqr)
            {
                return true;
            }
            if (centerProjection < 0f || centerProjection > maxDistance + radius)
            {
                return false;
            }
            return distanceSqr - centerProjection * centerProjection <= radiusSqr;
        }

        /// <summary>Проверка попадания точки в сферу (для объёмных зон).</summary>
        public static bool Contains(NVec3 point, NVec3 center, float radius)
        {
            float radiusSqr = radius * radius;
            return NVec3.Dot(point - center, point - center) <= radiusSqr;
        }

        /// <summary>Пересечение луча с ориентированным боксом (OBB) со слэб-тестом.</summary>
        public static bool RayBox(NVec3 origin, NVec3 direction, NVec3 center, NQuat rotation,
            NVec3 halfExtents, float maxDistance, out BodyHit hit)
        {
            hit = default;
            NQuat inverse = NQuat.Inverse(rotation);
            NVec3 localOrigin = NVec3.Transform(origin - center, inverse);
            NVec3 localDirection = NVec3.Transform(direction, inverse);

            float tMin = float.NegativeInfinity;
            float tMax = float.PositiveInfinity;
            int axisEnter = -1;
            bool enterFromPositive = false;

            for (int axis = 0; axis < 3; axis++)
            {
                float o = axis == 0 ? localOrigin.X : axis == 1 ? localOrigin.Y : localOrigin.Z;
                float d = axis == 0 ? localDirection.X : axis == 1 ? localDirection.Y : localDirection.Z;
                float e = axis == 0 ? halfExtents.X : axis == 1 ? halfExtents.Y : halfExtents.Z;

                if (MathF.Abs(d) < 1e-7f)
                {
                    if (MathF.Abs(o) > e)
                    {
                        return false;
                    }
                    continue;
                }

                float t1 = (-e - o) / d;
                float t2 = (e - o) / d;
                bool positive = d > 0f;
                if (t1 > t2)
                {
                    float swap = t1;
                    t1 = t2;
                    t2 = swap;
                }

                if (t1 > tMin)
                {
                    tMin = t1;
                    axisEnter = axis;
                    enterFromPositive = !positive;
                }

                if (t2 < tMax)
                {
                    tMax = t2;
                }

                if (tMin > tMax)
                {
                    return false;
                }
            }

            if (tMax < 0f || tMin > maxDistance)
            {
                return false;
            }

            float distance = MathF.Max(0f, tMin);
            NVec3 localPoint = localOrigin + localDirection * distance;
            NVec3 localNormal;
            if (tMin <= SimMath.Epsilon || axisEnter < 0)
            {
                localNormal = -localDirection;
            }
            else
            {
                localNormal = axisEnter == 0
                    ? new NVec3(enterFromPositive ? 1f : -1f, 0f, 0f)
                    : axisEnter == 1
                        ? new NVec3(0f, enterFromPositive ? 1f : -1f, 0f)
                        : new NVec3(0f, 0f, enterFromPositive ? 1f : -1f);
            }

            hit = new BodyHit
            {
                Hit = true,
                Distance = distance,
                ExitDistance = MathF.Max(distance, tMax),
                Point = NVec3.Transform(localPoint, rotation) + center,
                Normal = NVec3.Normalize(NVec3.Transform(localNormal, rotation))
            };
            return true;
        }

        /// <summary>Толщина преграды вдоль луча (для экспоненциального закона ослабления).</summary>
        public static float PathLength(in BodyHit hit)
        {
            return MathF.Max(0.001f, hit.ExitDistance - hit.Distance);
        }

        /// <summary>
        /// Поворот вектора скорости силой Лоренца. Используется точная формула Родрига
        /// (поворот вокруг вектора магнитного поля), поэтому направление не «уплывает»
        /// по длине при больших шагах, как при v' = normalize(v + (v x B) dt).
        /// </summary>
        public static NVec3 LorentzTurn(NVec3 direction, NVec3 field, float chargeToMass, float strength,
            float influence, float deltaTime)
        {
            if (chargeToMass == 0f || strength <= 0f || influence <= 0f)
            {
                return direction;
            }

            float fieldLengthSquared = field.LengthSquared();
            if (fieldLengthSquared < 1e-8f)
            {
                return direction;
            }

            float angle = chargeToMass * strength * influence * deltaTime;
            if (MathF.Abs(angle) < 1e-7f)
            {
                return direction;
            }

            // Ограничение шага поворота сохраняет устойчивость при больших dt/полях.
            if (angle > 0.5f) angle = 0.5f;
            else if (angle < -0.5f) angle = -0.5f;

            NVec3 axis = field / MathF.Sqrt(fieldLengthSquared);
            float cos = MathF.Cos(-angle);
            float sin = MathF.Sin(-angle);
            NVec3 cross = NVec3.Cross(axis, direction);
            float dot = NVec3.Dot(axis, direction);
            NVec3 result = direction * cos + cross * sin + axis * (dot * (1f - cos));
            float lengthSquared = result.LengthSquared();
            return lengthSquared < 1e-8f ? direction : result / MathF.Sqrt(lengthSquared);
        }

        /// <summary>Равномерное направление внутри конуса (телесный угол).</summary>
        public static NVec3 SampleCone(NVec3 axis, float halfAngleRadians, Random random)
        {
            Basis basis = Basis.FromForward(axis);
            float cosMax = MathF.Cos(halfAngleRadians);
            float cosTheta = cosMax + (1f - cosMax) * (float)random.NextDouble();
            float sinTheta = MathF.Sqrt(MathF.Max(0f, 1f - cosTheta * cosTheta));
            float phi = (float)(random.NextDouble() * Math.PI * 2.0);
            NVec3 local = basis.Right * (sinTheta * MathF.Cos(phi)) +
                          basis.Up * (sinTheta * MathF.Sin(phi)) +
                          basis.Forward * cosTheta;
            return NVec3.Normalize(local);
        }

        /// <summary>Равномерное направление на сфере.</summary>
        public static NVec3 SampleSphere(Random random)
        {
            float z = 1f - 2f * (float)random.NextDouble();
            float r = MathF.Sqrt(MathF.Max(0f, 1f - z * z));
            float phi = (float)(random.NextDouble() * Math.PI * 2.0);
            return new NVec3(r * MathF.Cos(phi), r * MathF.Sin(phi), z);
        }
    }
}
