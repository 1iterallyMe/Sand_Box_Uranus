using SandboxUranus.Core;
using UnityEngine;

namespace SandboxUranus.View
{
    /// <summary>Параметры излучателя, зашитые в запечённый пресет сцены.</summary>
    [System.Serializable]
    public struct EmitterConfig
    {
        public SourceShape Shape;
        public float Rate;
        public float Speed;
        public float Lifetime;
        public float LifetimeVariation;
        public float Power;
        public float ConeAngle;

        public static EmitterConfig Default => new EmitterConfig
        {
            Shape = SourceShape.Cone,
            Rate = 220f,
            Speed = 8f,
            Lifetime = 5f,
            LifetimeVariation = 0.35f,
            Power = 45f,
            ConeAngle = 9f
        };
    }

    /// <summary>
    /// Данные запечённой сцены-пресета (камера и параметры излучателя).
    /// Заполняется редакторным инструментом SandBox → Bake Simulation Scene,
    /// поэтому параметры можно менять прямо в инспекторе, без запуска игры.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PresetSceneInfo : MonoBehaviour
    {
        public string displayName = "Scene";
        public Vector3 cameraPosition = new Vector3(0f, 5.2f, -13f);
        public Vector3 cameraEuler = new Vector3(12f, 0f, 0f);

        [Header("Расчёт сцены")]
        [Tooltip("Чувствительность дозиметров: больше = быстрее набирается доза.")]
        public float doseSensitivity = 2f;

        [Tooltip("Порог интенсивности, ниже которого частица считается поглощённой.")]
        public float intensityCutoff = 0.003f;

        [Tooltip("Максимальный шаг трассировки в метрах.")]
        public float substepDistance = 0.12f;

        [Tooltip("Базовый множитель размера пользовательского поля дозиметров; demo-дозиметры фиксированы.")]
        public float dosimeterSize = 1f;

        [Header("Излучатель")]
        public EmitterConfig emitterSettings = EmitterConfig.Default;
    }
}
