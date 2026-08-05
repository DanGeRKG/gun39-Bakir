using System;

namespace Casino.Exceptions
{
    public class WrongDiceNumberException : Exception
    {
        public WrongDiceNumberException(int invalidNumber, int minAllowed, int maxAllowed)
            : base($"Некорректное значение кости: {invalidNumber}. Допустимый диапазон: от {minAllowed} до {maxAllowed}.")
        {
        }
    }
}
