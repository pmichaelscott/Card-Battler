using System;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

namespace CardGame
{
    [RequireComponent(typeof(Collider))]
    public class CardView : MonoBehaviour,
        IPointerDownHandler,
        IPointerUpHandler,
        IPointerClickHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler
    {
        [SerializeField] private Renderer cardRenderer;
        [SerializeField] private TextMeshPro titleText;
        [SerializeField] private TextMeshPro costText;
        [SerializeField] private float dragLift = 0.45f;

        private Camera gameplayCamera;
        private Plane dragPlane;
        private bool isDragging;
        private Vector3 dragOffset;

        public CardInstance Instance { get; private set; }
        public bool IsDragging => isDragging;

        public event Action<CardView> Clicked;
        public event Action<CardView> RightClicked;
        public event Action<CardView> DragStarted;
        public event Action<CardView, Vector3> Dragged;
        public event Action<CardView, Vector3> DragEnded;

        public void Initialize(CardInstance instance, Camera cameraForInput)
        {
            Instance = instance;
            gameplayCamera = cameraForInput != null ? cameraForInput : Camera.main;
            dragPlane = new Plane(Vector3.forward, Vector3.zero);
            RefreshVisuals();
        }

        public void SetTint(Color tint)
        {
            if (cardRenderer == null)
            {
                return;
            }

            cardRenderer.material.color = tint;
        }

        private void RefreshVisuals()
        {
            if (Instance == null || Instance.Definition == null)
            {
                return;
            }

            if (titleText != null)
            {
                titleText.text = Instance.Definition.cardName;
            }

            if (costText != null)
            {
                costText.text = Instance.Definition.energyCost.ToString();
            }

            SetTint(Instance.Definition.tint);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            if (TryGetWorldFromScreen(eventData.position, out var worldPoint))
            {
                dragOffset = transform.position - worldPoint;
            }
            else
            {
                dragOffset = Vector3.zero;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            // Intentionally empty; click and drag-end are handled by their own callbacks.
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                RightClicked?.Invoke(this);
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Left)
            {
                Clicked?.Invoke(this);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            isDragging = true;
            DragStarted?.Invoke(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || !TryGetWorldFromScreen(eventData.position, out var worldPoint))
            {
                return;
            }

            var lifted = worldPoint + dragOffset + Vector3.up * dragLift;
            Dragged?.Invoke(this, lifted);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging)
            {
                return;
            }

            isDragging = false;
            var releasedPosition = transform.position;
            if (TryGetWorldFromScreen(eventData.position, out var worldPoint))
            {
                releasedPosition = worldPoint + dragOffset + Vector3.up * dragLift;
            }

            DragEnded?.Invoke(this, releasedPosition);
        }

        private bool TryGetWorldFromScreen(Vector2 screenPosition, out Vector3 worldPoint)
        {
            worldPoint = default;

            if (gameplayCamera == null)
            {
                return false;
            }

            var ray = gameplayCamera.ScreenPointToRay(screenPosition);
            if (!dragPlane.Raycast(ray, out var distance))
            {
                return false;
            }

            worldPoint = ray.GetPoint(distance);
            return true;
        }

        private void OnDisable()
        {
            isDragging = false;
        }
    }
}
