using System;
using System.Collections.Generic;
using SandboxUranus.Core;
using SandboxUranus.View;
using UnityEngine;

namespace SandboxUranus.Runtime
{
    /// <summary>
    /// Связующее звено между ядром и сценой: привязывает тела к объектам,
    /// передаёт трансформы, рисует частицы инстансингом и отдаёт статистику в UI.
    /// Ядро о Unity ничего не знает, UI знает только об этом классе и его событиях.
    /// </summary>
    public sealed class SimulationRuntime : MonoBehaviour, ISelectionSink
    {
        [Header("Ссылки сцены")]
        [SerializeField] private Transform sceneContainer;
        [SerializeField] private ParticleInstancedRenderer particleRenderer;
        [SerializeField] private SelectionController selectionController;
        [SerializeField] private ObjectDragController dragController;
        [SerializeField] private int maxParticles = 20000;

        [Header("Параметры расчёта")]
        [SerializeField] private float doseSensitivity = 2f;
        [SerializeField] private float intensityCutoff = 0.003f;
        [SerializeField] private float substepDistance = 0.12f;

        private SimulationCore core;
        private SceneBinding currentScene;
        private readonly List<SimObject> objects = new List<SimObject>(64);
        private readonly List<string> sceneNames = new List<string>(3);

        private bool paused;
        private float timeScale = 1f;
        private SourceShape emitterShape = SourceShape.Cone;
        private float emissionRate = 220f;
        private float particleSpeed = 8f;
        private float particleLifetime = 5f;
        private float lifetimeVariation = 0.35f;
        private float sourcePower = 45f;
        private float coneAngle = 8f;

        private SimObject selected;
        private int activeSceneIndex;
        private int activeObjectCount;

        private DosimeterGroupController dosimeterGroup;
        private int dosimeterCount = 6;
        private float dosimeterSize = 1f;
        private float dosimeterSpacing = 3.3f;

        private FrameMetricsSampler frameMetrics;
        private float smoothedFrameMs = 16.6f;
        private float statsTimer;

        public event Action<SimulationStats> StatsChanged;
        public event Action<int, string, string> SelectionChanged;
        public event Action<int> SceneChanged;
        public event Action DosimeterSettingsChanged;

        public IReadOnlyList<string> SceneNames => sceneNames;
        public int ActiveSceneIndex => activeSceneIndex;
        public int ParticleCount => core != null ? core.ActiveParticles : 0;
        public int ParticleCapacity => maxParticles;
        public int ObjectCount => activeObjectCount;
        public int BarrierCount => core != null ? core.BarrierCount : 0;
        public bool HasDosimeterGroup => dosimeterGroup != null && dosimeterGroup.HasDosimeters;
        public int DosimeterCapacity => HasDosimeterGroup ? dosimeterGroup.Capacity : dosimeterCount;
        public bool Paused
        {
            get => paused;
            set => paused = value;
        }

        public float TimeScale
        {
            get => timeScale;
            set => timeScale = Mathf.Clamp(value, 0.05f, 4f);
        }

        public SourceShape EmitterShape
        {
            get => emitterShape;
            set => emitterShape = value;
        }

        public float DoseSensitivity
        {
            get => doseSensitivity;
            set => doseSensitivity = Mathf.Clamp(value, 0.01f, 3f);
        }

        public float EmissionRate
        {
            get => emissionRate;
            set => emissionRate = Mathf.Clamp(value, 0f, 3000f);
        }

        public float ParticleSpeed
        {
            get => particleSpeed;
            set => particleSpeed = Mathf.Clamp(value, 0.5f, 40f);
        }

        public float ParticleLifetime
        {
            get => particleLifetime;
            set => particleLifetime = Mathf.Clamp(value, 0.5f, 20f);
        }

        public float SourcePower
        {
            get => sourcePower;
            set => sourcePower = Mathf.Clamp(value, 1f, 120f);
        }

        public float ConeAngle
        {
            get => coneAngle;
            set => coneAngle = Mathf.Clamp(value, 0.5f, 90f);
        }

        public SimObject SelectedObject => selected;
        public int SelectedObjectId => selected != null && selected.Body != null ? selected.Body.Id : -1;
        public string SelectedName => selected != null ? selected.displayName : string.Empty;
        public string SelectedKind => selected != null ? selected.Kind.ToString() : string.Empty;
        public bool HasDensity => selected != null && selected.SupportsDensity;
        public bool HasMagnet => selected != null && selected.SupportsMagnet;

