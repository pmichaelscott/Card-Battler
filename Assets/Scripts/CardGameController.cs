using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

namespace CardGame
{
    public class CardGameController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private HandZone handZone;
        [SerializeField] private CardView cardPrefab;
        [SerializeField] private Transform drawSpawnPoint;
        [SerializeField] private Transform playTargetPoint;
        [SerializeField] private Transform discardTargetPoint;

        [Header("Deck")]
        [SerializeField] private List<CardDefinition> starterDeck = new();
        [SerializeField] private int openingHandSize = 5;
        [SerializeField] private int maxHandSize = 10;

        [Header("Energy")]
        [SerializeField] private int startingMaxEnergy = 3;
        [SerializeField] private TMP_Text energyText;

        [Header("Turns")]
        [SerializeField] private TMP_Text turnText;
        [SerializeField] private Button endTurnButton;
        [SerializeField] private float endTurnDiscardDelay = 0.06f;

        [Header("Motion")]
        [SerializeField] private float handSettleDelay = 0.07f;
        [SerializeField] private float cardExitDuration = 0.28f;
        [SerializeField] private float cardExitArcHeight = 0.4f;

        private readonly List<CardInstance> drawPile = new();
        private readonly List<CardInstance> discardPile = new();

        public int CurrentEnergy { get; private set; }
        public int MaxEnergy { get; private set; }
        public int TurnNumber { get; private set; }

        public event System.Action<int, int> EnergyChanged;
        public event System.Action<int> TurnChanged;

        private bool isTurnTransitionRunning;

        public bool IsPlayerTurn => !isTurnTransitionRunning && TurnNumber > 0;

        private void Start()
        {
            if (gameplayCamera == null)
            {
                gameplayCamera = Camera.main;
            }

            if (handZone != null)
            {
                handZone.CardReleasedAboveHand += HandleCardPlayed;
            }

            MaxEnergy = Mathf.Max(0, startingMaxEnergy);
            CurrentEnergy = MaxEnergy;
            RefreshEnergyUI();

            BuildDeck();
            Shuffle(drawPile);
            UpdateTurnUI();
            SetEndTurnInteractable(false);
            StartCoroutine(BeginNextTurn(false));
        }

        private void Update()
        {
            if (IsPlayerTurn && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                DrawOneCard();
            }
        }

        [ContextMenu("Draw One Card")]
        public void DrawOneCard()
        {
            if (cardPrefab == null || handZone == null || drawSpawnPoint == null)
            {
                return;
            }

            if (handZone.Cards.Count >= maxHandSize)
            {
                return;
            }

            if (!TryTakeFromDrawPile(out var cardInstance))
            {
                return;
            }

            var cardView = Instantiate(cardPrefab, drawSpawnPoint.position, drawSpawnPoint.rotation, handZone.transform);
            cardView.Initialize(cardInstance, gameplayCamera);
            cardView.RightClicked += HandleCardDiscarded;
            handZone.Add(cardView);
        }

        private void HandleCardPlayed(CardView cardView)
        {
            if (!IsPlayerTurn || cardView == null || playTargetPoint == null)
            {
                return;
            }

            var energyCost = cardView.Instance?.Definition != null ? Mathf.Max(0, cardView.Instance.Definition.energyCost) : 0;
            if (CurrentEnergy < energyCost)
            {
                return;
            }

            SpendEnergy(energyCost);

            StartCoroutine(SendCardToPile(cardView, playTargetPoint.position));
        }

        private void HandleCardDiscarded(CardView cardView)
        {
            if (!IsPlayerTurn || cardView == null || discardTargetPoint == null)
            {
                return;
            }

            StartCoroutine(SendCardToPile(cardView, discardTargetPoint.position));
        }

        public void EndTurn()
        {
            if (!IsPlayerTurn)
            {
                return;
            }

            StartCoroutine(AdvanceTurn());
        }

        private IEnumerator SendCardToPile(CardView cardView, Vector3 targetPosition)
        {
            cardView.RightClicked -= HandleCardDiscarded;
            handZone.Remove(cardView);

            var fromPosition = cardView.transform.position;
            var fromRotation = cardView.transform.rotation;
            var toRotation = Quaternion.Euler(0f, 0f, Random.Range(-20f, 20f));
            var elapsed = 0f;

            while (elapsed < cardExitDuration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / cardExitDuration);
                var eased = Mathf.SmoothStep(0f, 1f, t);

                var arced = Vector3.Lerp(fromPosition, targetPosition, eased);
                arced.y += Mathf.Sin(eased * Mathf.PI) * cardExitArcHeight;

                cardView.transform.position = arced;
                cardView.transform.rotation = Quaternion.Slerp(fromRotation, toRotation, eased);
                yield return null;
            }

