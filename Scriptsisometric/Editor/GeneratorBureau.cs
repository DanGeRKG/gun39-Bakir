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
            var type = typeof(InformationBureau);
            var events = type.GetEvents(BindingFlags.Public | BindingFlags.Static);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("using UnityEngine;\t\r\nnamespace Netologia.Quest\n{");
            sb.AppendLine("\tpublic static partial class InformationBureau\n\t{");

            foreach (var ev in events)
            {
                var eventName = ev.Name;
                var invokeMethod = ev.EventHandlerType.GetMethod("Invoke");
                var parameters = invokeMethod.GetParameters();

                sb.Append($"\t\tpublic static void Call{eventName}(");
                for (int i = 0; i < parameters.Length; i++)
                {
                    sb.Append($"{parameters[i].ParameterType.FullName} arg{i}");
                    if (i < parameters.Length - 1) sb.Append(", ");
                }
                sb.AppendLine(")\r\n\t\t{");

                sb.Append($"\t\t\tDebug.Log($\"<b>[Bureau]</b>: <i>{eventName}(");
                for (int i = 0; i < parameters.Length; i++)
                {
                    sb.Append($"{{arg{i}.ToString()}}");
                    if (i < parameters.Length - 1) sb.Append(", ");
                }
                sb.AppendLine(")</i>\");");

                sb.AppendLine($"\t\t\tif({eventName} == null)\n\t\t\t{{");
                sb.AppendLine($"\t\t\t\tDebug.Log(\"<b>[Bureau]</b>: <i>{eventName}</i> is <b>NULL</b>\");");
                sb.AppendLine("\t\t\t\treturn;\n\t\t\t}");

                sb.Append($"\t\t\t{eventName}.Invoke(");
                for (int i = 0; i < parameters.Length; i++)
                {
                    sb.Append($"arg{i}");
                    if (i < parameters.Length - 1) sb.Append(", ");
                }
                sb.AppendLine(");\r\n\t\t}\n");
            }

            sb.AppendLine("\t}\n}");

            string path = Path.Combine(Application.dataPath, "Scripts", "Generated", "InformationBureauGenerate.cs");
            var dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            File.WriteAllText(path, sb.ToString());
            AssetDatabase.Refresh();

            Debug.Log("Успех! Файл InformationBureauGenerate.cs сгенерирован.");
        }
    }
}