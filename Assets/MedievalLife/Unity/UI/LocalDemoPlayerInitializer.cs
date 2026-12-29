using MedievalLife.Core;
using MedievalLife.Core.Alliances;
using MedievalLife.Unity.Networking;
using UnityEngine;

namespace MedievalLife.Unity.UI
{
    /// <summary>
    /// Helper for the demo scene: connects a local preview player and populates starter HUD data
    /// immediately on Play so developers can test all Bahasa Indonesia panels offline.
    /// </summary>
    public sealed class LocalDemoPlayerInitializer : MonoBehaviour
    {
        [SerializeField] private ulong _demoPlayerId = 1;
        [SerializeField] private string _demoPlayerName = "Bima";
        [SerializeField] private SocialHudController _socialHud;
        [SerializeField] private QuestAndNpcHudController _questHud;
        [SerializeField] private WorldSystemsHudController _worldHud;

        private void Start()
        {
            MedievalLifeNetworkBootstrap boot = MedievalLifeNetworkBootstrap.Instance;
            if (boot == null || boot.World == null) return;

            MedievalLifeWorldRuntime world = boot.World;
            world.PhaseA.ConnectPlayer(_demoPlayerId, _demoPlayerName);

            // Seed one starter alliance and quest if empty so the demo screen is immediately lively
            if (world.PhaseA.Alliances.GetAllianceOfPlayer(_demoPlayerId) == null)
            {
                world.PhaseA.Alliances.CreateAlliance(
                    _demoPlayerId,
                    "Garuda Nusantara",
                    "Aliansi awal untuk bertahan hidup dan membangun bersama.",
                    new AllianceEmblem { Tag = "GRD" });
            }

            if (world.PhaseB.Quests.GetActiveQuestsForPlayer(_demoPlayerId).Count == 0)
            {
                world.PhaseB.Quests.AcceptQuest(_demoPlayerId, "q_main_ruin");
            }

            if (_socialHud != null) _socialHud.SetLocalPlayer(_demoPlayerId);
            if (_questHud != null) _questHud.SetLocalPlayer(_demoPlayerId);
            if (_worldHud != null) _worldHud.SetLocalPlayer(_demoPlayerId);
        }
    }
}