        public float SelectedDensity
        {
            get => selected != null ? selected.Density : 0f;
            set
            {
                if (selected != null)
                {
                    selected.Density = value;
                }
            }
        }

        public float SelectedMagnetStrength
        {
            get => selected != null ? selected.MagnetStrength : 0f;
            set
            {
                if (selected != null)
                {
                    selected.MagnetStrength = value;
                }
            }
        }

        public float SelectedSize
        {
            get => selected != null ? selected.SizeMultiplier : 1f;
            set
            {
                if (selected != null)
                {
                    selected.ApplySize(value);
                }
            }
        }

        /// <summary>Количество активных дозиметров пользовательского поля (demo-дозиметры не входят).</summary>
        public int DosimeterCount
        {
            get => dosimeterCount;
            set
            {
                int clamped = Mathf.Clamp(value, 1, Mathf.Max(1, DosimeterCapacity));
                if (clamped == dosimeterCount)
                {
                    return;
                }
                dosimeterCount = clamped;
                ApplyDosimeterSettings();
            }
        }

        /// <summary>Размер дозиметров пользовательского поля; demo-дозиметры сохраняют масштаб сцены.</summary>
        public float DosimeterSize
        {
            get => dosimeterSize;
            set
            {
                float clamped = Mathf.Clamp(value, 0.4f, 2f);
                if (Mathf.Approximately(clamped, dosimeterSize))
                {
                    return;
                }
                dosimeterSize = clamped;
                ApplyDosimeterSettings();
            }
        }

        /// <summary>Радиус кольца пользовательских дозиметров.</summary>
        public float DosimeterSpacing
        {
            get => dosimeterSpacing;
            set
            {
                float clamped = Mathf.Clamp(value, 1.2f, 6f);
                if (Mathf.Approximately(clamped, dosimeterSpacing))
                {
                    return;
                }
                dosimeterSpacing = clamped;
                ApplyDosimeterSettings();
            }
        }

        /// <summary>Применяет настройки поля пользовательских дозиметров без остановки симуляции.</summary>
        private void ApplyDosimeterSettings()
        {
            if (dosimeterGroup != null)
            {
                dosimeterGroup.Configure(dosimeterCount, dosimeterSize, dosimeterSpacing);
            }

            DosimeterSettingsChanged?.Invoke();
        }

        private void Awake()
        {
            SimulationSettings settings = SimulationSettings.Default;
            settings.MaxParticles = maxParticles;
            settings.Seed = 2026;
            core = new SimulationCore { Settings = settings };

            if (sceneContainer == null)
            {
                sceneContainer = transform.Find("Scene Presets");
            }
            if (particleRenderer == null)
            {
                particleRenderer = GetComponentInChildren<ParticleInstancedRenderer>(true);
            }
            if (selectionController == null)
            {
                selectionController = GetComponentInChildren<SelectionController>(true);
            }
            if (dragController == null)
            {
                dragController = GetComponentInChildren<ObjectDragController>(true);
            }

            if (particleRenderer != null)
            {
                particleRenderer.Initialize(maxParticles);
            }
            if (selectionController != null)
            {
                selectionController.Initialize(this, Camera.main);
            }
            if (dragController != null)
            {
                dragController.Initialize(this, Camera.main);
            }

            frameMetrics = new FrameMetricsSampler();
            frameMetrics.Initialize();

            RefreshSceneNames();
            LoadScene(0);
        }

