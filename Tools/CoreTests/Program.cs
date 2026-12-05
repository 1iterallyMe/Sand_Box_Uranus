using System;
using SandboxUranus.Core;
using NVec3 = System.Numerics.Vector3;

internal static class Program
{
    private static int failures;

    private static void Check(string name, bool condition, string details)
    {
        Console.WriteLine($"{(condition ? "PASS" : "FAIL")}  {name}  {details}");
        if (!condition)
        {
            failures++;
        }
    }

    private static SimulationCore CreateCore()
    {
        SimulationSettings settings = SimulationSettings.Default;
        settings.Paused = false;
        settings.TimeScale = 1f;
        settings.DoseSensitivity = 0.25f;
        settings.IntensityCutoff = 0.0001f;
        SimulationCore core = new SimulationCore { Settings = settings };
        core.Emitter.Enabled = false;
        return core;
    }

    private static void TickSeconds(SimulationCore core, float seconds, float dt = 1f / 60f)
    {
        int steps = Math.Max(1, (int)(seconds / dt));
        for (int i = 0; i < steps; i++)
        {
            core.Tick(dt);
        }
    }

    private static void Main()
    {
        TestInverseSquare();
        TestExponentialAttenuation();
        TestMirrorReflection();
        TestMagnetDeflection();
        TestModeratorSlowing();
        TestShieldBlocking();
        TestSecondaryEmission();
        TestLifetimeVariation();
        TestShapeModes();
        TestSecondaryReset();

        Console.WriteLine(failures == 0 ? "ALL CORE TESTS PASSED" : $"{failures} CORE TEST(S) FAILED");
        Environment.Exit(failures == 0 ? 0 : 1);
    }

    private static void TestInverseSquare()
    {
        SimulationCore core = CreateCore();
        core.Emit(NVec3.Zero, NVec3.UnitZ, 10f, 30f, 5f);
        TickSeconds(core, 0.5f);
        Particle p = core.Particles[0];
        float distance = NVec3.Distance(p.Position, p.Origin);
        float expected = 30f / MathF.Max(0.0625f, distance * distance);
        Check("inverse-square intensity", Math.Abs(p.Intensity - expected) < 0.02f,
            $"d={distance:0.00} I={p.Intensity:0.000} expected={expected:0.000}");
    }

    private static void TestExponentialAttenuation()
    {
        const float density = 2.3f;
        const float massAttenuation = 0.35f;
        const float thickness = 1f;

        SimulationCore control = CreateCore();
        control.Emit(NVec3.Zero, NVec3.UnitZ, 10f, 10f, 5f);
        TickSeconds(control, 0.4f);

        SimulationCore blocked = CreateCore();
        AttenuatorBody block = new AttenuatorBody
        {
            HalfExtents = new NVec3(1f, 1f, thickness * 0.5f),
            Density = density,
            MassAttenuation = massAttenuation
        };
        blocked.AddBody(block);
        block.SetTransform(new NVec3(0f, 0f, 2f), System.Numerics.Quaternion.Identity);
        blocked.Emit(NVec3.Zero, NVec3.UnitZ, 10f, 10f, 5f);
        TickSeconds(blocked, 0.4f);

        float ratio = blocked.Particles[0].Intensity / control.Particles[0].Intensity;
        float expected = MathF.Exp(-density * massAttenuation * thickness);
        Check("exponential attenuation", Math.Abs(ratio - expected) < 0.06f,
            $"ratio={ratio:0.000} expected={expected:0.000}");
    }

    private static void TestMirrorReflection()
    {
        SimulationCore core = CreateCore();
        MirrorBody mirror = new MirrorBody
        {
            HalfExtents = new NVec3(2f, 2f, 0.05f),
            Reflectivity = 1f
        };
        core.AddBody(mirror);
        mirror.SetTransform(new NVec3(0f, 0f, 2f), System.Numerics.Quaternion.Identity);
        core.Emit(NVec3.Zero, NVec3.UnitZ, 10f, 10f, 5f);
        TickSeconds(core, 0.45f);
        Particle p = core.Particles[0];
        Check("mirror reflection", p.Direction.Z < -0.9f,
            $"dir=({p.Direction.X:0.00},{p.Direction.Y:0.00},{p.Direction.Z:0.00}) z={p.Position.Z:0.00}");
    }

