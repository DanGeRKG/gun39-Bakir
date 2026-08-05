using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Cards;

namespace Casino.Games.Blackjack
{
    public class Blackjack : CasinoGameBase
    {
        private const int WinningScore = 21;

        private readonly int _cardCount;
        private List<Card> _cards;
        private Queue<Card> _deck;

        public Blackjack(int cardCount)
        {
            if (cardCount < 4)
            {
                throw new ArgumentException(
                    "Количество карт должно быть не меньше 4 (по 2 карты игроку и компьютеру для начала игры).",
                    nameof(cardCount));
            }

            _cardCount = cardCount;
            FactoryMethod();
        }

        protected override void FactoryMethod()
        {
            _cards = new List<Card>();

            Array suits = Enum.GetValues(typeof(CardSuit));
            Array ranks = Enum.GetValues(typeof(CardRank));

            int index = 0;
            while (_cards.Count < _cardCount)
            {
                CardSuit suit = (CardSuit)suits.GetValue(index % suits.Length);
                CardRank rank = (CardRank)ranks.GetValue(index % ranks.Length);
                _cards.Add(new Card(suit, rank));
                index++;
            }

            Shuffle();
        }

        public override void PlayGame()
        {
            List<Card> playerHand = DrawCards(2);
            List<Card> computerHand = DrawCards(2);

            int playerScore = CalculateScore(playerHand);
            int computerScore = CalculateScore(computerHand);

            while (playerScore == computerScore && playerScore < WinningScore)
            {
                playerHand.AddRange(DrawCards(1));
                computerHand.AddRange(DrawCards(1));

                playerScore = CalculateScore(playerHand);
                computerScore = CalculateScore(computerHand);
            }

            PrintHands(playerHand, computerHand, playerScore, computerScore);
            DetermineResult(playerScore, computerScore);
        }

        private void DetermineResult(int playerScore, int computerScore)
        {
            bool playerBusted = playerScore > WinningScore;
            bool computerBusted = computerScore > WinningScore;

            if (!playerBusted && (computerBusted || playerScore > computerScore))
            {
                OnWinInvoke();
                return;
            }

            if (!computerBusted && (playerBusted || computerScore > playerScore))
            {
                OnLooseInvoke();
                return;
            }

            OnDrawInvoke();
        }

        private List<Card> DrawCards(int count)
        {
            List<Card> drawn = new List<Card>();

            for (int i = 0; i < count; i++)
            {
                if (_deck.Count == 0)
                {
                    Shuffle();
                }

                drawn.Add(_deck.Dequeue());
            }

            return drawn;
        }

        private void Shuffle()
        {
            List<Card> shuffled = new List<Card>(_cards);
            Random random = new Random();

            for (int i = shuffled.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            _deck = new Queue<Card>(shuffled);
        }

        private static int CalculateScore(List<Card> hand)
        {
            int score = hand.Sum(card => GetCardValue(card.Rank));
            int aceCount = hand.Count(card => card.Rank == CardRank.Ace);

            while (score > WinningScore && aceCount > 0)
            {
                score -= 10;
                aceCount--;
            }

            return score;
        }

        private static int GetCardValue(CardRank rank)
        {
            switch (rank)
            {
                case CardRank.Jack:
                case CardRank.Queen:
                case CardRank.King:
                    return 10;
                case CardRank.Ace:
                    return 11;
                default:
                    return (int)rank;
            }
        }

        private static void PrintHands(List<Card> playerHand, List<Card> computerHand, int playerScore, int computerScore)
        {
            Console.WriteLine("Ваши карты: " + string.Join(", ", playerHand) + $" (очки: {playerScore})");
            Console.WriteLine("Карты компьютера (видны сразу): " + string.Join(", ", computerHand) + $" (очки: {computerScore})");
        }
    }
}
