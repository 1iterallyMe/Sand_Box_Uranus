using UnityEngine;
using NQuat = System.Numerics.Quaternion;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.View
{
    /// <summary>Конверсия между математикой ядра (System.Numerics) и UnityEngine.</summary>
    public static class SimConvert
    {
        public static NVec3 ToSim(this Vector3 value)
        {
            return new NVec3(value.x, value.y, value.z);
        }

        public static NQuat ToSim(this Quaternion value)
        {
            return new NQuat(value.x, value.y, value.z, value.w);
        }

        public static Vector3 ToUnity(this NVec3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        public static Quaternion ToUnity(this NQuat value)
        {
            return new Quaternion(value.X, value.Y, value.Z, value.W);
        }
    }
}
