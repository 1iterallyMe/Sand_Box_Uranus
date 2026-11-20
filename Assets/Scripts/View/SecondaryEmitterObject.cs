using SandboxUranus.Core;
using UnityEngine;

namespace SandboxUranus.View
{
    /// <summary>Графитовый стержень: после критической дозы становится вторичным источником.</summary>
    public sealed class SecondaryEmitterObject : DosimeterObject
    {
        [SerializeField] private float emissionRate = 400f;
        [SerializeField] private float emissionPower = 30f;
        [SerializeField] private float emissionSpeed = 3.5f;
        [SerializeField] private float emissionLifetime = 2.5f;

        public override BodyKind Kind => BodyKind.SecondaryEmitter;
        protected override float RadiusFactor => 0.11f;
        protected override string ShellChildName => "Rod";

        public override SimBody CreateBody()
        {
            return new SecondaryEmitterBody
            {
                Radius = baseScale.x * SizeMultiplier * RadiusFactor,
                CriticalThreshold = criticalThreshold,
                Sensitivity = 1f,
                EmissionRate = emissionRate,
                EmissionPower = emissionPower,
                EmissionSpeed = emissionSpeed,
                EmissionLifetime = emissionLifetime
            };
        }
    }
}
