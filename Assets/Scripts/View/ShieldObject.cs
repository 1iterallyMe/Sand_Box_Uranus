using SandboxUranus.Core;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.View
{
    /// <summary>Глухая преграда (бетонная стена, стенка бокса).</summary>
    public sealed class ShieldObject : SimObject
    {
        public override BodyKind Kind => BodyKind.Shield;

        public override SimBody CreateBody()
        {
            ShieldBody body = new ShieldBody { HalfExtents = HalfExtentsFromScale() };
            return body;
        }

        protected override void SyncDimensions()
        {
            if (Body is BoxBody box)
            {
                box.HalfExtents = HalfExtentsFromScale();
            }
        }
    }
}
