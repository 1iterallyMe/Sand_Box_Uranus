using SandboxUranus.Core;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.View
{
    /// <summary>
    /// Базовый визуальный объект сцены. Связывает трансформ с физическим телом ядра.
    /// Новый тип объекта = наследник SimObject + наследник SimBody.
    /// </summary>
    public abstract class SimObject : MonoBehaviour
    {
        public string displayName = "Object";
        public abstract BodyKind Kind { get; }

        public SimBody Body { get; private set; }
        public bool IsSelected { get; private set; }

        public virtual bool SupportsDensity => false;
        public virtual bool SupportsMagnet => false;
        public virtual float Density
        {
            get => 0f;
            set { }
        }

        public virtual float MagnetStrength
        {
            get => 0f;
            set { }
        }

        public float SizeMultiplier { get; private set; } = 1f;

        protected Vector3 baseScale = Vector3.one;
        protected bool baseScaleCaptured;

        private Outline quickOutline;

        protected virtual void Awake()
        {
            CaptureBaseScale();
            quickOutline = GetComponent<Outline>();
            if (quickOutline != null)
            {
                quickOutline.enabled = false;
            }
        }

        protected void CaptureBaseScale()
        {
            if (baseScaleCaptured)
            {
                return;
            }
            baseScale = transform.localScale;
            baseScaleCaptured = true;
        }

        public abstract SimBody CreateBody();

        public void Bind(SimBody body)
        {
            Body = body;
            if (body != null)
            {
                body.Name = displayName;
                body.Enabled = isActiveAndEnabled;
            }
            ApplySize(SizeMultiplier);
            SyncTransform();
        }

        public void SyncTransform()
        {
            if (Body == null)
            {
                return;
            }
            Body.SetTransform(transform.position.ToSim(), transform.rotation.ToSim());
            // Выключенный объект иерархии не должен продолжать влиять на поток.
            Body.Enabled = isActiveAndEnabled;
            SyncDimensions();
        }

        /// <summary>Передача габаритов в математическое тело (после масштабирования).</summary>
        protected virtual void SyncDimensions()
        {
        }

        public void ApplySize(float multiplier)
        {
            CaptureBaseScale();
            SizeMultiplier = Mathf.Clamp(multiplier, 0.2f, 4f);
            transform.localScale = baseScale * SizeMultiplier;
            SyncDimensions();
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (quickOutline == null)
            {
                quickOutline = GetComponent<Outline>();
            }
            if (quickOutline != null)
            {
                quickOutline.enabled = selected;
            }
        }

        protected NVec3 HalfExtentsFromScale()
        {
            return new NVec3(baseScale.x * SizeMultiplier * 0.5f, baseScale.y * SizeMultiplier * 0.5f,
                baseScale.z * SizeMultiplier * 0.5f);
        }

        protected float RadiusFromScale()
        {
            return baseScale.x * SizeMultiplier * 0.5f;
        }
    }
}
