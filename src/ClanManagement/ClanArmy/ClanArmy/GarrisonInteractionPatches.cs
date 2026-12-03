using HarmonyLib;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace ClanArmy;

[HarmonyPatch(typeof(GarrisonTroopsCampaignBehavior))]
internal static class GarrisonInteractionPatches
{
	[HarmonyPatch("LeaveTroopsToGarrison")]
	[HarmonyPrefix]
	private static bool Prefix_LeaveTroopsToGarrison(MobileParty mobileParty, Settlement settlement, int numberOfTroopsToLeave, bool archersAreHighPriority)
	{
		if (mobileParty?.LeaderHero == null)
		{
			return true;
		}
		if (mobileParty == MobileParty.MainParty)
		{
			return true;
		}
		if (GlobalSettings<ClanArmySettings>.Instance != null && GlobalSettings<ClanArmySettings>.Instance.PreventGarrisonInteraction && mobileParty.ActualClan == Clan.PlayerClan)
		{
			return false;
		}
		return true;
	}

	[HarmonyPatch("TakeTroopsFromGarrison")]
	[HarmonyPrefix]
	private static bool Prefix_TakeTroopsFromGarrison(MobileParty mobileParty, Settlement settlement, int numberOfTroopsToTake, bool archersAreHighPriority)
	{
		if (mobileParty?.LeaderHero == null)
		{
			return true;
		}
		if (mobileParty == MobileParty.MainParty)
		{
			return true;
		}
		if (GlobalSettings<ClanArmySettings>.Instance != null && GlobalSettings<ClanArmySettings>.Instance.PreventGarrisonInteraction && mobileParty.ActualClan == Clan.PlayerClan)
		{
			return false;
		}
		return true;
	}
}
