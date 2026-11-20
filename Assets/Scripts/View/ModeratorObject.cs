using SandboxUranus.Core;
using UnityEngine;

namespace SandboxUranus.View
{
    /// <summary>Газовый замедлитель: снижает скорость частиц внутри объёма.</summary>
    public sealed class ModeratorObject : SimObject
    {
        [SerializeField] private float gasDensity = 1.6f;

        public override BodyKind Kind => BodyKind.Moderator;
        public override bool SupportsDensity => true;

        public override float Density
        {
            get => gasDensity;
            set
            {
                gasDensity = Mathf.Clamp(value, 0.05f, 12f);
                if (Body is ModeratorBody body)
                {
                    body.GasDensity = gasDensity;
                }
            }
        }

        public override SimBody CreateBody()
        {
            return new ModeratorBody { Radius = baseScale.x * SizeMultiplier * 0.82f, GasDensity = gasDensity };
        }

        protected override void SyncDimensions()
        {
            if (Body is ModeratorBody body)
            {
                body.Radius = baseScale.x * SizeMultiplier * 0.82f;
                body.GasDensity = gasDensity;
            }
        }
    }
}
