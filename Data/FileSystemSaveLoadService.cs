using System;
using System.IO;

namespace Casino.Data
{
    public class FileSystemSaveLoadService : ISaveLoadService<string>
    {
        private const string FileExtension = ".txt";

        private readonly string _folderPath;

        public FileSystemSaveLoadService(string path)
        {
            _folderPath = path;

            if (!Directory.Exists(_folderPath))
            {
                Directory.CreateDirectory(_folderPath);
            }
        }

        public void SaveData(string data, string id)
        {
            string filePath = GetFilePath(id);

            try
            {
                using (StreamWriter writer = new StreamWriter(filePath, false))
                {
                    writer.Write(data);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось сохранить данные ({id}): {ex.Message}");
            }
        }

        public string LoadData(string id)
        {
            string filePath = GetFilePath(id);

            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                using (StreamReader reader = new StreamReader(filePath))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось загрузить данные ({id}): {ex.Message}");
                return null;
            }
        }

        private string GetFilePath(string id)
        {
            return Path.Combine(_folderPath, id + FileExtension);
        }
    }
}
