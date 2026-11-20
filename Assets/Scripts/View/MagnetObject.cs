using SandboxUranus.Core;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace SandboxUranus.View
{
    /// <summary>
    /// Магнит: локальная область поля, которая искривляет траектории частиц
    /// по закону Лоренца. Сила поля регулируется из панели свойств.
    /// </summary>
    public sealed class MagnetObject : SimObject
    {
        [SerializeField] private float fieldStrength = 2.5f;

        public override BodyKind Kind => BodyKind.Magnet;
        public override bool SupportsMagnet => true;

        public override float MagnetStrength
        {
            get => fieldStrength;
            set
            {
                fieldStrength = Mathf.Clamp(value, 0f, 30f);
                if (Body is MagnetBody body)
                {
                    body.FieldStrength = fieldStrength;
                }
            }
        }

        public override SimBody CreateBody()
        {
            return new MagnetBody
            {
                Radius = FieldRadius(),
                FieldStrength = fieldStrength,
                LocalFieldDirection = FieldDirection()
            };
        }

        protected override void SyncDimensions()
        {
            if (Body is MagnetBody body)
            {
                body.Radius = FieldRadius();
                body.FieldStrength = fieldStrength;
                body.LocalFieldDirection = FieldDirection();
            }
        }

        /// <summary>Область поля немного больше корпуса, но сравнима с коллайдером.</summary>
        private float FieldRadius()
        {
            return baseScale.x * SizeMultiplier * 0.75f;
        }

        /// <summary>
        /// Локальная ось поля (+Y). Ядро само поворачивает её на Rotation тела,
        /// поэтому поворот объекта в сцене управляет направлением силы Лоренца.
        /// </summary>
        private NVec3 FieldDirection()
        {
            return new NVec3(0f, 1f, 0f);
        }
    }
}
