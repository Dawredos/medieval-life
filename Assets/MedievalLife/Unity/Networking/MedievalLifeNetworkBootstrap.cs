using System.IO;
using MedievalLife.Core;
using MedievalLife.Core.Localization;
using MedievalLife.Core.Networking;
using MedievalLife.Core.Persistence;
using MedievalLife.Unity.Config;
using UnityEngine;

namespace MedievalLife.Unity.Networking
{
    /// <summary>
    /// Entry point MonoBehaviour for the dedicated server (or local offline loopback).
    /// Automatically enforces Bahasa Indonesia default language, 10-player cap, and safe atomic saves.
    /// </summary>
    public sealed class MedievalLifeNetworkBootstrap : MonoBehaviour
    {
        [SerializeField] private NetworkSessionConfigSO _sessionConfigAsset;
        [SerializeField] private GraphicsQualityConfigSO _graphicsConfigAsset;
        [SerializeField] private NgoMirrorAdapterBase _networkAdapter;
        [SerializeField] private LanguageCode _defaultLanguage = LanguageCode.Id;
        [SerializeField] private float _autoSaveIntervalSeconds = 60f;
        [SerializeField] private float _npcScheduleTickSeconds = 10f;
        [SerializeField] private QuestDefinitionSO[] _customQuests;
        [SerializeField] private NpcDefinitionSO[] _customNpcs;
        [SerializeField] private DialogueTreeSO[] _customDialogues;
        [SerializeField] private FactionDefinitionSO[] _customFactions;
        [SerializeField] private ItemDefinitionSO[] _customItems;
        [SerializeField] private CombatItemStatsSO[] _customCombatItems;

        private float _saveTimer;
        private float _npcTickTimer;
        private int _simulatedGameHour = 8;

        public PhaseARuntime Runtime { get; private set; }
        public PhaseBRuntime PhaseB { get; private set; }
        public MedievalLifeWorldRuntime World { get; private set; }
        public static MedievalLifeNetworkBootstrap Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (_graphicsConfigAsset != null && !Application.isBatchMode)
            {
                _graphicsConfigAsset.ApplyToUnity();
            }

            NetworkSessionConfig coreConfig = _sessionConfigAsset != null
                ? _sessionConfigAsset.ToCoreConfig()
                : new NetworkSessionConfig();

            string saveName = _sessionConfigAsset != null
                ? _sessionConfigAsset.SaveFileName
                : "medieval_life_phase_a.json";

            string savePath = Path.Combine(Application.persistentDataPath, saveName);
            LocalizationService localization = new LocalizationService { CurrentLanguage = _defaultLanguage };
            INetworkTransport transport = _networkAdapter != null
                ? (INetworkTransport)_networkAdapter
                : new LoopbackNetworkTransport();

            Runtime = new PhaseARuntime(
                coreConfig,
                localization,
                transport,
                new JsonFileStateStore(savePath),
                new SystemClock());

            string phaseBSavePath = Path.Combine(Application.persistentDataPath, "medieval_life_phase_b.json");
            PhaseB = new PhaseBRuntime(Runtime, new JsonPhaseBStateStore(phaseBSavePath), true);

            if (_customQuests != null)
            {
                for (int i = 0; i < _customQuests.Length; i++)
                {
                    if (_customQuests[i] != null) PhaseB.Quests.RegisterQuest(_customQuests[i].ToCoreDefinition());
                }
            }
            if (_customNpcs != null)
            {
                for (int i = 0; i < _customNpcs.Length; i++)
                {
                    if (_customNpcs[i] != null) PhaseB.Npcs.RegisterNpc(_customNpcs[i].ToCoreDefinition());
                }
            }
            if (_customDialogues != null)
            {
                for (int i = 0; i < _customDialogues.Length; i++)
                {
                    if (_customDialogues[i] != null) PhaseB.Npcs.RegisterDialogue(_customDialogues[i].ToCoreTree());
                }
            }

            string worldSavePath = Path.Combine(Application.persistentDataPath, "medieval_life_world_cde.json");
            World = new MedievalLifeWorldRuntime(Runtime, PhaseB, new JsonPhaseCDEStateStore(worldSavePath));

            if (_customFactions != null)
            {
                for (int i = 0; i < _customFactions.Length; i++)
                {
                    if (_customFactions[i] != null) World.Factions.RegisterFaction(_customFactions[i].ToCoreDefinition());
                }
            }
            if (_customItems != null)
            {
                for (int i = 0; i < _customItems.Length; i++)
                {
                    if (_customItems[i] != null) World.Economy.RegisterItem(_customItems[i].ToCoreDefinition());
                }
            }
            if (_customCombatItems != null)
            {
                for (int i = 0; i < _customCombatItems.Length; i++)
                {
                    if (_customCombatItems[i] != null) World.Combat.RegisterItemStats(_customCombatItems[i].ToCoreStats());
                }
            }

            World.LoadAllPersistentState();
        }

        private void Update()
        {
            if (Runtime == null || !Runtime.Transport.IsServer || _autoSaveIntervalSeconds <= 0f)
            {
                return;
            }

            _saveTimer += Time.unscaledDeltaTime;
            if (_saveTimer >= _autoSaveIntervalSeconds)
            {
                _saveTimer = 0f;
                World.SaveAllPersistentState();
            }

            if (_npcScheduleTickSeconds > 0f && PhaseB != null)
            {
                _npcTickTimer += Time.unscaledDeltaTime;
                if (_npcTickTimer >= _npcScheduleTickSeconds)
                {
                    _npcTickTimer = 0f;
                    _simulatedGameHour = (_simulatedGameHour + 1) % 24;
                    PhaseB.Npcs.UpdateNpcSchedules(_simulatedGameHour);
                    World?.Warfare.TickBattles();
                }
            }
        }

        private void OnApplicationQuit()
        {
            if (World != null && Runtime != null && Runtime.Transport.IsServer)
            {
                World.SaveAllPersistentState();
            }
        }
    }
}
