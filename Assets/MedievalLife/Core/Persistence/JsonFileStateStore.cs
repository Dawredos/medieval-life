using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace MedievalLife.Core.Persistence
{
    /// <summary>
    /// Atomic JSON file store (write temp file, then replace) so persistent alliance and friend
    /// data survives dedicated server restarts without partial-write corruption.
    /// Uses DataContractJsonSerializer (built into .NET Standard 2.0/2.1 and .NET Core/8) with zero extra dependencies.
    /// </summary>
    public sealed class JsonFileStateStore : IStateStore
    {
        private readonly string _filePath;
        private readonly object _sync = new object();

        public JsonFileStateStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path must not be empty.", "filePath");
            }

            _filePath = filePath;
        }

        public void Save(PhaseASnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            lock (_sync)
            {
                string directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string tempPath = _filePath + ".tmp";
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PhaseASnapshot));
                using (MemoryStream ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, snapshot);
                    File.WriteAllBytes(tempPath, ms.ToArray());
                }

                if (File.Exists(_filePath))
                {
                    File.Replace(tempPath, _filePath, _filePath + ".bak", true);
                }
                else
                {
                    File.Move(tempPath, _filePath);
                }
            }
        }

        public PhaseASnapshot Load()
        {
            lock (_sync)
            {
                if (!File.Exists(_filePath))
                {
                    return null;
                }

                byte[] bytes = File.ReadAllBytes(_filePath);
                if (bytes.Length == 0)
                {
                    return null;
                }

                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PhaseASnapshot));
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    return serializer.ReadObject(ms) as PhaseASnapshot;
                }
            }
        }
    }
}
