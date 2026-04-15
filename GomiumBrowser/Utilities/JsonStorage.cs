using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace GomiumBrowser.Utilities
{
    /// <summary>
    /// Generic JSON serialisation helpers used by all data managers.
    /// </summary>
    public static class JsonStorage
    {
        private static readonly JsonSerializerSettings Settings = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore
        };

        public static List<T> LoadList<T>(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return new List<T>();
                var json = File.ReadAllText(filePath);
                return JsonConvert.DeserializeObject<List<T>>(json, Settings) ?? new List<T>();
            }
            catch { return new List<T>(); }
        }

        public static void SaveList<T>(string filePath, List<T> items)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                File.WriteAllText(filePath, JsonConvert.SerializeObject(items, Settings));
            }
            catch { /* silently ignore write errors */ }
        }

        public static T? LoadObject<T>(string filePath) where T : class
        {
            try
            {
                if (!File.Exists(filePath)) return null;
                return JsonConvert.DeserializeObject<T>(File.ReadAllText(filePath), Settings);
            }
            catch { return null; }
        }

        public static void SaveObject<T>(string filePath, T obj)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                File.WriteAllText(filePath, JsonConvert.SerializeObject(obj, Settings));
            }
            catch { }
        }
    }
}
