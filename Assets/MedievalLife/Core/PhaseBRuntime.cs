using System.Collections.Generic;
using MedievalLife.Core.Content;
using MedievalLife.Core.NPC;
using MedievalLife.Core.Persistence;
using MedievalLife.Core.Quests;

namespace MedievalLife.Core
{
    /// <summary>
    /// Server-authoritative runtime integrating Phase B (Quest Engine, NPC, Dialogue & Progression)
    /// cleanly alongside Phase A without altering or removing any Phase A behavior.
    /// </summary>
    public sealed class PhaseBRuntime
    {
        private readonly IPhaseBStateStore _stateStore;

        public PhaseARuntime PhaseA { get; private set; }
        public QuestService Quests { get; private set; }
        public NpcService Npcs { get; private set; }

        public PhaseBRuntime(
            PhaseARuntime phaseA,
            IPhaseBStateStore stateStore = null,
            bool loadStarterCatalog = true)
        {
            PhaseA = phaseA;
            _stateStore = stateStore;
            Quests = new QuestService(phaseA);
            Npcs = new NpcService(phaseA, Quests);

            if (loadStarterCatalog)
            {
                LoadStarterContent();
            }
        }

        public void LoadStarterContent()
        {
            Quests.RegisterQuests(StarterContentCatalog.CreateDefaultQuests());

            List<NpcDefinition> npcs = StarterContentCatalog.CreateDefaultNpcs();
            for (int i = 0; i < npcs.Count; i++)
            {
                Npcs.RegisterNpc(npcs[i]);
            }

            List<DialogueTree> dialogues = StarterContentCatalog.CreateDefaultDialogues();
            for (int i = 0; i < dialogues.Count; i++)
            {
                Npcs.RegisterDialogue(dialogues[i]);
            }
        }

        public void SavePersistentState()
        {
            PhaseA.SavePersistentState();
            if (_stateStore == null) return;

            PhaseBSnapshot snap = new PhaseBSnapshot
            {
                SchemaVersion = 1,
                SavedAtUnixSeconds = PhaseA.Clock.UnixSeconds,
                NextInstanceSeq = Quests.NextInstanceSeq,
                NextReceiptSeq = Quests.NextReceiptSeq,
                ActiveInstances = Quests.ExportActiveInstances(),
                PlayerProgression = Quests.ExportProgressionSnapshots()
            };
            _stateStore.Save(snap);
        }

        public bool LoadPersistentState()
        {
            bool aLoaded = PhaseA.LoadPersistentState();
            if (_stateStore == null) return aLoaded;

            PhaseBSnapshot snap = _stateStore.Load();
            if (snap == null) return aLoaded;

            Quests.ImportState(snap.ActiveInstances, snap.PlayerProgression, snap.NextInstanceSeq, snap.NextReceiptSeq);
            return true;
        }
    }
}