    private static void TestMagnetDeflection()
    {
        SimulationCore core = CreateCore();
        MagnetBody magnet = new MagnetBody
        {
            Radius = 1.2f,
            FieldStrength = 5f,
            ChargeToMass = 2.5f,
            LocalFieldDirection = new NVec3(0f, 1f, 0f)
        };
        core.AddBody(magnet);
        magnet.SetTransform(new NVec3(0f, 0f, 1f), System.Numerics.Quaternion.Identity);
        core.Emit(NVec3.Zero, NVec3.UnitZ, 10f, 10f, 5f);
        TickSeconds(core, 0.2f);
        Particle p = core.Particles[0];
        Check("lorentz deflection", p.Direction.X < -0.05f,
            $"dir=({p.Direction.X:0.000},{p.Direction.Y:0.000},{p.Direction.Z:0.000})");
    }

    private static void TestModeratorSlowing()
    {
        SimulationCore core = CreateCore();
        ModeratorBody moderator = new ModeratorBody
        {
            Radius = 1.5f,
            GasDensity = 1.8f,
            SlowingCoefficient = 0.35f,
            MinimumSpeed = 1.5f
        };
        core.AddBody(moderator);
        moderator.SetTransform(new NVec3(0f, 0f, 1f), System.Numerics.Quaternion.Identity);
        core.Emit(new NVec3(0f, 0f, -0.4f), NVec3.UnitZ, 10f, 10f, 5f);
        TickSeconds(core, 0.12f);
        Particle p = core.Particles[0];
        Check("moderator slowing", p.Speed < 9.2f && p.Speed >= 1.5f,
            $"speed={p.Speed:0.000} posZ={p.Position.Z:0.00}");
    }

    private static void TestShieldBlocking()
    {
        SimulationCore core = CreateCore();
        ShieldBody shield = new ShieldBody { HalfExtents = new NVec3(2f, 2f, 0.1f) };
        core.AddBody(shield);
        shield.SetTransform(new NVec3(0f, 0f, 1f), System.Numerics.Quaternion.Identity);
        core.Emit(NVec3.Zero, NVec3.UnitZ, 10f, 10f, 5f);
        TickSeconds(core, 0.5f);
        Check("shield blocks flux", core.ActiveParticles == 0 && core.AbsorbedTotal == 1,
            $"particles={core.ActiveParticles} absorbed={core.AbsorbedTotal}");
    }

    private static void TestSecondaryEmission()
    {
        SimulationCore core = CreateCore();
        SecondaryEmitterBody rod = new SecondaryEmitterBody
        {
            Radius = 0.5f,
            CriticalThreshold = 5f,
            Sensitivity = 1f,
            EmissionRate = 120f,
            EmissionPower = 12f,
            EmissionSpeed = 4f,
            EmissionLifetime = 2f
        };
        core.AddBody(rod);
        rod.SetTransform(new NVec3(0f, 0f, 3f), System.Numerics.Quaternion.Identity);
        core.Emitter.Enabled = true;
        core.Emitter.Position = NVec3.Zero;
        core.Emitter.Direction = NVec3.UnitZ;
        core.Emitter.Shape = SourceShape.Beam;
        core.Emitter.Rate = 600f;
        core.Emitter.Speed = 10f;
        core.Emitter.Power = 50f;
        core.Emitter.Lifetime = 5f;

        TickSeconds(core, 0.5f);
        bool becameCritical = rod.IsCritical;
        int before = core.EmittedTotal;
        TickSeconds(core, 1f);
        int after = core.EmittedTotal;
        Check("secondary emission after critical dose", becameCritical && rod.Dose > 5f && after > before,
            $"dose={rod.Dose:0.0} critical={rod.IsCritical} emitted {before}->{after} active={core.ActiveParticles}");
    }

