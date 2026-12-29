using System.Collections.Generic;

namespace MedievalLife.Core.Localization
{
    /// <summary>
    /// Optional English string catalog. Indonesian remains the primary default language.
    /// </summary>
    public static class MedievalLifeStringsEn
    {
        public static Dictionary<string, string> CreateTable()
        {
            return new Dictionary<string, string>(64)
            {
                { "common.ok", "Success." },
                { "common.error.unknown", "An unknown error occurred." },
                { "common.error.unauthorized", "You do not have permission to perform this action." },
                { "common.error.player_not_found", "Player not found." },
                { "common.error.player_offline", "Player is currently offline." },
                { "common.error.rate_limited", "Too many requests. Please wait a moment." },
                { "common.error.invalid_input", "Invalid input." },
                { "common.error.self_action", "You cannot perform this action on yourself." },
                { "common.error.session_full", "Server session is full (max 10 players)." },

                { "status.online", "Online" },
                { "status.away", "Away" },
                { "status.busy", "Busy" },
                { "status.in_battle", "In Battle" },
                { "status.offline", "Offline" },

                { "alliance.role.leader", "Leader" },
                { "alliance.role.officer", "Officer" },
                { "alliance.role.veteran", "Veteran" },
                { "alliance.role.member", "Member" },
                { "alliance.role.recruit", "Recruit" },

                { "alliance.created", "Alliance '{0}' has been founded." },
                { "alliance.disbanded", "Alliance '{0}' has been disbanded." },
                { "alliance.invite.accepted", "Welcome to alliance '{0}'." },
                { "alliance.leader_must_transfer", "Leader must transfer leadership or disband the alliance before leaving." },
                { "alliance.cannot_remove_higher_role", "You cannot remove a member with equal or higher rank." },

                { "party.created", "Party created." },
                { "party.disbanded", "Party disbanded." },
                { "party.notice.no_alliance_required", "Parties are temporary and do not require alliance membership." },

                { "ui.social.title", "Social & Alliance" },
                { "ui.friends.tab", "Friends" },
                { "ui.party.tab", "Party" },
                { "ui.alliance.tab", "Alliance" },
                { "ui.chat.tab", "Chat" },

                { "quest.state.available", "Available" },
                { "quest.state.accepted", "Accepted" },
                { "quest.state.in_progress", "In Progress" },
                { "quest.state.completed", "Completed" },
                { "quest.state.failed", "Failed" },
                { "quest.state.abandoned", "Abandoned" },
                { "quest.accepted", "Quest '{0}' accepted." },
                { "quest.completed", "Quest '{0}' completed!" },
                { "quest.reward.claimed", "Quest '{0}' rewards claimed." },
                { "quest.reward.already_claimed", "Rewards for this quest have already been claimed." },
                { "quest.reward.unauthorized", "You are not authorized to claim rewards for this quest." }
            };
        }
    }
}
