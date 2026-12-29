using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using MedievalLife.Core.Quests;

namespace MedievalLife.Core.Persistence
{
    [Serializable]
    public sealed class PhaseBSnapshot
    {
        public int SchemaVersion = 1;
        public long SavedAtUnixSeconds;
        public ulong NextInstanceSeq = 1;
        public ulong NextReceiptSeq = 1;
        public List<QuestInstance> ActiveInstances = new List<QuestInstance>();
        public List<PlayerProgressionSnapshot> PlayerProgression = new List<PlayerProgressionSnapshot>();
    }

    public interface IPhaseBStateStore
    {
        void Save(PhaseBSnapshot snapshot);
        PhaseBSnapshot Load();
    }

    public sealed class InMemoryPhaseBStateStore : IPhaseBStateStore
    {
        private PhaseBSnapshot _stored;

        public void Save(PhaseBSnapshot snapshot)
        {
            _stored = snapshot;
        }

        public PhaseBSnapshot Load()
        {
            return _stored;
        }
    }

    public sealed class JsonPhaseBStateStore : IPhaseBStateStore
    {
        private readonly string _filePath;
        private readonly object _sync = new object();

        public JsonPhaseBStateStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path must not be empty.", "filePath");
            }

            _filePath = filePath;
        }

        public void Save(PhaseBSnapshot snapshot)
        {
            if (snapshot == null) return;
            lock (_sync)
            {
                string directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string tempPath = _filePath + ".tmp";
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PhaseBSnapshot));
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

        public PhaseBSnapshot Load()
        {
            lock (_sync)
            {
                if (!File.Exists(_filePath)) return null;
                byte[] bytes = File.ReadAllBytes(_filePath);
                if (bytes.Length == 0) return null;

                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PhaseBSnapshot));
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    return serializer.ReadObject(ms) as PhaseBSnapshot;
                }
            }
        }
    }
}
