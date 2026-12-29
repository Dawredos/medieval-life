using System.Collections.Generic;
using MedievalLife.Core.Extensions;
using MedievalLife.Core.NPC;
using MedievalLife.Core.Quests;

namespace MedievalLife.Core.Content
{
    /// <summary>
    /// Data-driven starter catalog authored separately from engine logic.
    /// Unity builds can override or extend this using QuestDefinitionSO / NpcDefinitionSO assets.
    /// </summary>
    public static class StarterContentCatalog
    {
        public static List<QuestDefinition> CreateDefaultQuests()
        {
            return new List<QuestDefinition>
            {
                // 1. Main Story Quest (sequential dependencies + multiple objectives)
                new QuestDefinition
                {
                    QuestId = "q_main_ruin",
                    TitleKey = "q.main.ruin_title",
                    DescriptionKey = "q.main.ruin_desc",
                    Category = QuestCategory.MainStory,
                    QuestGiverNpcId = "npc_aruna",
                    ShareScope = QuestShareScope.Individual,
                    Repeatability = QuestRepeatability.Once,
                    Objectives = new List<QuestObjectiveDefinition>
                    {
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_talk_aruna",
                            DescriptionKey = "q.main.ruin_obj1",
                            Type = QuestObjectiveType.InteractWithNpc,
                            TargetId = "npc_aruna",
                            RequiredAmount = 1
                        },
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_visit_ruin",
                            DescriptionKey = "q.main.ruin_obj2",
                            Type = QuestObjectiveType.VisitLocation,
                            TargetId = "loc_north_ruin",
                            RequiredAmount = 1,
                            DependsOnObjectiveId = "obj_talk_aruna"
                        },
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_collect_scroll",
                            DescriptionKey = "q.main.ruin_obj3",
                            Type = QuestObjectiveType.CollectItem,
                            TargetId = "item_ancient_scroll",
                            RequiredAmount = 1,
                            DependsOnObjectiveId = "obj_visit_ruin"
                        }
                    },
                    Rewards = new List<QuestRewardDefinition>
                    {
                        new QuestRewardDefinition { Type = QuestRewardType.Experience, Amount = 150 },
                        new QuestRewardDefinition { Type = QuestRewardType.Currency, Amount = 60 },
                        new QuestRewardDefinition { Type = QuestRewardType.Reputation, Amount = 25 },
                        new QuestRewardDefinition { Type = QuestRewardType.CosmeticItem, RewardId = "cloak_mandala_explorer", Amount = 1 }
                    }
                },

