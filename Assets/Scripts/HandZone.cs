using System.Collections.Generic;
using UnityEngine;

namespace CardGame
{
    public class HandZone : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField] private Vector3 centerLocalPosition = new Vector3(0f, -3.7f, 0f);
        [SerializeField] private float cardSpacing = 1.8f;
        [SerializeField] private float fanAngle = 12f;
        [SerializeField] private float curveDepth = 0.35f;
        [SerializeField] private float followSpeed = 14f;
        [SerializeField] private float playReleaseHeight = 1.5f;

        private readonly List<CardView> cards = new();
        private CardView draggedCard;
        private Vector3 draggedCardWorldPosition;

        public IReadOnlyList<CardView> Cards => cards;
        public event System.Action<CardView> CardReleasedAboveHand;

        private void Update()
        {
            ReorderWhileDragging();
            LayoutCards();
        }

        public void Add(CardView card)
        {
            if (card == null || cards.Contains(card))
            {
                return;
            }

            cards.Add(card);
            card.DragStarted += OnDragStarted;
            card.Dragged += OnDragged;
            card.DragEnded += OnDragEnded;
        }

        public void Remove(CardView card)
        {
            if (card == null)
            {
                return;
            }

            card.DragStarted -= OnDragStarted;
            card.Dragged -= OnDragged;
            card.DragEnded -= OnDragEnded;
            cards.Remove(card);

            if (draggedCard == card)
            {
                draggedCard = null;
            }
        }

        private void OnDragStarted(CardView card)
        {
            if (!cards.Contains(card))
            {
                return;
            }

            draggedCard = card;
            draggedCardWorldPosition = card.transform.position;
        }

        private void OnDragged(CardView card, Vector3 worldPosition)
        {
            if (draggedCard != card)
            {
                return;
            }

            draggedCardWorldPosition = worldPosition;
        }

        private void OnDragEnded(CardView card, Vector3 releasedWorldPosition)
        {
            if (draggedCard == card)
            {
                draggedCard = null;
            }

            if (!cards.Contains(card))
            {
                return;
            }

            if (releasedWorldPosition.y > GetPlayReleaseWorldY())
            {
                CardReleasedAboveHand?.Invoke(card);
            }
        }

        private float GetPlayReleaseWorldY()
        {
            return transform.TransformPoint(centerLocalPosition).y + playReleaseHeight;
        }

        private void ReorderWhileDragging()
        {
            if (draggedCard == null)
            {
                return;
            }

            var currentIndex = cards.IndexOf(draggedCard);
            if (currentIndex < 0)
            {
                return;
            }

            var targetIndex = 0;
            var draggedX = draggedCardWorldPosition.x;

            for (var i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == draggedCard)
                {
                    continue;
                }

                if (draggedX > card.transform.position.x)
                {
                    targetIndex++;
                }
            }

            if (targetIndex == currentIndex)
            {
                return;
            }

            cards.RemoveAt(currentIndex);
            cards.Insert(targetIndex, draggedCard);
        }

        private void LayoutCards()
        {
            if (cards.Count == 0)
            {
                return;
            }

            var midpoint = (cards.Count - 1) * 0.5f;

            for (var i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null)
                {
                    continue;
                }

                if (card == draggedCard)
                {
                    card.transform.position = Vector3.Lerp(card.transform.position, draggedCardWorldPosition, Time.deltaTime * followSpeed * 1.8f);
                    card.transform.rotation = Quaternion.Lerp(card.transform.rotation, Quaternion.Euler(0f, 0f, 0f), Time.deltaTime * followSpeed);
                    continue;
                }

                var offset = i - midpoint;
                var targetLocalPosition = centerLocalPosition + new Vector3(offset * cardSpacing, -Mathf.Abs(offset) * curveDepth, 0f);
                var targetRotation = Quaternion.Euler(0f, 0f, -offset * fanAngle);

                card.transform.localPosition = Vector3.Lerp(card.transform.localPosition, targetLocalPosition, Time.deltaTime * followSpeed);
                card.transform.localRotation = Quaternion.Lerp(card.transform.localRotation, targetRotation, Time.deltaTime * followSpeed);
            }
        }
    }
}
