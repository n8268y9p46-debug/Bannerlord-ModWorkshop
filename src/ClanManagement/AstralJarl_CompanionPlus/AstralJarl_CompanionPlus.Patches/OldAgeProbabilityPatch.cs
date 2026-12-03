using AstralJarl_CompanionPlus.Settings;
using HarmonyLib;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;

namespace AstralJarl_CompanionPlus.Patches;

[HarmonyPatch(typeof(DefaultHeroDeathProbabilityCalculationModel), "CalculateHeroDeathProbability")]
internal static class OldAgeProbabilityPatch
{
	private static void Postfix(Hero hero, ref float __result)
	{
		AJCompanionPlusSettings instance = GlobalSettings<AJCompanionPlusSettings>.Instance;
		if (instance != null && instance.Enable && instance.ProtectFromOldAge && CompanionDeathGuards.IsProtectedPlayerCompanion(hero))
		{
			__result = 0f;
		}
	}
}
