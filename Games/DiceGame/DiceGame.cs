using System;
using System.Collections.Generic;
using Casino.Dices;

namespace Casino.Games.DiceGame
{
    public class DiceGame : CasinoGameBase
    {
        private readonly int _diceCount;
        private readonly int _min;
        private readonly int _max;

        private List<Dice> _playerDice;
        private List<Dice> _computerDice;

        public DiceGame(int diceCount, int min, int max)
        {
            if (diceCount < 1)
            {
                throw new ArgumentException("Количество костей должно быть больше нуля.", nameof(diceCount));
            }

            _diceCount = diceCount;
            _min = min;
            _max = max;

            FactoryMethod();
        }

        protected override void FactoryMethod()
        {
            _playerDice = new List<Dice>();
            _computerDice = new List<Dice>();

            for (int i = 0; i < _diceCount; i++)
            {
                _playerDice.Add(new Dice(_min, _max));
                _computerDice.Add(new Dice(_min, _max));
            }
        }

        public override void PlayGame()
        {
            int playerScore = RollAndSum(_playerDice);
            int computerScore = RollAndSum(_computerDice);

            Console.WriteLine($"Ваши кости: {playerScore} очков");
            Console.WriteLine($"Кости компьютера (видны сразу): {computerScore} очков");

            if (playerScore > computerScore)
            {
                OnWinInvoke();
            }
            else if (computerScore > playerScore)
            {
                OnLooseInvoke();
            }
            else
            {
                OnDrawInvoke();
            }
        }

        private static int RollAndSum(List<Dice> dice)
        {
            int sum = 0;

            foreach (Dice die in dice)
            {
                sum += die.Number;
            }

            return sum;
        }
    }
}
