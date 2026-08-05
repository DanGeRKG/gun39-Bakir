using Casino.Data;
using Casino.Games;

namespace Casino
{
    public static class Program
    {
        public static void Main(string[] args)
        {
            string saveFolderPath = "SaveData";
            ISaveLoadService<string> saveLoadService = new FileSystemSaveLoadService(saveFolderPath);

            IGame casino = new Core.Casino(saveLoadService);
            casino.StartGame();
        }
    }
}
