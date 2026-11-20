using SandboxUranus.Core;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.View
{
    /// <summary>Зеркало отражения.</summary>
    public sealed class MirrorObject : SimObject
    {
        // Размер меша зеркала в локальных координатах префаба (2 x 2 x 0.13 м).
        private static readonly Vector3 PanelMeshSize = new Vector3(2f, 2f, 0.13f);

        [SerializeField] private float reflectivity = 0.98f;

        public override BodyKind Kind => BodyKind.Mirror;

        public override SimBody CreateBody()
        {
            return new MirrorBody { HalfExtents = MirrorExtents(), Reflectivity = reflectivity };
        }

        protected override void SyncDimensions()
        {
            if (Body is MirrorBody body)
            {
                body.HalfExtents = MirrorExtents();
            }
        }

        /// <summary>Габариты панели совпадают с визуальным мешем, а не с единичным кубом.</summary>
        private NVec3 MirrorExtents()
        {
            return new NVec3(
                baseScale.x * SizeMultiplier * PanelMeshSize.x * 0.5f,
                baseScale.y * SizeMultiplier * PanelMeshSize.y * 0.5f,
                baseScale.z * SizeMultiplier * PanelMeshSize.z * 0.5f);
        }
    }
}
