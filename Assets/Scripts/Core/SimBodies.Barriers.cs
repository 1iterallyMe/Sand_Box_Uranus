using System;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.Core
{
    /// <summary>Глухая преграда: полностью блокирует поток.</summary>
    public sealed class ShieldBody : BoxBody
    {
        public override BodyKind Kind => BodyKind.Shield;
        public override bool IsBarrier => true;

        public override BodyReaction Apply(ISimulationWorld world, ref Particle particle, in BodyHit hit,
            out float travelDistance)
        {
            travelDistance = hit.Distance;
            return BodyReaction.Absorbed;
        }
    }

    /// <summary>
    /// Настраиваемая преграда: интенсивность падает по экспоненте I = I0 * exp(-rho * mu * d),
    /// где rho — плотность, mu — массовый коэффициент ослабления, d — пройденный внутри путь.
    /// Ослабление накапливается по подшагам, поэтому толщина и плотность влияют напрямую.
    /// </summary>
    public sealed class AttenuatorBody : BoxBody
    {
        public float Density = 2.3f;
        public float MassAttenuation = 0.35f;

        public override BodyKind Kind => BodyKind.Attenuator;
        public override bool IsBarrier => false;

        public override void ApplyVolumeEffect(ISimulationWorld world, ref Particle particle, float stepDistance)
        {
            if (!Enabled || !Contains(particle.Position))
            {
                return;
            }

            float transmission = MathF.Exp(-MathF.Max(0.01f, Density) * MassAttenuation * stepDistance);
            particle.Attenuation *= transmission;
            if (particle.Power * particle.Attenuation <= world.Settings.IntensityCutoff)
            {
                particle.Alive = false;
            }
        }
    }

    /// <summary>Зеркало: отражает поток по закону угол падения = угол отражения.</summary>
    public sealed class MirrorBody : BoxBody
    {
        public float Reflectivity = 0.98f;

        public override BodyKind Kind => BodyKind.Mirror;
        public override bool IsBarrier => true;

        public override BodyReaction Apply(ISimulationWorld world, ref Particle particle, in BodyHit hit,
            out float travelDistance)
        {
            travelDistance = hit.Distance;
            particle.Attenuation *= MathF.Max(0f, Reflectivity);
            return BodyReaction.Reflected;
        }
    }
}
