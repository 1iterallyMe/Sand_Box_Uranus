using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SandboxUranus.View
{
    /// <summary>Куда система выделения сообщает о выборе (реализуется рантаймом).</summary>
    public interface ISelectionSink
    {
        SimObject SelectedObject { get; }
        void SelectObject(SimObject target);
        void ClearSelection();
    }

    /// <summary>
    /// Выделение объекта кликом мыши. Перетаскивание вынесено в ObjectDragController,
    /// выбранный объект подсвечивается Quick Outline и показывает панель свойств.
    /// </summary>
    public sealed class SelectionController : MonoBehaviour
    {
        private ISelectionSink sink;
        private Camera viewCamera;

        public void Initialize(ISelectionSink selectionSink, Camera camera)
        {
            sink = selectionSink;
            viewCamera = camera;
        }

        private void Awake()
        {
            if (sink == null)
            {
                sink = GetComponentInParent<ISelectionSink>();
            }
            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }
        }

        private void Update()
        {
            if (sink == null)
            {
                return;
            }

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
                if (viewCamera == null)
                {
                    return;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                sink.ClearSelection();
            }

            if (!mouse.leftButton.wasPressedThisFrame || IsPointerOverUi())
            {
                return;
            }

            Ray ray = viewCamera.ScreenPointToRay(mouse.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit hit, 500f, ~0, QueryTriggerInteraction.Ignore))
            {
                SimObject picked = hit.collider.GetComponentInParent<SimObject>();
                if (picked != null)
                {
                    sink.SelectObject(picked);
                    return;
                }
            }

            sink.ClearSelection();
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
