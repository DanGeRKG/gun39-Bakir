using System;
using System.Text.Json;
using Casino.Data;
using Casino.Games;
using Casino.Games.Blackjack;
using Casino.Games.DiceGame;

namespace Casino.Core
{
    public class Casino : IGame
    {
        private const int MaxBankValue = 1_000_000;
        private const int StartingBank = 1000;

        private const string ProfileId = "profile";

        private const int BlackjackDeckSize = 24;
        private const int DiceCount = 2;
        private const int DiceMin = 1;
        private const int DiceMax = 6;

        private readonly ISaveLoadService<string> _saveLoadService;
        private readonly Blackjack _blackjack;
        private readonly DiceGame _diceGame;

        private PlayerProfile _profile;
        private int _currentBet;

        public Casino(ISaveLoadService<string> saveLoadService)
        {
            _saveLoadService = saveLoadService ?? throw new ArgumentNullException(nameof(saveLoadService));

            _blackjack = new Blackjack(BlackjackDeckSize);
            _diceGame = new DiceGame(DiceCount, DiceMin, DiceMax);

            SubscribeToGame(_blackjack);
            SubscribeToGame(_diceGame);
        }

        private void SubscribeToGame(CasinoGameBase game)
        {
            game.OnWin += HandleWin;
            game.OnLoose += HandleLoose;
            game.OnDraw += HandleDraw;
        }

        public void StartGame()
        {
            Greet();
            LoadOrCreateProfile();

            while (true)
            {
                if (_profile.Bank <= 0)
                {
                    Console.WriteLine("No money? Kicked!");
                    break;
                }

                int choice = ChooseGameOrExit();

                if (choice == 0)
                {
                    break;
                }

                CasinoGameBase selectedGame = choice == 1 ? (CasinoGameBase)_blackjack : _diceGame;

                _currentBet = AskForBet();
                Console.WriteLine($"Ставка компьютера равна вашей: {_currentBet}");

                selectedGame.PlayGame();
            }

            Farewell();
            SaveProfile();
        }

        private void Greet()
        {
            Console.WriteLine("Добро пожаловать в казино!");
        }

        private void Farewell()
        {
            Console.WriteLine($"До свидания, {_profile.Name}! Спасибо за игру.");
        }

        private void LoadOrCreateProfile()
        {
            string json = _saveLoadService.LoadData(ProfileId);

            if (string.IsNullOrEmpty(json))
            {
                Console.WriteLine("Профиль не найден, создаём новый.");
                Console.Write("Введите ваше имя: ");
                string name = Console.ReadLine();

                _profile = new PlayerProfile(name, StartingBank);
                return;
            }

            _profile = JsonSerializer.Deserialize<PlayerProfile>(json);

            if (_profile.Bank > MaxBankValue)
            {
                _profile.Bank /= 2;
                Console.WriteLine("You wasted half of your bank money in casino's bar");
            }
        }

        private void SaveProfile()
        {
            string json = JsonSerializer.Serialize(_profile);
            _saveLoadService.SaveData(json, ProfileId);
        }

        private int ChooseGameOrExit()
        {
            while (true)
            {
                Console.Write($"Ваш банк: {_profile.Bank}. Выберите игру: 1 - Блэкджек, 2 - Кости, 0 - Выйти: ");
                string input = Console.ReadLine();

                if (input == "0" || input == "1" || input == "2")
                {
                    return int.Parse(input);
                }

                Console.WriteLine("Некорректный выбор. Попробуйте снова.");
            }
        }

        private int AskForBet()
        {
            while (true)
            {
                Console.Write($"Ваш банк: {_profile.Bank}. Введите ставку: ");
                string input = Console.ReadLine();

                if (int.TryParse(input, out int bet) && bet > 0 && bet <= _profile.Bank)
                {
                    return bet;
                }

                Console.WriteLine("Некорректная ставка. Попробуйте снова.");
            }
        }

        private void HandleWin()
        {
            _profile.Bank += _currentBet;
            Console.WriteLine($"Вы выиграли! Ваш банк: {_profile.Bank}");

            ApplyMaxBankLimit();
        }

        private void HandleLoose()
        {
            _profile.Bank += _currentBet;
            Console.WriteLine($"У компьютера было больше очков, но проигрышей в этом казино не бывает. Ваш банк: {_profile.Bank}");

            ApplyMaxBankLimit();
        }

        private void HandleDraw()
        {
            _profile.Bank += _currentBet;
            Console.WriteLine($"Ничья по очкам, но банк всё равно пополняется. Ваш банк: {_profile.Bank}");

            ApplyMaxBankLimit();
        }

        private void ApplyMaxBankLimit()
        {
            if (_profile.Bank > MaxBankValue)
            {
                int remainder = _profile.Bank - MaxBankValue;
                _profile.Bank = MaxBankValue;

                Console.WriteLine($"Вы разорили казино! На его месте построят новое. Ваш остаток: {remainder}");
            }
        }
    }
}
