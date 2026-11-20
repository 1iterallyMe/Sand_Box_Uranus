using SandboxUranus.Core;
using UnityEngine;

namespace SandboxUranus.View
{
    /// <summary>
    /// Дозиметр: цвет корпуса плавно меняется по градиенту накопленной дозы.
    /// Материал не копируется — цвет пишется через MaterialPropertyBlock.
    /// </summary>
    public class DosimeterObject : SimObject
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color ColdColor = new Color(0.35f, 0.95f, 0.45f);
        private static readonly Color WarmColor = new Color(1f, 0.85f, 0.2f);
        private static readonly Color HotColor = new Color(1f, 0.2f, 0.15f);

        [SerializeField] protected float criticalThreshold = 30f;
        [SerializeField] private Renderer shellRenderer;

        private MaterialPropertyBlock propertyBlock;

        public override BodyKind Kind => BodyKind.Dosimeter;
        public DosimeterBody Dosimeter => Body as DosimeterBody;
        public float Dose01 => Dosimeter != null ? Dosimeter.Dose01 : 0f;
        public bool IsCritical => Dosimeter != null && Dosimeter.IsCritical;

        protected override void Awake()
        {
            base.Awake();
            ResolveVisuals();
        }
        /// <summary>Имя дочернего меша-корпуса. У графитового стержня это Rod.</summary>
        protected virtual string ShellChildName => "Shell";

        /// <summary>Находит дочерний рендерер корпуса (префаб уже в сцене).</summary>
        private void ResolveVisuals()
        {
            if (shellRenderer == null)
            {
                shellRenderer = FindRenderer(ShellChildName);
            }
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }
        }

        private Renderer FindRenderer(string childName)
        {
            Transform child = transform.Find(childName);
            if (child != null)
            {
                Renderer direct = child.GetComponent<Renderer>();
                if (direct != null)
                {
                    return direct;
                }
            }

            // Страховка для нестандартных префабов: берём первый меш, кроме подставки.
            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].transform.name != "Stand")
                {
                    return all[i];
                }
            }
            return null;
        }

        public float CriticalThreshold
        {
            get => criticalThreshold;
            set
            {
                criticalThreshold = Mathf.Max(0.1f, value);
                if (Body is DosimeterBody body)
                {
                    body.CriticalThreshold = criticalThreshold;
                }
            }
        }

        protected virtual float RadiusFactor => 0.5f;

        public override SimBody CreateBody()
        {
            return new DosimeterBody
            {
                Radius = baseScale.x * SizeMultiplier * RadiusFactor,
                CriticalThreshold = criticalThreshold,
                Sensitivity = 1f
            };
        }

        protected override void SyncDimensions()
        {
            if (Body is DosimeterBody body)
            {
                body.Radius = baseScale.x * SizeMultiplier * RadiusFactor;
            }
        }

        private float displayedDose01;

        private void Update()
        {
            if (shellRenderer == null)
            {
                return;
            }

            // Плавная визуализация: даже если доза пришла большим шагом, цвет догоняет её.
            float target = Dose01;
            float blend = 1f - Mathf.Exp(-8f * Mathf.Max(0f, Time.deltaTime));
            displayedDose01 = Mathf.Lerp(displayedDose01, target, blend);
            UpdateVisual(displayedDose01);
        }

        private void UpdateVisual(float dose01)
        {
            Color color = dose01 < 0.5f
                ? Color.Lerp(ColdColor, WarmColor, dose01 * 2f)
                : Color.Lerp(WarmColor, HotColor, (dose01 - 0.5f) * 2f);
            Color emission = color * (0.3f + dose01 * 2.2f);
            ApplyColor(shellRenderer, color, emission);
        }

        private void ApplyColor(Renderer target, Color color, Color emission)
        {
            if (target == null)
            {
                return;
            }
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }
            target.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorId, color);
            propertyBlock.SetColor(EmissionColorId, emission);
            target.SetPropertyBlock(propertyBlock);
        }
    }
}
