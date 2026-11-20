using SandboxUranus.Core;
using UnityEngine;

namespace SandboxUranus.View
{
    /// <summary>
    /// Раскладка группы пользовательских дозиметров по кольцу: количество, размер и расстояние.
    /// Новые объекты не создаются — включаются и расставляются уже существующие дозиметры.
    /// Demo-дозиметры сцены в эту группу не входят и ползунками не затрагиваются.
    /// </summary>
    public sealed class DosimeterGroupController : MonoBehaviour
    {
        [SerializeField] private DosimeterObject[] dosimeters = new DosimeterObject[0];
        [SerializeField] private Vector3 center = new Vector3(0f, 1.2f, 0.6f);
        [SerializeField] private int count = 6;
        [SerializeField] private float size = 1f;
        [SerializeField] private float spacing = 3.3f;

        public int Count
        {
            get => count;
            set
            {
                count = Mathf.Clamp(value, 1, Mathf.Max(1, dosimeters.Length));
                Apply();
            }
        }

        public int Capacity => dosimeters != null ? dosimeters.Length : 0;

        public bool HasDosimeters => dosimeters != null && dosimeters.Length > 0;

        public float Size
        {
            get => size;
            set
            {
                size = Mathf.Clamp(value, 0.4f, 2f);
                Apply();
            }
        }

        public float Spacing
        {
            get => spacing;
            set
            {
                spacing = Mathf.Clamp(value, 1.2f, 6f);
                Apply();
            }
        }

        /// <summary>Применить все три параметра одним вызовом (из фасада симуляции).</summary>
        public void Configure(int newCount, float newSize, float newSpacing)
        {
            count = Mathf.Clamp(newCount, 1, Mathf.Max(1, dosimeters.Length));
            size = Mathf.Clamp(newSize, 0.4f, 2f);
            spacing = Mathf.Clamp(newSpacing, 1.2f, 6f);
            Apply();
        }

        private void Awake()
        {
            Apply();
        }

        /// <summary>Ставит дозиметры кольцом вокруг центра группы.</summary>
        public void Apply()
        {
            if (dosimeters == null || dosimeters.Length == 0)
            {
                return;
            }

            int visible = Mathf.Clamp(count, 1, dosimeters.Length);
            for (int i = 0; i < dosimeters.Length; i++)
            {
                DosimeterObject dosimeter = dosimeters[i];
                if (dosimeter == null)
                {
                    continue;
                }

                bool active = i < visible;
                bool wasActive = dosimeter.gameObject.activeSelf;
                if (active && !wasActive)
                {
                    // Ползунок «Количество» как бы создаёт дозиметр: новая сфера
                    // начинает накапливать дозу с нуля, а не с прошлого показания.
                    DosimeterBody body = dosimeter.Dosimeter;
                    if (body != null)
                    {
                        body.ResetDose();
                    }
                }
                dosimeter.gameObject.SetActive(active);
                if (!active)
                {
                    continue;
                }

                float angle = i * Mathf.PI * 2f / visible;
                dosimeter.transform.localPosition = center +
                    new Vector3(Mathf.Cos(angle) * spacing, 0f, Mathf.Sin(angle) * spacing);
                dosimeter.ApplySize(size);
            }
        }
    }
}
