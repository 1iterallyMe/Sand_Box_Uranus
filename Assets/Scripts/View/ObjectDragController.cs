using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SandboxUranus.View
{
    /// <summary>
    /// Управление объектами в Play Mode:
    ///  - ЛКМ + движение мыши — перетаскивание по плоскости, параллельной камере;
    ///  - колесо мыши — приближение/отдаление выбранного (или объекта под курсором)
    ///    вдоль луча камеры.
    /// В Edit Mode скрипт не работает: объекты нельзя двигать без запуска игры.
    /// </summary>
    public sealed class ObjectDragController : MonoBehaviour
    {
        private const float MinimumHeight = 0.25f;
        private const float Smoothing = 25f;
        private const float ScrollStep = 0.5f;
        private const float MinimumDistance = 1.5f;
        private const float MaximumDistance = 80f;

        [SerializeField] private Camera viewCamera;

        private ISelectionSink sink;
        private SimObject target;
        private Vector3 grabOffset;

        /// <summary>Связка с симуляцией (вызывается из SimulationRuntime.Awake).</summary>
        public void Initialize(ISelectionSink selectionSink, Camera camera)
        {
            sink = selectionSink;
            if (camera != null)
            {
                viewCamera = camera;
            }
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
            // В Edit Mode никакого перетаскивания: только Play Mode.
            if (!Application.isPlaying)
            {
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Camera camera = ResolveCamera();
            if (camera == null)
            {
                return;
            }

            Vector2 pointer = mouse.position.ReadValue();
            bool overUi = IsPointerOverUi();

            if (mouse.leftButton.wasPressedThisFrame && !overUi)
            {
                TryBeginDrag(pointer, camera);
            }

            if (target != null && mouse.leftButton.isPressed)
            {
                DragTo(pointer, camera, Time.deltaTime);
            }

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                target = null;
            }

            if (!overUi)
            {
                HandleScroll(mouse.scroll.ReadValue().y, pointer, camera);
            }
        }

        private Camera ResolveCamera()
        {
            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }
            return viewCamera;
        }

        private void TryBeginDrag(Vector2 screenPosition, Camera camera)
        {
            SimObject picked = RaycastObject(screenPosition, camera);
            if (picked == null)
            {
                return;
            }

            target = picked;
            if (sink != null)
            {
                sink.SelectObject(picked);
            }

            Ray ray = camera.ScreenPointToRay(screenPosition);
            Plane plane = new Plane(-camera.transform.forward, picked.transform.position);
            grabOffset = plane.Raycast(ray, out float distance)
                ? picked.transform.position - ray.GetPoint(distance)
                : Vector3.zero;
        }

        private void DragTo(Vector2 screenPosition, Camera camera, float deltaTime)
        {
            if (target == null)
            {
                return;
            }

            Ray ray = camera.ScreenPointToRay(screenPosition);
            Plane plane = new Plane(-camera.transform.forward, target.transform.position);
            if (!plane.Raycast(ray, out float distance))
            {
                return;
            }

            Vector3 desired = ray.GetPoint(distance) + grabOffset;
            desired.y = Mathf.Max(MinimumHeight, desired.y);

            float t = Mathf.Clamp01(deltaTime * Smoothing);
            target.transform.position = Vector3.Lerp(target.transform.position, desired, t);
        }

        /// <summary>
        /// Колесо вверх — приблизить объект к камере, вниз — отдалить.
        /// Сначала двигается объект под курсором, иначе — выбранный объект.
        /// </summary>
        private void HandleScroll(float rawScroll, Vector2 pointer, Camera camera)
        {
            float notches = Mathf.Abs(rawScroll) > 10f ? rawScroll / 120f : rawScroll;
            notches = Mathf.Clamp(notches, -5f, 5f);
            if (Mathf.Abs(notches) < 0.01f)
            {
                return;
            }

            // Если объект уже тащится ЛКМ — колесо меняет глубину именно его.
            SimObject zoomTarget = target;
            if (zoomTarget == null)
            {
                zoomTarget = RaycastObject(pointer, camera);
                if (zoomTarget != null)
                {
                    if (sink != null)
                    {
                        sink.SelectObject(zoomTarget);
                    }
                }
                else if (sink != null)
                {
                    zoomTarget = sink.SelectedObject;
                }
            }


            if (zoomTarget == null)
            {
                return;
            }

            Vector3 cameraPosition = camera.transform.position;
            Vector3 flatCamera = new Vector3(cameraPosition.x, 0f, cameraPosition.z);
            Vector3 objectPosition = zoomTarget.transform.position;
            Vector3 flatObject = new Vector3(objectPosition.x, 0f, objectPosition.z);
            Vector3 toObject = flatObject - flatCamera;
            float distance = toObject.magnitude;
            if (distance < 0.001f)
            {
                return;
            }

            // Глубина меняется в горизонтальной плоскости, высота объекта сохраняется.
            // Колесо вверх (notches > 0) уменьшает дистанцию — объект ближе.
            float newDistance = Mathf.Clamp(distance - notches * ScrollStep, MinimumDistance, MaximumDistance);
            Vector3 flatNew = flatCamera + toObject.normalized * newDistance;
            objectPosition.x = flatNew.x;
            objectPosition.z = flatNew.z;
            objectPosition.y = Mathf.Max(MinimumHeight, objectPosition.y);
            zoomTarget.transform.position = objectPosition;
        }

        private static SimObject RaycastObject(Vector2 screenPosition, Camera camera)
        {
            Ray ray = camera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 500f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.collider.GetComponentInParent<SimObject>();
            }
            return null;
        }

        private static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