            discardPile.Add(cardView.Instance);
            Destroy(cardView.gameObject);
        }

        private IEnumerator DrawOpeningHand()
        {
            for (var i = 0; i < openingHandSize; i++)
            {
                DrawOneCard();
                yield return new WaitForSeconds(handSettleDelay);
            }
        }

        private IEnumerator AdvanceTurn()
        {
            isTurnTransitionRunning = true;
            SetEndTurnInteractable(false);

            yield return StartCoroutine(DiscardHand());
            yield return StartCoroutine(BeginNextTurn(true));
        }

        private IEnumerator BeginNextTurn(bool refreshHand)
        {
            if (refreshHand)
            {
                yield return null;
            }

            TurnNumber++;
            TurnChanged?.Invoke(TurnNumber);
            UpdateTurnUI();

            RefillEnergy();
            yield return StartCoroutine(DrawOpeningHand());

            isTurnTransitionRunning = false;
            SetEndTurnInteractable(true);
        }

        private IEnumerator DiscardHand()
        {
            if (discardTargetPoint == null || handZone == null)
            {
                yield break;
            }

            var cardsToDiscard = new List<CardView>(handZone.Cards);
            for (var i = 0; i < cardsToDiscard.Count; i++)
            {
                var card = cardsToDiscard[i];
                if (card == null)
                {
                    continue;
                }

                StartCoroutine(SendCardToPile(card, discardTargetPoint.position));
                if (endTurnDiscardDelay > 0f)
                {
                    yield return new WaitForSeconds(endTurnDiscardDelay);
                }
            }

            if (cardsToDiscard.Count > 0)
            {
                yield return new WaitForSeconds(cardExitDuration);
            }
        }

        private bool TryTakeFromDrawPile(out CardInstance cardInstance)
        {
            cardInstance = null;

            if (drawPile.Count == 0)
            {
                RefillDrawPileFromDiscard();
            }

            if (drawPile.Count == 0)
            {
                return false;
            }

            cardInstance = drawPile[0];
            drawPile.RemoveAt(0);
            return true;
        }

        private void RefillDrawPileFromDiscard()
        {
            if (discardPile.Count == 0)
            {
                return;
            }

            drawPile.AddRange(discardPile);
            discardPile.Clear();
            Shuffle(drawPile);
        }

        private void BuildDeck()
        {
            drawPile.Clear();
            discardPile.Clear();

            for (var i = 0; i < starterDeck.Count; i++)
            {
                var def = starterDeck[i];
                if (def != null)
                {
                    drawPile.Add(new CardInstance(def));
                }
            }
        }

        public void RefillEnergy()
        {
            CurrentEnergy = MaxEnergy;
            RefreshEnergyUI();
        }

        public void GainEnergy(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentEnergy = Mathf.Min(MaxEnergy, CurrentEnergy + amount);
            RefreshEnergyUI();
        }

        public bool SpendEnergy(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (CurrentEnergy < amount)
            {
                return false;
            }

            CurrentEnergy -= amount;
            RefreshEnergyUI();
            return true;
        }

        public void SetMaxEnergy(int amount, bool refillCurrentEnergy = true)
        {
            MaxEnergy = Mathf.Max(0, amount);
            CurrentEnergy = refillCurrentEnergy ? MaxEnergy : Mathf.Min(CurrentEnergy, MaxEnergy);
            RefreshEnergyUI();
        }

        private void RefreshEnergyUI()
        {
            if (energyText != null)
            {
                energyText.text = $"Energy: {CurrentEnergy}/{MaxEnergy}";
            }

            EnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
        }

        private void UpdateTurnUI()
        {
            if (turnText != null)
            {
                turnText.text = TurnNumber > 0 ? $"Turn {TurnNumber}" : "Turn -";
            }
        }

        private void SetEndTurnInteractable(bool isInteractable)
        {
            if (endTurnButton != null)
            {
                endTurnButton.interactable = isInteractable;
            }
        }

        private void OnDestroy()
        {
            if (handZone != null)
            {
                handZone.CardReleasedAboveHand -= HandleCardPlayed;
            }
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
