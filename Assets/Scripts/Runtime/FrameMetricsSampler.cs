using Unity.Profiling;
using UnityEngine;

namespace SandboxUranus.Runtime
{
    /// <summary>
    /// Реальные метрики кадра для информационной панели.
    /// Основной источник — FrameTimingManager (CPU main thread / GPU time),
    /// резервный — ProfilerRecorder. Никаких «синтетических» процентов:
    /// если платформа не отдаёт метрику, она помечается как недоступная.
    /// </summary>
    public sealed class FrameMetricsSampler
    {
        private readonly FrameTiming[] timings = new FrameTiming[1];
        private ProfilerRecorder cpuRecorder;
        private ProfilerRecorder gpuRecorder;
        private bool initialized;

        public float CpuMilliseconds { get; private set; }
        public float GpuMilliseconds { get; private set; }
        public bool CpuValid { get; private set; }
        public bool GpuValid { get; private set; }

        public void Initialize()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;

            try
            {
                cpuRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal,
                    "CPU Main Thread Frame Time", 30);
            }
            catch
            {
                cpuRecorder = default;
            }

            try
            {
                gpuRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render,
                    "GPU Frame Time", 30);
            }
            catch
            {
                gpuRecorder = default;
            }
        }

        /// <summary>Вызывать раз в кадр до чтения значений.</summary>
        public void Capture()
        {
            Initialize();

            CpuValid = false;
            GpuValid = false;
            CpuMilliseconds = 0f;
            GpuMilliseconds = 0f;

            // 1) FrameTimingManager — наиболее точный источник для CPU/GPU кадра.
            FrameTimingManager.CaptureFrameTimings();
            uint count = FrameTimingManager.GetLatestTimings(1, timings);
            if (count > 0)
            {
                double cpu = timings[0].cpuMainThreadFrameTime;
                double gpu = timings[0].gpuFrameTime;
                if (cpu > 0.0)
                {
                    CpuMilliseconds = (float)cpu;
                    CpuValid = true;
                }
                if (gpu > 0.0)
                {
                    GpuMilliseconds = (float)gpu;
                    GpuValid = true;
                }
            }

            // 2) Резерв: профайлер-маркеры (значения в наносекундах).
            if (!CpuValid && cpuRecorder.Valid && cpuRecorder.Count > 0)
            {
                float value = cpuRecorder.LastValue * 0.000001f;
                if (value > 0f)
                {
                    CpuMilliseconds = value;
                    CpuValid = true;
                }
            }

            if (!GpuValid && gpuRecorder.Valid && gpuRecorder.Count > 0)
            {
                float value = gpuRecorder.LastValue * 0.000001f;
                if (value > 0f)
                {
                    GpuMilliseconds = value;
                    GpuValid = true;
                }
            }
        }

        public void Dispose()
        {
            if (cpuRecorder.Valid)
            {
                cpuRecorder.Dispose();
            }
            if (gpuRecorder.Valid)
            {
                gpuRecorder.Dispose();
            }
            cpuRecorder = default;
            gpuRecorder = default;
            initialized = false;
        }
    }
}
