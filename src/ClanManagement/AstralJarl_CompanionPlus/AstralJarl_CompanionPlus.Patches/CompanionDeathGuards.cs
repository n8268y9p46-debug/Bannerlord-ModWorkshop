using TaleWorlds.CampaignSystem;

namespace AstralJarl_CompanionPlus.Patches;

internal static class CompanionDeathGuards
{
	internal static bool IsProtectedPlayerCompanion(Hero h)
	{
		if (h != null && h.IsAlive && h.Clan == Clan.PlayerClan)
		{
			return h.Occupation == Occupation.Wanderer;
		}
		return false;
	}
}
