using System;
using Casino.Exceptions;

namespace Casino.Dices
{
    public readonly struct Dice
    {
        private static readonly Random _random = new Random();

        private readonly int _min;
        private readonly int _max;

        public int Number => _random.Next(_min, _max + 1);

        public Dice(int min, int max)
        {
            ValidateNumber(min);
            ValidateNumber(max);

            if (min > max)
            {
                throw new WrongDiceNumberException(min, 1, max);
            }

            _min = min;
            _max = max;
        }

        private static void ValidateNumber(int number)
        {
            if (number < 1 || number > int.MaxValue)
            {
                throw new WrongDiceNumberException(number, 1, int.MaxValue);
            }
        }
    }
}
