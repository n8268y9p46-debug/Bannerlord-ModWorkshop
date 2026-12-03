using AstralJarl_CompanionPlus.Settings;
using HarmonyLib;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;

namespace AstralJarl_CompanionPlus.Patches;

[HarmonyPatch]
internal static class RandomDeathPatches
{
	private static bool ShouldBlockRandom(Hero victim)
	{
		AJCompanionPlusSettings instance = GlobalSettings<AJCompanionPlusSettings>.Instance;
		if (instance == null || !instance.Enable || !instance.ProtectFromRandomDeaths)
		{
			return false;
		}
		return CompanionDeathGuards.IsProtectedPlayerCompanion(victim);
	}

	private static bool ShouldBlockOldAge(Hero victim)
	{
		AJCompanionPlusSettings instance = GlobalSettings<AJCompanionPlusSettings>.Instance;
		if (instance == null || !instance.Enable || !instance.ProtectFromOldAge)
		{
			return false;
		}
		return CompanionDeathGuards.IsProtectedPlayerCompanion(victim);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(KillCharacterAction), "ApplyByMurder")]
	private static bool ApplyByMurder_Prefix(Hero victim)
	{
		return !ShouldBlockRandom(victim);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(KillCharacterAction), "ApplyByRemove")]
	private static bool ApplyByRemove_Prefix(Hero victim)
	{
		return !ShouldBlockRandom(victim);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(KillCharacterAction), "ApplyByDeathMark")]
	private static bool ApplyByDeathMark_Prefix(Hero victim)
	{
		return !ShouldBlockRandom(victim);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(KillCharacterAction), "ApplyByDeathMarkForced")]
	private static bool ApplyByDeathMarkForced_Prefix(Hero victim)
	{
		return !ShouldBlockRandom(victim);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(KillCharacterAction), "ApplyByOldAge")]
	private static bool ApplyByOldAge_Prefix(Hero victim)
	{
		return !ShouldBlockOldAge(victim);
	}
}
