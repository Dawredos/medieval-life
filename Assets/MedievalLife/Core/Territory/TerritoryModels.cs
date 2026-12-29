using System;
using System.Collections.Generic;

namespace MedievalLife.Core.Territory
{
    public enum DefensiveStructureType : byte
    {
        Palisade = 0,
        StoneWall = 1,
        WatchTower = 2,
        FortifiedGate = 3,
        Ballista = 4
    }

    [Serializable]
    public sealed class DefensiveStructure
    {
        public ulong StructureId;
        public DefensiveStructureType Type;
        public float PosX;
        public float PosZ;
        public int CurrentHp = 200;
        public int MaxHp = 200;
    }

    /// <summary>
    /// Alliance-owned persistent settlement with configurable boundary radius,
    /// new-settlement shield, upgrade tiers, defensive structures, and shared resources.
    /// Optimized for maximum 10 concurrent players per session.
    /// </summary>
    [Serializable]
    public sealed class Settlement
    {
        public ulong SettlementId;
        public ulong OwnerAllianceId;
        public string Name = string.Empty;
        public float CenterX;
        public float CenterZ;
        public float RadiusMeters = 40f;
        public int Tier = 1;
        public long FoundedAtUnixSeconds;
        public long ProtectionUntilUnixSeconds;

        public int WoodReserve;
        public int StoneReserve;
        public int IronReserve;
        public List<DefensiveStructure> Structures = new List<DefensiveStructure>();

        public bool ContainsPoint(float x, float z)
        {
            float dx = x - CenterX;
            float dz = z - CenterZ;
            return (dx * dx + dz * dz) <= (RadiusMeters * RadiusMeters);
        }
    }
}
