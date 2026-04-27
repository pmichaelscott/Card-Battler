using UnityEngine;

namespace CardGame
{
    [CreateAssetMenu(menuName = "Card Game/Card Definition", fileName = "CardDefinition")]
    public class CardDefinition : ScriptableObject
    {
        [Header("Gameplay")]
        public string cardName = "Strike";
        public int energyCost = 1;

        [Header("Visual")]
        public Color tint = new Color(0.88f, 0.88f, 0.92f);
    }
}