                // 2. Survival Quest
                new QuestDefinition
                {
                    QuestId = "q_surv_shelter",
                    TitleKey = "q.surv.shelter_title",
                    DescriptionKey = "q.surv.shelter_desc",
                    Category = QuestCategory.Survival,
                    QuestGiverNpcId = "npc_aruna",
                    ShareScope = QuestShareScope.Individual,
                    Repeatability = QuestRepeatability.Once,
                    Objectives = new List<QuestObjectiveDefinition>
                    {
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_gather_wood",
                            DescriptionKey = "q.surv.shelter_obj1",
                            Type = QuestObjectiveType.GatherResource,
                            TargetId = "res_wood",
                            RequiredAmount = 5
                        },
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_craft_axe",
                            DescriptionKey = "q.surv.shelter_obj2",
                            Type = QuestObjectiveType.CraftItem,
                            TargetId = "item_stone_axe",
                            RequiredAmount = 1,
                            DependsOnObjectiveId = "obj_gather_wood"
                        },
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_build_campfire",
                            DescriptionKey = "q.surv.shelter_obj3",
                            Type = QuestObjectiveType.BuildStructure,
                            TargetId = "struct_campfire",
                            RequiredAmount = 1
                        }
                    },
                    Rewards = new List<QuestRewardDefinition>
                    {
                        new QuestRewardDefinition { Type = QuestRewardType.Experience, Amount = 100 },
                        new QuestRewardDefinition { Type = QuestRewardType.Resource, RewardId = "res_ration", Amount = 5 }
                    }
                },

                // 3. Side Quest (Repeatable with cooldown)
                new QuestDefinition
                {
                    QuestId = "q_side_blacksmith",
                    TitleKey = "q.side.blacksmith_title",
                    DescriptionKey = "q.side.blacksmith_desc",
                    Category = QuestCategory.Side,
                    QuestGiverNpcId = "npc_darmo",
                    ShareScope = QuestShareScope.Individual,
                    Repeatability = QuestRepeatability.RepeatableWithCooldown,
                    CooldownSeconds = 3600,
                    Objectives = new List<QuestObjectiveDefinition>
                    {
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_gather_iron",
                            DescriptionKey = "q.side.blacksmith_obj1",
                            Type = QuestObjectiveType.GatherResource,
                            TargetId = "res_iron_ore",
                            RequiredAmount = 5
                        },
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_deliver_iron",
                            DescriptionKey = "q.side.blacksmith_obj2",
                            Type = QuestObjectiveType.DeliverItem,
                            TargetId = "npc_darmo",
                            RequiredAmount = 1,
                            DependsOnObjectiveId = "obj_gather_iron"
                        }
                    },
                    Rewards = new List<QuestRewardDefinition>
                    {
                        new QuestRewardDefinition { Type = QuestRewardType.Currency, Amount = 40 },
                        new QuestRewardDefinition { Type = QuestRewardType.CraftingMaterial, RewardId = "mat_tempered_ingot", Amount = 2 },
                        new QuestRewardDefinition { Type = QuestRewardType.Reputation, Amount = 10 }
                    }
                },

                // 4. Alliance Cooperative Quest
                new QuestDefinition
                {
                    QuestId = "q_ally_timber",
                    TitleKey = "q.ally.timber_title",
                    DescriptionKey = "q.ally.timber_desc",
                    Category = QuestCategory.Alliance,
                    QuestGiverNpcId = "npc_wira",
                    ShareScope = QuestShareScope.Alliance,
                    Repeatability = QuestRepeatability.RepeatableWithCooldown,
                    CooldownSeconds = 7200,
                    Prerequisites = new QuestPrerequisites { RequireAlliance = true },
                    Objectives = new List<QuestObjectiveDefinition>
                    {
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_ally_wood",
                            DescriptionKey = "q.ally.timber_obj1",
                            Type = QuestObjectiveType.GatherResource,
                            TargetId = "res_timber",
                            RequiredAmount = 10
                        },
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_ally_palisade",
                            DescriptionKey = "q.ally.timber_obj2",
                            Type = QuestObjectiveType.BuildStructure,
                            TargetId = "struct_palisade",
                            RequiredAmount = 2
                        }
                    },
                    Rewards = new List<QuestRewardDefinition>
                    {
                        new QuestRewardDefinition { Type = QuestRewardType.AllianceContribution, Amount = 50 },
                        new QuestRewardDefinition { Type = QuestRewardType.Experience, Amount = 120 },
                        new QuestRewardDefinition { Type = QuestRewardType.Reputation, Amount = 15 }
                    }
                },

                // 5. War Quest (Party shared, time-limited)
                new QuestDefinition
                {
                    QuestId = "q_war_patrol",
                    TitleKey = "q.war.patrol_title",
                    DescriptionKey = "q.war.patrol_desc",
                    Category = QuestCategory.War,
                    QuestGiverNpcId = "npc_wira",
                    ShareScope = QuestShareScope.Party,
                    Repeatability = QuestRepeatability.RepeatableWithCooldown,
                    CooldownSeconds = 1800,
                    TimeLimitSeconds = 900,
                    Prerequisites = new QuestPrerequisites { RequireParty = true },
                    Objectives = new List<QuestObjectiveDefinition>
                    {
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_defeat_raiders",
                            DescriptionKey = "q.war.patrol_obj1",
                            Type = QuestObjectiveType.DefeatTarget,
                            TargetId = "enemy_raider",
                            RequiredAmount = 3
                        },
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_protect_outpost",
                            DescriptionKey = "q.war.patrol_obj2",
                            Type = QuestObjectiveType.ProtectLocation,
                            TargetId = "loc_east_outpost",
                            RequiredAmount = 1
                        }
                    },
                    Rewards = new List<QuestRewardDefinition>
                    {
                        new QuestRewardDefinition { Type = QuestRewardType.Equipment, RewardId = "wpn_iron_sword", Amount = 1 },
                        new QuestRewardDefinition { Type = QuestRewardType.Currency, Amount = 80 },
                        new QuestRewardDefinition { Type = QuestRewardType.Experience, Amount = 180 }
                    }
                },

                // 6. Exploration Quest
                new QuestDefinition
                {
                    QuestId = "q_exp_cave",
                    TitleKey = "q.exp.cave_title",
                    DescriptionKey = "q.exp.cave_desc",
                    Category = QuestCategory.Exploration,
                    QuestGiverNpcId = "npc_aruna",
                    ShareScope = QuestShareScope.Individual,
                    Repeatability = QuestRepeatability.Once,
                    Objectives = new List<QuestObjectiveDefinition>
                    {
                        new QuestObjectiveDefinition
                        {
                            ObjectiveId = "obj_find_cave",
                            DescriptionKey = "q.exp.cave_obj1",
                            Type = QuestObjectiveType.VisitLocation,
                            TargetId = "loc_mist_cave",
                            RequiredAmount = 1
                        }
                    },
                    Rewards = new List<QuestRewardDefinition>
                    {
                        new QuestRewardDefinition { Type = QuestRewardType.Experience, Amount = 90 },
                        new QuestRewardDefinition { Type = QuestRewardType.Currency, Amount = 30 }
                    }
                }
            };
        }

        public static List<NpcDefinition> CreateDefaultNpcs()
        {
            return new List<NpcDefinition>
            {
                new NpcDefinition
                {
                    NpcId = "npc_aruna",
                    NameKey = "npc.aruna.name",
                    TitleKey = "npc.aruna.title",
                    Type = NpcType.QuestGiver,
                    FactionId = "fac_village_damai",
                    DefaultDialogueId = "dlg_aruna",
                    OfferedQuestIds = new List<string> { "q_main_ruin", "q_surv_shelter", "q_exp_cave" },
                    SupportedInteractions = new List<NpcInteractionType>
                    {
                        NpcInteractionType.Dialogue,
                        NpcInteractionType.QuestOffer,
                        NpcInteractionType.QuestProgress,
                        NpcInteractionType.Information
                    },
                    Schedule = new List<NpcScheduleSlot>
                    {
                        new NpcScheduleSlot { StartHour = 6, EndHour = 18, Activity = NpcActivityState.Working, TargetX = 0, TargetY = 0, TargetZ = 0 },
                        new NpcScheduleSlot { StartHour = 18, EndHour = 6, Activity = NpcActivityState.Resting, TargetX = 2, TargetY = 0, TargetZ = 2 }
                    },
                    InteractionRadiusMeters = 6f
                },
                new NpcDefinition
                {
                    NpcId = "npc_darmo",
                    NameKey = "npc.darmo.name",
                    TitleKey = "npc.darmo.title",
                    Type = NpcType.Blacksmith,
                    FactionId = "fac_village_damai",
                    DefaultDialogueId = "dlg_darmo",
                    OfferedQuestIds = new List<string> { "q_side_blacksmith" },
                    SupportedInteractions = new List<NpcInteractionType>
                    {
                        NpcInteractionType.Dialogue,
                        NpcInteractionType.QuestOffer,
                        NpcInteractionType.QuestProgress
                    },
                    PosX = 12,
                    InteractionRadiusMeters = 6f
                },
                new NpcDefinition
                {
                    NpcId = "npc_sekar",
                    NameKey = "npc.sekar.name",
                    TitleKey = "npc.sekar.title",
                    Type = NpcType.Merchant,
                    FactionId = "fac_merchant_guild",
                    DefaultDialogueId = "dlg_sekar",
                    SupportedInteractions = new List<NpcInteractionType>
                    {
                        NpcInteractionType.Dialogue,
                        NpcInteractionType.Trading
                    },
                    PosX = -10,
                    InteractionRadiusMeters = 6f
                },
                new NpcDefinition
                {
                    NpcId = "npc_wira",
                    NameKey = "npc.wira.name",
                    TitleKey = "npc.wira.title",
                    Type = NpcType.Guard,
                    FactionId = "fac_border_watch",
                    DefaultDialogueId = "dlg_wira",
                    OfferedQuestIds = new List<string> { "q_war_patrol", "q_ally_timber" },
                    SupportedInteractions = new List<NpcInteractionType>
                    {
                        NpcInteractionType.Dialogue,
                        NpcInteractionType.QuestOffer,
                        NpcInteractionType.QuestProgress,
                        NpcInteractionType.ReputationCheck
                    },
                    PosX = 25,
                    InteractionRadiusMeters = 6f
                }
            };
        }

        public static List<DialogueTree> CreateDefaultDialogues()
        {
            return new List<DialogueTree>
            {
                new DialogueTree
                {
                    DialogueId = "dlg_aruna",
                    StartNodeId = "n_start",
                    Nodes = new List<DialogueNode>
                    {
                        new DialogueNode
                        {
                            NodeId = "n_start",
                            SpeakerKey = "npc.aruna.name",
                            TextKey = "dlg.aruna.start",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_main", TextKey = "dlg.aruna.c_main", NextNodeId = "n_ruin" },
                                new DialogueChoice { ChoiceId = "c_surv", TextKey = "dlg.aruna.c_surv", NextNodeId = "n_surv" },
                                new DialogueChoice { ChoiceId = "c_claim_main", TextKey = "dlg.aruna.c_claim_main", ClaimQuestId = "q_main_ruin", NextNodeId = "", Condition = new DialogueCondition { RequiredActiveQuestId = "q_main_ruin" } },
                                new DialogueChoice { ChoiceId = "c_bye", TextKey = "dlg.aruna.c_bye", NextNodeId = "" }
                            }
                        },
                        new DialogueNode
                        {
                            NodeId = "n_ruin",
                            SpeakerKey = "npc.aruna.name",
                            TextKey = "dlg.aruna.ruin",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_accept_main", TextKey = "dlg.aruna.c_accept_main", OfferQuestId = "q_main_ruin", NextNodeId = "" },
                                new DialogueChoice { ChoiceId = "c_back", TextKey = "dlg.aruna.c_bye", NextNodeId = "" }
                            }
                        },
                        new DialogueNode
                        {
                            NodeId = "n_surv",
                            SpeakerKey = "npc.aruna.name",
                            TextKey = "dlg.aruna.surv",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_accept_surv", TextKey = "dlg.aruna.c_accept_surv", OfferQuestId = "q_surv_shelter", NextNodeId = "" },
                                new DialogueChoice { ChoiceId = "c_bye2", TextKey = "dlg.aruna.c_bye", NextNodeId = "" }
                            }
                        }
                    }
                },
                new DialogueTree
                {
                    DialogueId = "dlg_darmo",
                    StartNodeId = "n_start",
                    Nodes = new List<DialogueNode>
                    {
                        new DialogueNode
                        {
                            NodeId = "n_start",
                            SpeakerKey = "npc.darmo.name",
                            TextKey = "dlg.darmo.start",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_work", TextKey = "dlg.darmo.c_work", NextNodeId = "n_offer" },
                                new DialogueChoice { ChoiceId = "c_claim", TextKey = "dlg.darmo.c_claim", ClaimQuestId = "q_side_blacksmith", NextNodeId = "", Condition = new DialogueCondition { RequiredActiveQuestId = "q_side_blacksmith" } },
                                new DialogueChoice { ChoiceId = "c_bye", TextKey = "dlg.darmo.c_bye", NextNodeId = "" }
                            }
                        },
                        new DialogueNode
                        {
                            NodeId = "n_offer",
                            SpeakerKey = "npc.darmo.name",
                            TextKey = "dlg.darmo.offer",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_accept", TextKey = "dlg.darmo.c_accept", OfferQuestId = "q_side_blacksmith", NextNodeId = "" },
                                new DialogueChoice { ChoiceId = "c_bye2", TextKey = "dlg.darmo.c_bye", NextNodeId = "" }
                            }
                        }
                    }
                },
                new DialogueTree
                {
                    DialogueId = "dlg_sekar",
                    StartNodeId = "n_start",
                    Nodes = new List<DialogueNode>
                    {
                        new DialogueNode
                        {
                            NodeId = "n_start",
                            SpeakerKey = "npc.sekar.name",
                            TextKey = "dlg.sekar.start",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_trade", TextKey = "dlg.sekar.c_trade", OpenTrade = true, NextNodeId = "" },
                                new DialogueChoice { ChoiceId = "c_bye", TextKey = "dlg.sekar.c_bye", NextNodeId = "" }
                            }
                        }
                    }
                },
                new DialogueTree
                {
                    DialogueId = "dlg_wira",
                    StartNodeId = "n_start",
                    Nodes = new List<DialogueNode>
                    {
                        new DialogueNode
                        {
                            NodeId = "n_start",
                            SpeakerKey = "npc.wira.name",
                            TextKey = "dlg.wira.start",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_war", TextKey = "dlg.wira.c_war", NextNodeId = "n_war" },
                                new DialogueChoice { ChoiceId = "c_ally", TextKey = "dlg.wira.c_ally", NextNodeId = "n_ally", Condition = new DialogueCondition { RequireAlliance = true } },
                                new DialogueChoice { ChoiceId = "c_bye", TextKey = "dlg.wira.c_bye", NextNodeId = "" }
                            }
                        },
                        new DialogueNode
                        {
                            NodeId = "n_war",
                            SpeakerKey = "npc.wira.name",
                            TextKey = "dlg.wira.war",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_accept_war", TextKey = "dlg.wira.c_accept_war", OfferQuestId = "q_war_patrol", NextNodeId = "" },
                                new DialogueChoice { ChoiceId = "c_bye2", TextKey = "dlg.wira.c_bye", NextNodeId = "" }
                            }
                        },
                        new DialogueNode
                        {
                            NodeId = "n_ally",
                            SpeakerKey = "npc.wira.name",
                            TextKey = "dlg.wira.ally",
                            Choices = new List<DialogueChoice>
                            {
                                new DialogueChoice { ChoiceId = "c_accept_ally", TextKey = "dlg.wira.c_accept_ally", OfferQuestId = "q_ally_timber", NextNodeId = "" },
                                new DialogueChoice { ChoiceId = "c_bye3", TextKey = "dlg.wira.c_bye", NextNodeId = "" }
                            }
                        }
                    }
                }
            };
        }
    }
}
