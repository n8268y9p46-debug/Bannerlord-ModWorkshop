using AstralJarl_CompanionPlus.Settings;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;

namespace AstralJarl_CompanionPlus.Patches;

internal static class CompanionLimitPatchRuntime
{
	public static void Postfix(Clan clan, ref int __result)
	{
		AJCompanionPlusSettings instance = GlobalSettings<AJCompanionPlusSettings>.Instance;
		if (instance != null && instance.Enable && clan != null && clan == Clan.PlayerClan)
		{
			__result += instance.ExtraCompanionSlots;
			if (__result < 0)
			{
				__result = 0;
			}
		}
	}
}
