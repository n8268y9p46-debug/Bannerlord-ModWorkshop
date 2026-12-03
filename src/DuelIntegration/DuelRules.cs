using System.Runtime.CompilerServices;
using TaleWorlds.MountAndBlade;
namespace MolochsDuels;
internal static class DuelRules
{
    private static readonly ConditionalWeakTable<Mission, object> campaignMissions = new();
    internal static void MarkCampaignMission(Mission mission) => campaignMissions.GetValue(mission, _ => new object());
    internal static bool IsCampaignMission(Mission mission) => campaignMissions.TryGetValue(mission, out _);
}
