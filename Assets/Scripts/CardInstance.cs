using System;

namespace CardGame
{
    [Serializable]
    public class CardInstance
    {
        private static int nextRuntimeId = 1;

        public CardDefinition Definition { get; }
        public int RuntimeId { get; }

        public CardInstance(CardDefinition definition)
        {
            Definition = definition;
            RuntimeId = nextRuntimeId++;
        }
    }
}
