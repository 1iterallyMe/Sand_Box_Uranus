using System.Collections.Generic;
using SandboxUranus.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SandboxUranus.View
{
    /// <summary>
    /// Инстансинг частиц излучения. Встроенные системы частиц не используются:
    /// каждая частица — отдельный физический объект ядра, отрисовка — GPU instancing.
    /// Меш и материал назначаются ассетами в Edit Mode (запекание сцены),
    /// поэтому в Play Mode ничего не создаётся.
    /// </summary>
    public sealed class ParticleInstancedRenderer : MonoBehaviour
    {
        private const int BatchSize = 1023;

        [SerializeField] private Mesh particleMesh;
        [SerializeField] private Material particleMaterial;

        private Matrix4x4[] matrices;
        private RenderParams renderParams;
        private bool ready;

        public int Capacity { get; private set; }
        public int LastRenderedCount { get; private set; }
        public bool IsReady => ready;

        public void Initialize(int capacity)
        {
            Capacity = Mathf.Clamp(capacity, BatchSize, 60000);
            matrices = new Matrix4x4[Capacity];
            ready = false;

            if (particleMesh == null || particleMaterial == null)
            {
                Debug.LogWarning("[Sandbox] ParticleInstancedRenderer: меш и/или материал не назначены. " +
                                 "Запустите SandBox → Bake Simulation Scene (Edit Mode).");
                return;
            }

            renderParams = new RenderParams(particleMaterial)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
                reflectionProbeUsage = ReflectionProbeUsage.Off
            };
            ready = true;
        }

        public void Render(IReadOnlyList<Particle> particles)
        {
            if (!ready || matrices == null || particles == null || particles.Count == 0)
            {
                LastRenderedCount = 0;
                return;
            }

            int count = Mathf.Min(particles.Count, matrices.Length);
            for (int i = 0; i < count; i++)
            {
                Particle particle = particles[i];
                float intensity01 = Mathf.Clamp01(particle.Intensity / Mathf.Max(0.001f, particle.Power));
                float life01 = Mathf.Clamp01(1f - particle.Age / Mathf.Max(0.001f, particle.Lifetime));
                float scale = Mathf.Lerp(0.05f, 0.14f, intensity01) * (0.6f + 0.4f * life01);
                Vector3 position = new Vector3(particle.Position.X, particle.Position.Y, particle.Position.Z);
                Vector3 direction = new Vector3(particle.Direction.X, particle.Direction.Y, particle.Direction.Z);
                Quaternion rotation = direction.sqrMagnitude > 0.0001f
                    ? Quaternion.LookRotation(direction)
                    : Quaternion.identity;
                matrices[i] = Matrix4x4.TRS(position, rotation, Vector3.one * scale);
            }

            LastRenderedCount = count;
            for (int start = 0; start < count; start += BatchSize)
            {
                int batch = Mathf.Min(BatchSize, count - start);
                Graphics.RenderMeshInstanced(renderParams, particleMesh, 0, matrices, batch, start);
            }
        }
    }
}
