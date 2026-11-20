using SandboxUranus.Core;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.View
{
    /// <summary>Настраиваемая преграда: плотность и толщина влияют на экспоненциальное ослабление.</summary>
    public sealed class AttenuatorObject : SimObject
    {
        [SerializeField] private float density = 2.3f;
        [SerializeField] private float massAttenuation = 0.35f;

        public override BodyKind Kind => BodyKind.Attenuator;
        public override bool SupportsDensity => true;

        public override float Density
        {
            get => density;
            set
            {
                density = Mathf.Clamp(value, 0.05f, 20f);
                if (Body is AttenuatorBody body)
                {
                    body.Density = density;
                }
            }
        }

        public override SimBody CreateBody()
        {
            AttenuatorBody body = new AttenuatorBody
            {
                HalfExtents = HalfExtentsFromScale(),
                Density = density,
                MassAttenuation = massAttenuation
            };
            return body;
        }

        protected override void SyncDimensions()
        {
            if (Body is AttenuatorBody body)
            {
                body.HalfExtents = HalfExtentsFromScale();
                body.Density = density;
            }
        }
    }
}