    private static void TestLifetimeVariation()
    {
        SimulationCore core = CreateCore();
        core.Emitter.Enabled = true;
        core.Emitter.Shape = SourceShape.Beam;
        core.Emitter.BeamJitterDegrees = 2f;
        core.Emitter.Rate = 500f;
        core.Emitter.Speed = 10f;
        core.Emitter.Lifetime = 3f;
        core.Emitter.LifetimeVariation = 0.5f;
        core.Emitter.Power = 10f;
        TickSeconds(core, 0.2f);
        float min = float.MaxValue;
        float max = 0f;
        foreach (Particle p in core.Particles)
        {
            min = Math.Min(min, p.Lifetime);
            max = Math.Max(max, p.Lifetime);
        }
        Check("random particle lifetime", core.ActiveParticles > 5 && max - min > 0.1f,
            "active=" + core.ActiveParticles + " lifetime=" + min.ToString("0.00") + ".." + max.ToString("0.00"));
    }

    private static void TestShapeModes()
    {
        CheckShape("omnidirectional", SourceShape.Omnidirectional, 0f, p => true);
        CheckShape("cone", SourceShape.Cone, 15f,
            p => NVec3.Dot(p.Direction, NVec3.UnitZ) > MathF.Cos(15f * MathF.PI / 180f) - 0.01f);
        CheckShape("beam", SourceShape.Beam, 5f,
            p => NVec3.Dot(p.Direction, NVec3.UnitZ) > MathF.Cos(5f * MathF.PI / 180f) - 0.01f);
    }

    private static void CheckShape(string name, SourceShape shape, float halfAngle, Func<Particle, bool> predicate)
    {
        SimulationCore core = CreateCore();
        core.Emitter.Enabled = true;
        core.Emitter.Position = NVec3.Zero;
        core.Emitter.Direction = NVec3.UnitZ;
        core.Emitter.Shape = shape;
        core.Emitter.ConeHalfAngleDegrees = halfAngle;
        core.Emitter.BeamJitterDegrees = halfAngle;
        core.Emitter.Rate = 1000f;
        core.Emitter.Speed = 10f;
        core.Emitter.Lifetime = 5f;
        core.Emitter.Power = 10f;
        TickSeconds(core, 0.2f);

        bool ok = core.ActiveParticles > 0;
        foreach (Particle p in core.Particles)
        {
            if (!predicate(p))
            {
                ok = false;
                break;
            }
        }
        Check("source shape " + name, ok, "active=" + core.ActiveParticles);
    }

    private static void TestSecondaryReset()
    {
        SimulationCore core = CreateCore();
        SecondaryEmitterBody rod = new SecondaryEmitterBody
        {
            Radius = 0.4f,
            CriticalThreshold = 1f,
            Sensitivity = 1f,
            EmissionRate = 120f,
            EmissionPower = 10f,
            EmissionSpeed = 4f,
            EmissionLifetime = 2f
        };
        core.AddBody(rod);
        rod.SetTransform(new NVec3(0f, 0f, 2f), System.Numerics.Quaternion.Identity);
        core.Emitter.Enabled = true;
        core.Emitter.Position = NVec3.Zero;
        core.Emitter.Direction = NVec3.UnitZ;
        core.Emitter.Shape = SourceShape.Beam;
        core.Emitter.Rate = 800f;
        core.Emitter.Speed = 12f;
        core.Emitter.Power = 60f;
        core.Emitter.Lifetime = 5f;
        TickSeconds(core, 0.5f);
        bool wasCritical = rod.IsCritical;

        core.Reset();
        Check("secondary emitter reset", wasCritical && !rod.IsCritical && rod.Dose <= 0.001f,
            "wasCritical=" + wasCritical + " dose=" + rod.Dose.ToString("0.000") + " critical=" + rod.IsCritical);
    }
}
