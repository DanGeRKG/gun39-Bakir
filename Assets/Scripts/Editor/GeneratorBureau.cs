using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Netologia.Quest.Editor
{
    public class GeneratorBureau
    {
        [MenuItem("Netologia/Quest/Generate Bureau", priority = 1)]
        private static void Generate()
        {
            // Получаем тип нашего главного класса с ивентами
            var type = typeof(InformationBureau);
            var events = type.GetEvents(BindingFlags.Public | BindingFlags.Static);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("using UnityEngine;\t\r\nnamespace Netologia.Quest\n{");
            sb.AppendLine("\tpublic static partial class InformationBureau\n\t{");

            // Проходимся по каждому событию (OnDialogClose, OnQuestChanged и т.д.)
            foreach (var ev in events)
            {
                var eventName = ev.Name;
                var invokeMethod = ev.EventHandlerType.GetMethod("Invoke");
                var parameters = invokeMethod.GetParameters();

                // 1. Создаем сигнатуру метода (например: public static void CallOnQuestChanged(QuestInfo arg0))
                sb.Append($"\t\tpublic static void Call{eventName}(");
                for (int i = 0; i < parameters.Length; i++)
                {
                    sb.Append($"{parameters[i].ParameterType.FullName} arg{i}");
                    if (i < parameters.Length - 1) sb.Append(", ");
                }
                sb.AppendLine(")\r\n\t\t{");

                // 2. Пишем красивый вывод в консоль (Debug.Log)
                sb.Append($"\t\t\tDebug.Log($\"<b>[Bureau]</b>: <i>{eventName}(");
                for (int i = 0; i < parameters.Length; i++)
                {
                    sb.Append($"{{arg{i}.ToString()}}");
                    if (i < parameters.Length - 1) sb.Append(", ");
                }
                sb.AppendLine(")</i>\");");

                // 3. Проверка на NULL
                sb.AppendLine($"\t\t\tif({eventName} == null)\n\t\t\t{{");
                sb.AppendLine($"\t\t\t\tDebug.Log(\"<b>[Bureau]</b>: <i>{eventName}</i> is <b>NULL</b>\");");
                sb.AppendLine("\t\t\t\treturn;\n\t\t\t}");

                // 4. Сам вызов события (Invoke)
                sb.Append($"\t\t\t{eventName}.Invoke(");
                for (int i = 0; i < parameters.Length; i++)
                {
                    sb.Append($"arg{i}");
                    if (i < parameters.Length - 1) sb.Append(", ");
                }
                sb.AppendLine(");\r\n\t\t}\n");
            }

            sb.AppendLine("\t}\n}");

            // Сохраняем сгенерированный код в нужную папку
            string path = Path.Combine(Application.dataPath, "Scripts", "Generated", "InformationBureauGenerate.cs");
            var dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            File.WriteAllText(path, sb.ToString());
            AssetDatabase.Refresh();

            Debug.Log("Успех! Файл InformationBureauGenerate.cs сгенерирован.");
        }
    }
}