        private void Update()
        {
            if (core == null || currentScene == null)
            {
                return;
            }

            // Настройки кадра передаём в ядро (само оно время у Unity не читает).
            SimulationSettings settings = core.Settings;
            settings.Paused = paused;
            settings.TimeScale = timeScale;
            settings.DoseSensitivity = doseSensitivity;
            settings.MaxParticles = maxParticles;
            settings.IntensityCutoff = intensityCutoff;
            settings.SubstepDistance = substepDistance;
            core.Settings = settings;

            // Излучатель берёт позицию и направление у объекта сцены.
            RadiationSource emitter = core.Emitter;
            emitter.Shape = emitterShape;
            emitter.Rate = emissionRate;
            emitter.Speed = particleSpeed;
            emitter.Lifetime = particleLifetime;
            emitter.LifetimeVariation = lifetimeVariation;
            emitter.Power = sourcePower;
            emitter.ConeHalfAngleDegrees = coneAngle;
            // Для режима «луч» тот же регулятор задаёт расходимость.
            emitter.BeamJitterDegrees = Mathf.Clamp(coneAngle, 0.05f, 15f);
            if (currentScene.Emitter != null)
            {
                // У модельного излучателя сопло вынесено в дочерний Muzzle:
                // позиция источника = сопло, направление = forward сопла.
                Transform source = currentScene.Emitter;
                Transform muzzle = source.Find("Muzzle");
                if (muzzle != null)
                {
                    source = muzzle;
                }
                emitter.Position = source.position.ToSim();
                emitter.Direction = source.forward.ToSim();
            }

            activeObjectCount = 0;
            for (int i = 0; i < objects.Count; i++)
            {
                objects[i].SyncTransform();
                if (objects[i].gameObject.activeInHierarchy)
                {
                    activeObjectCount++;
                }
            }

            core.Tick(Time.deltaTime);

            if (particleRenderer != null)
            {
                particleRenderer.Render(core.Particles);
            }

            if (frameMetrics != null)
            {
                frameMetrics.Capture();
            }

            UpdateStats(Time.unscaledDeltaTime);
        }

        private void UpdateStats(float unscaledDelta)
        {
            smoothedFrameMs = Mathf.Lerp(smoothedFrameMs, Mathf.Max(0.01f, unscaledDelta * 1000f), 0.08f);
            statsTimer += unscaledDelta;
            if (statsTimer < 0.2f)
            {
                return;
            }
            statsTimer = 0f;

            float frameMs = Mathf.Max(0.01f, smoothedFrameMs);
            float simulationMs = core != null ? core.LastTickMilliseconds : 0f;

            float cpuMs = frameMetrics != null ? frameMetrics.CpuMilliseconds : 0f;
            float gpuMs = frameMetrics != null ? frameMetrics.GpuMilliseconds : 0f;
            bool cpuValid = frameMetrics != null && frameMetrics.CpuValid;
            bool gpuValid = frameMetrics != null && frameMetrics.GpuValid;

            float cpuPercent = cpuValid ? Mathf.Clamp01(cpuMs / frameMs) * 100f : 0f;
            float gpuPercent = gpuValid ? Mathf.Clamp01(gpuMs / frameMs) * 100f : 0f;

            StatsChanged?.Invoke(new SimulationStats
            {
                Fps = 1000f / frameMs,
                CpuLoadPercent = cpuPercent,
                GpuLoadPercent = gpuPercent,
                CpuFrameMilliseconds = cpuMs,
                GpuFrameMilliseconds = gpuMs,
                SimulationMilliseconds = simulationMs,
                CpuLoadValid = cpuValid,
                GpuLoadValid = gpuValid,
                ActiveParticles = core != null ? core.ActiveParticles : 0,
                ParticleCapacity = maxParticles,
                ObjectCount = activeObjectCount,
                BarrierCount = core != null ? core.BarrierCount : 0
            });
        }

        private void OnDestroy()
        {
            if (frameMetrics != null)
            {
                frameMetrics.Dispose();
            }
        }

        /// <summary>Включает нужный пресет и привязывает его объекты к ядру.</summary>
        public void LoadScene(int index)
        {
            if (sceneContainer == null)
            {
                Debug.LogError("[Sandbox] Не найден контейнер 'Scene Presets' в объекте Simulation.");
                return;
            }

            int count = sceneContainer.childCount;
            if (index < 0 || index >= count)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                sceneContainer.GetChild(i).gameObject.SetActive(i == index);
            }

            core.ClearBodies();
            core.Reset();
            objects.Clear();
            dosimeterGroup = null;

            currentScene = BindScene(sceneContainer.GetChild(index));
            doseSensitivity = currentScene.DoseSensitivity;
            intensityCutoff = currentScene.IntensityCutoff;
            substepDistance = currentScene.SubstepDistance;
            dosimeterSize = currentScene.DosimeterFieldSize;

            for (int i = 0; i < currentScene.Objects.Count; i++)
            {
                SimObject obj = currentScene.Objects[i];
                SimBody body = obj.CreateBody();
                core.AddBody(body);
                obj.Bind(body);
                objects.Add(obj);
            }

