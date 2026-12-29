using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using MedievalLife.Core.Combat;
using MedievalLife.Core.Diplomacy;
using MedievalLife.Core.Economy;
using MedievalLife.Core.Factions;
using MedievalLife.Core.Territory;

namespace MedievalLife.Core.Persistence
{
    [Serializable]
    public sealed class PhaseCDESnapshot
    {
        public int SchemaVersion = 1;
        public long SavedAtUnixSeconds;

        // Phase C
        public List<FactionRelationRecord> FactionRelations = new List<FactionRelationRecord>();
        public List<FactionReputationRecord> FactionReputations = new List<FactionReputationRecord>();
        public List<AllianceDiplomacyRecord> DiplomacyRecords = new List<AllianceDiplomacyRecord>();
        public List<WarHistoryEntry> WarHistory = new List<WarHistoryEntry>();
        public ulong NextProposalId = 1;
        public ulong NextHistoryId = 1;
        public List<Settlement> Settlements = new List<Settlement>();
        public ulong NextSettlementId = 1;
        public ulong NextStructureId = 1;

        // Phase D
        public List<PlayerCombatState> CombatStates = new List<PlayerCombatState>();

        // Phase E
        public List<AllianceStorageBox> AllianceStorages = new List<AllianceStorageBox>();
    }

    public interface IPhaseCDEStateStore
    {
        void Save(PhaseCDESnapshot snapshot);
        PhaseCDESnapshot Load();
    }

    public sealed class InMemoryPhaseCDEStateStore : IPhaseCDEStateStore
    {
        private PhaseCDESnapshot _stored;
        public void Save(PhaseCDESnapshot snapshot) { _stored = snapshot; }
        public PhaseCDESnapshot Load() { return _stored; }
    }

    public sealed class JsonPhaseCDEStateStore : IPhaseCDEStateStore
    {
        private readonly string _filePath;
        private readonly object _sync = new object();

        public JsonPhaseCDEStateStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path must not be empty.", "filePath");
            }

            _filePath = filePath;
        }

        public void Save(PhaseCDESnapshot snapshot)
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
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PhaseCDESnapshot));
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

        public PhaseCDESnapshot Load()
        {
            lock (_sync)
            {
                if (!File.Exists(_filePath)) return null;
                byte[] bytes = File.ReadAllBytes(_filePath);
                if (bytes.Length == 0) return null;

                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(PhaseCDESnapshot));
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    return serializer.ReadObject(ms) as PhaseCDESnapshot;
                }
            }
        }
    }
}
