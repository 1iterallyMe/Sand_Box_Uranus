using SandboxUranus.Core;
using SandboxUranus.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SandboxUranus.UI
{
    /// <summary>
    /// UI-модуль: связывает готовые элементы Canvas с SimulationRuntime через события.
    /// Ядро о UI ничего не знает, удаление Canvas не ломает симуляцию.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        [Header("Симуляция")]
        [SerializeField] private SimulationRuntime simulation;

        [Header("Информационная панель")]
        [SerializeField] private TMP_Text fpsText;
        [SerializeField] private TMP_Text loadText;
        [SerializeField] private TMP_Text particlesText;
        [SerializeField] private TMP_Text objectsText;

        [Header("Список сцен")]
        [SerializeField] private Button[] sceneButtons = new Button[0];

        [Header("Настройки излучателя")]
        [SerializeField] private Button omniButton;
        [SerializeField] private Button coneButton;
        [SerializeField] private Button beamButton;
        [SerializeField] private Slider rateSlider;
        [SerializeField] private TMP_Text rateValue;
        [SerializeField] private Slider speedSlider;
        [SerializeField] private TMP_Text speedValue;
        [SerializeField] private Slider lifetimeSlider;
        [SerializeField] private TMP_Text lifetimeValue;
        [SerializeField] private Slider powerSlider;
        [SerializeField] private TMP_Text powerValue;
        [SerializeField] private Slider coneSlider;
        [SerializeField] private TMP_Text coneValue;

        [Header("Настройки дозиметров")]
        [SerializeField] private Slider countSlider;
        [SerializeField] private TMP_Text countValue;
        [SerializeField] private Slider dosimeterSizeSlider;
        [SerializeField] private TMP_Text dosimeterSizeValue;
        [SerializeField] private Slider spacingSlider;
        [SerializeField] private TMP_Text spacingValue;

        [Header("Управление")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private TMP_Text pauseText;
        [SerializeField] private Button speedButton;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private Button restartButton;

        [Header("Свойства объекта")]
        [SerializeField] private GameObject propertiesPanel;
        [SerializeField] private TMP_Text propertiesTitle;
        [SerializeField] private GameObject densityRow;
        [SerializeField] private Slider densitySlider;
        [SerializeField] private TMP_Text densityValue;
        [SerializeField] private GameObject magnetRow;
        [SerializeField] private Slider magnetSlider;
        [SerializeField] private TMP_Text magnetValue;
        [SerializeField] private GameObject sizeRow;
        [SerializeField] private Slider sizeSlider;
        [SerializeField] private TMP_Text sizeValue;

        [Header("Отладка")]
        [Tooltip("F1 скрывает/показывает панели, не останавливая симуляцию.")]
        [SerializeField] private bool allowUiToggle = true;

        private static readonly float[] SpeedSteps = { 0.25f, 0.5f, 1f, 2f, 4f };
        private static readonly Color ButtonActive = new Color(0.16f, 0.55f, 0.85f, 0.95f);
        private static readonly Color ButtonIdle = new Color(0.16f, 0.19f, 0.23f, 0.95f);

        private int speedIndex = 2;
        private bool subscribed;
        private GameObject[] panels = new GameObject[0];
        private bool panelsVisible = true;

        private void Awake()
        {
            if (simulation == null)
            {
                simulation = FindFirstObjectByType<SimulationRuntime>();
            }
            if (simulation == null)
            {
                Debug.LogError("[Sandbox] UIManager: SimulationRuntime не найден. UI отключён, симуляция продолжает работать.");
                enabled = false;
                return;
            }

            CachePanels();

            if (sceneButtons != null)
            {
                for (int i = 0; i < sceneButtons.Length; i++)
                {
                    int index = i;
                    Button button = sceneButtons[i];
                    if (button != null)
                    {
                        button.onClick.AddListener(() => OnSceneButtonPressed(index));
                    }
                }
            }


            BindButton(omniButton, () => SetShape(SourceShape.Omnidirectional));
            BindButton(coneButton, () => SetShape(SourceShape.Cone));
            BindButton(beamButton, () => SetShape(SourceShape.Beam));
            BindButton(pauseButton, OnPausePressed);
            BindButton(speedButton, OnSpeedPressed);
            BindButton(restartButton, OnRestartPressed);

            ConfigureSlider(rateSlider, 0f, 1500f);
            ConfigureSlider(speedSlider, 0.5f, 40f);
            ConfigureSlider(lifetimeSlider, 0.5f, 20f);
            ConfigureSlider(powerSlider, 1f, 120f);
            ConfigureSlider(coneSlider, 0.5f, 90f);
            ConfigureSlider(countSlider, 1f, 8f);
            ConfigureSlider(dosimeterSizeSlider, 0.4f, 2f);
            ConfigureSlider(spacingSlider, 1.2f, 6f);
            ConfigureSlider(densitySlider, 0.05f, 10f);
            ConfigureSlider(magnetSlider, 0f, 30f);
            ConfigureSlider(sizeSlider, 0.2f, 3f);

            BindSlider(rateSlider, OnRateChanged);
            BindSlider(speedSlider, OnEmissionSpeedChanged);
            BindSlider(lifetimeSlider, OnLifetimeChanged);
            BindSlider(powerSlider, OnPowerChanged);
            BindSlider(coneSlider, OnConeChanged);
            BindSlider(countSlider, OnCountChanged);
            BindSlider(dosimeterSizeSlider, OnDosimeterSizeChanged);
            BindSlider(spacingSlider, OnSpacingChanged);
            BindSlider(densitySlider, OnDensityChanged);
            BindSlider(magnetSlider, OnMagnetChanged);
            BindSlider(sizeSlider, OnSizeChanged);
        }

        private void Start()
        {
            if (simulation == null || subscribed)
            {
                return;
            }

            simulation.StatsChanged += OnStats;
            simulation.SelectionChanged += OnSelectionChanged;
            simulation.SceneChanged += OnSceneChanged;
            simulation.DosimeterSettingsChanged += OnDosimeterSettingsChanged;
            subscribed = true;

            UpdateSceneButtons(simulation.ActiveSceneIndex);
            SyncEmitterControls();
            SyncDosimeterControls();
            RefreshControlLabels();
            OnSelectionChanged(-1, string.Empty, string.Empty);
        }

        private void Update()
        {
            if (!allowUiToggle || Keyboard.current == null || !Keyboard.current.f1Key.wasPressedThisFrame)
            {
                return;
            }

            panelsVisible = !panelsVisible;
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] != null)
                {
                    panels[i].SetActive(panelsVisible);
                }
            }

            if (panelsVisible)
            {
                OnSelectionChanged(simulation != null ? simulation.SelectedObjectId : -1,
                    simulation != null ? simulation.SelectedName : string.Empty,
                    simulation != null ? simulation.SelectedKind : string.Empty);
            }
        }

        private void OnDestroy()
        {
            if (!subscribed || simulation == null)
            {
                return;
            }
            simulation.StatsChanged -= OnStats;
            simulation.SelectionChanged -= OnSelectionChanged;
            simulation.SceneChanged -= OnSceneChanged;
            simulation.DosimeterSettingsChanged -= OnDosimeterSettingsChanged;
            subscribed = false;
        }

        private void CachePanels()
        {
            int count = transform.childCount;
            panels = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                panels[i] = transform.GetChild(i).gameObject;
            }
        }

        private static void BindButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private static void BindSlider(Slider slider, UnityEngine.Events.UnityAction<float> action)
        {
            if (slider != null)
            {
                slider.onValueChanged.AddListener(action);
            }
        }

        private static void ConfigureSlider(Slider slider, float min, float max)
        {
            if (slider == null)
            {
                return;
            }
            slider.minValue = min;
            slider.maxValue = max;
        }

        private static void SetText(TMP_Text label, string value)
        {
            if (label != null)
            {
                label.text = value;
            }
        }

        /// <summary>Нажатие кнопки сцены: 0 — бетон, 1 — зеркало/магнит, 2 — вторичная эмиссия.</summary>
        private void OnSceneButtonPressed(int index)
        {
            if (simulation == null || index < 0 || index >= simulation.SceneNames.Count)
            {
                return;
            }

            if (index == simulation.ActiveSceneIndex)
            {
                return;
            }

            simulation.LoadScene(index);
        }

        /// <summary>Подсвечивает кнопку активной сцены.</summary>
        private void UpdateSceneButtons(int activeIndex)
        {
            if (sceneButtons == null)
            {
                return;
            }

            for (int i = 0; i < sceneButtons.Length; i++)
            {
                Button button = sceneButtons[i];
                if (button == null || button.targetGraphic == null)
                {
                    continue;
                }

                button.targetGraphic.color = i == activeIndex ? ButtonActive : ButtonIdle;
            }
        }

        private void OnSceneChanged(int index)
        {
            UpdateSceneButtons(index);
            SyncEmitterControls();
            SyncDosimeterControls();
            RefreshControlLabels();
            OnSelectionChanged(-1, string.Empty, string.Empty);
        }

        private void OnDosimeterSettingsChanged()
        {
            SyncDosimeterControls();
        }

        private void SetShape(SourceShape shape)
        {
            if (simulation == null)
            {
                return;
            }
            simulation.EmitterShape = shape;
            UpdateShapeButtons();
        }

        private void SyncEmitterControls()
        {
            if (simulation == null)
            {
                return;
            }

            if (rateSlider != null) rateSlider.SetValueWithoutNotify(simulation.EmissionRate);
            if (speedSlider != null) speedSlider.SetValueWithoutNotify(simulation.ParticleSpeed);
            if (lifetimeSlider != null) lifetimeSlider.SetValueWithoutNotify(simulation.ParticleLifetime);
            if (powerSlider != null) powerSlider.SetValueWithoutNotify(simulation.SourcePower);
            if (coneSlider != null) coneSlider.SetValueWithoutNotify(simulation.ConeAngle);

            SetText(rateValue, simulation.EmissionRate.ToString("0"));
            SetText(speedValue, simulation.ParticleSpeed.ToString("0.0"));
            SetText(lifetimeValue, simulation.ParticleLifetime.ToString("0.0"));
            SetText(powerValue, simulation.SourcePower.ToString("0"));
            SetText(coneValue, simulation.ConeAngle.ToString("0.0"));

            UpdateShapeButtons();
        }

        private void SyncDosimeterControls()
        {
            if (simulation == null)
            {
                return;
            }

            bool hasGroup = simulation.HasDosimeterGroup;
            int capacity = Mathf.Max(1, simulation.DosimeterCapacity);

            if (countSlider != null)
            {
                countSlider.interactable = hasGroup;
                countSlider.maxValue = capacity;
                countSlider.SetValueWithoutNotify(Mathf.Clamp(simulation.DosimeterCount, 1, capacity));
            }
            SetText(countValue, hasGroup ? simulation.DosimeterCount.ToString("0") : "нет поля");

            if (dosimeterSizeSlider != null)
            {
                dosimeterSizeSlider.interactable = hasGroup;
                dosimeterSizeSlider.SetValueWithoutNotify(simulation.DosimeterSize);
            }
            SetText(dosimeterSizeValue, simulation.DosimeterSize.ToString("0.0"));

            if (spacingSlider != null)
            {
                spacingSlider.interactable = hasGroup;
                spacingSlider.SetValueWithoutNotify(simulation.DosimeterSpacing);
            }
            SetText(spacingValue, hasGroup ? simulation.DosimeterSpacing.ToString("0.0") : "нет поля");
        }

        private void RefreshControlLabels()
        {
            if (simulation == null)
            {
                return;
            }

            SetText(pauseText, simulation.Paused ? "Продолжить" : "Пауза");
            SetText(speedText, "Скорость x" + simulation.TimeScale.ToString("0.##"));

            // Синхронизируем индекс скорости с фактическим значением.
            for (int i = 0; i < SpeedSteps.Length; i++)
            {
                if (Mathf.Approximately(SpeedSteps[i], simulation.TimeScale))
                {
                    speedIndex = i;
                    break;
                }
            }

            UpdateShapeButtons();
        }

        private void UpdateShapeButtons()
        {
            if (simulation == null)
            {
                return;
            }
            SetButtonActive(omniButton, simulation.EmitterShape == SourceShape.Omnidirectional);
            SetButtonActive(coneButton, simulation.EmitterShape == SourceShape.Cone);
            SetButtonActive(beamButton, simulation.EmitterShape == SourceShape.Beam);
        }

        private static void SetButtonActive(Button button, bool active)
        {
            if (button == null || button.targetGraphic == null)
            {
                return;
            }
            button.targetGraphic.color = active ? ButtonActive : ButtonIdle;
        }

        private void OnStats(SimulationStats stats)
        {
            SetText(fpsText, "FPS: " + stats.Fps.ToString("0") + "   Ядро: " +
                stats.SimulationMilliseconds.ToString("0.0") + " мс");

            string cpu = stats.CpuLoadValid ? stats.CpuLoadPercent.ToString("0") + "%" : "н/д";
            string gpu = stats.GpuLoadValid ? stats.GpuLoadPercent.ToString("0") + "%" : "н/д";
            SetText(loadText, "CPU: " + cpu + "   GPU: " + gpu);

            SetText(particlesText, "Частиц: " + stats.ActiveParticles + " / " + stats.ParticleCapacity);
            SetText(objectsText, "Объектов: " + stats.ObjectCount + "   Преград: " + stats.BarrierCount);
        }

        private void OnSelectionChanged(int id, string name, string kind)
        {
            bool hasSelection = simulation != null && id >= 0 && panelsVisible;
            if (propertiesPanel != null)
            {
                propertiesPanel.SetActive(hasSelection);
            }
            if (!hasSelection)
            {
                return;
            }

            SetText(propertiesTitle, name + "  [" + kind + "]");

            bool showDensity = simulation.HasDensity;
            if (densityRow != null) densityRow.SetActive(showDensity);
            if (showDensity)
            {
                if (densitySlider != null) densitySlider.SetValueWithoutNotify(simulation.SelectedDensity);
                SetText(densityValue, simulation.SelectedDensity.ToString("0.00"));
            }

            bool showMagnet = simulation.HasMagnet;
            if (magnetRow != null) magnetRow.SetActive(showMagnet);
            if (showMagnet)
            {
                if (magnetSlider != null) magnetSlider.SetValueWithoutNotify(simulation.SelectedMagnetStrength);
                SetText(magnetValue, simulation.SelectedMagnetStrength.ToString("0.00"));
            }

            if (sizeRow != null) sizeRow.SetActive(true);
            if (sizeSlider != null) sizeSlider.SetValueWithoutNotify(simulation.SelectedSize);
            SetText(sizeValue, simulation.SelectedSize.ToString("0.00"));
        }

        private void OnRateChanged(float value)
        {
            if (simulation != null) simulation.EmissionRate = value;
            SetText(rateValue, value.ToString("0"));
        }

        private void OnEmissionSpeedChanged(float value)
        {
            if (simulation != null) simulation.ParticleSpeed = value;
            SetText(speedValue, value.ToString("0.0"));
        }

        private void OnLifetimeChanged(float value)
        {
            if (simulation != null) simulation.ParticleLifetime = value;
            SetText(lifetimeValue, value.ToString("0.0"));
        }

        private void OnPowerChanged(float value)
        {
            if (simulation != null) simulation.SourcePower = value;
            SetText(powerValue, value.ToString("0"));
        }

        private void OnConeChanged(float value)
        {
            if (simulation != null) simulation.ConeAngle = value;
            SetText(coneValue, value.ToString("0.0"));
        }

        private void OnCountChanged(float value)
        {
            if (simulation == null)
            {
                return;
            }
            if (!simulation.HasDosimeterGroup)
            {
                SetText(countValue, "нет поля");
                return;
            }
            simulation.DosimeterCount = Mathf.RoundToInt(value);
            SetText(countValue, simulation.DosimeterCount.ToString("0"));
        }

        private void OnDosimeterSizeChanged(float value)
        {
            if (simulation != null) simulation.DosimeterSize = value;
            SetText(dosimeterSizeValue, value.ToString("0.0"));
        }

        private void OnSpacingChanged(float value)
        {
            if (simulation == null)
            {
                return;
            }
            if (!simulation.HasDosimeterGroup)
            {
                SetText(spacingValue, "нет поля");
                return;
            }
            simulation.DosimeterSpacing = value;
            SetText(spacingValue, value.ToString("0.0"));
        }

        private void OnPausePressed()
        {
            if (simulation == null)
            {
                return;
            }
            simulation.Paused = !simulation.Paused;
            SetText(pauseText, simulation.Paused ? "Продолжить" : "Пауза");
        }

        private void OnSpeedPressed()
        {
            if (simulation == null)
            {
                return;
            }
            speedIndex = (speedIndex + 1) % SpeedSteps.Length;
            simulation.TimeScale = SpeedSteps[speedIndex];
            SetText(speedText, "Скорость x" + SpeedSteps[speedIndex].ToString("0.##"));
        }

        private void OnRestartPressed()
        {
            if (simulation != null)
            {
                simulation.LoadScene(simulation.ActiveSceneIndex);
            }
        }

        private void OnDensityChanged(float value)
        {
            if (simulation != null) simulation.SelectedDensity = value;
            SetText(densityValue, value.ToString("0.00"));
        }

        private void OnMagnetChanged(float value)
        {
            if (simulation != null) simulation.SelectedMagnetStrength = value;
            SetText(magnetValue, value.ToString("0.00"));
        }

        private void OnSizeChanged(float value)
        {
            if (simulation != null) simulation.SelectedSize = value;
            SetText(sizeValue, value.ToString("0.00"));
        }
    }
}