            dosimeterGroup = currentScene.DosimeterGroup;
            if (dosimeterGroup != null)
            {
                dosimeterCount = dosimeterGroup.Count;
                dosimeterSpacing = dosimeterGroup.Spacing;
                if (currentScene.DosimeterFieldSize <= 0f)
                {
                    dosimeterSize = dosimeterGroup.Size;
                }
            }

            activeSceneIndex = index;
            ApplyEmitterSettings(currentScene.EmitterSettings);
            ApplyDosimeterSettings();

            FrameCamera(currentScene);
            ClearSelection();
            SceneChanged?.Invoke(index);
        }

        public void RestartSimulation()
        {
            LoadScene(activeSceneIndex);
        }

        private void ApplyEmitterSettings(EmitterConfig config)
        {
            emitterShape = config.Shape;
            emissionRate = config.Rate;
            particleSpeed = config.Speed;
            particleLifetime = config.Lifetime;
            lifetimeVariation = config.LifetimeVariation > 0f
                ? Mathf.Clamp(config.LifetimeVariation, 0f, 0.9f)
                : 0.35f;
            sourcePower = config.Power;
            coneAngle = config.ConeAngle;
        }

        private void RefreshSceneNames()
        {
            sceneNames.Clear();
            if (sceneContainer == null)
            {
                return;
            }

            for (int i = 0; i < sceneContainer.childCount; i++)
            {
                Transform child = sceneContainer.GetChild(i);
                PresetSceneInfo info = child.GetComponent<PresetSceneInfo>();
                sceneNames.Add(info != null && !string.IsNullOrEmpty(info.displayName)
                    ? info.displayName
                    : child.name);
            }
        }

        /// <summary>Собирает объекты пресета и данные камеры/излучателя из PresetSceneInfo.</summary>
        private static SceneBinding BindScene(Transform root)
        {
            PresetSceneInfo info = root.GetComponent<PresetSceneInfo>();
            SceneBinding scene = new SceneBinding
            {
                Root = root.gameObject,
                Emitter = root.Find("Emitter"),
                EmitterSettings = info != null ? info.emitterSettings : EmitterConfig.Default,
                CameraPosition = info != null ? info.cameraPosition : Vector3.zero,
                CameraEuler = info != null ? info.cameraEuler : Vector3.zero,
                DoseSensitivity = info != null ? info.doseSensitivity : 2f,
                IntensityCutoff = info != null ? info.intensityCutoff : 0.003f,
                SubstepDistance = info != null ? info.substepDistance : 0.12f,
                DosimeterFieldSize = info != null ? info.dosimeterSize : 1f,
                DosimeterGroup = root.GetComponentInChildren<DosimeterGroupController>(true)
            };

            SimObject[] found = root.GetComponentsInChildren<SimObject>(true);
            for (int i = 0; i < found.Length; i++)
            {
                scene.Objects.Add(found[i]);
            }
            return scene;
        }

        private static void FrameCamera(SceneBinding scene)
        {
            Camera camera = Camera.main;
            if (camera == null || scene == null)
            {
                return;
            }

            camera.transform.position = scene.CameraPosition;
            camera.transform.rotation = Quaternion.Euler(scene.CameraEuler);
        }

        public void SelectObject(SimObject target)
        {
            if (selected == target)
            {
                return;
            }

            if (selected != null)
            {
                selected.SetSelected(false);
            }

            selected = target;
            if (selected != null)
            {
                selected.SetSelected(true);
            }

            SelectionChanged?.Invoke(SelectedObjectId, SelectedName, SelectedKind);
        }

        public void ClearSelection()
        {
            if (selected != null)
            {
                selected.SetSelected(false);
                selected = null;
            }
            SelectionChanged?.Invoke(-1, string.Empty, string.Empty);
        }

        /// <summary>Данные текущего пресета: корень, излучатель, камера, параметры потока.</summary>
        private sealed class SceneBinding
        {
            public GameObject Root;
            public Transform Emitter;
            public Vector3 CameraPosition;
            public Vector3 CameraEuler;
            public EmitterConfig EmitterSettings;
            public float DoseSensitivity;
            public float IntensityCutoff;
            public float SubstepDistance;
            public float DosimeterFieldSize;
            public DosimeterGroupController DosimeterGroup;
            public readonly List<SimObject> Objects = new List<SimObject>(64);
        }
    }
}
