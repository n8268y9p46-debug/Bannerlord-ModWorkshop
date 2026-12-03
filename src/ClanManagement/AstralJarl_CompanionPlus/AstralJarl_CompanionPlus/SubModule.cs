using System.Reflection;
using AstralJarl_CompanionPlus.Patches;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace AstralJarl_CompanionPlus;

internal static class SubModule
{
	private static Harmony _harmony;

	private static bool _limitPatched;

	internal static void RegisterPatches()
	{
		
		_harmony = new Harmony("AstralJarl.CompanionPlus");
		_harmony.CreateClassProcessor(typeof(RandomDeathPatches)).Patch();
		_harmony.CreateClassProcessor(typeof(OldAgeProbabilityPatch)).Patch();
	}


	internal static void EnsureCompanionLimitPatched()
	{
		if (_limitPatched || _harmony == null)
		{
			return;
		}
		ClanTierModel clanTierModel = Campaign.Current?.Models?.ClanTierModel;
		if (clanTierModel != null)
		{
			MethodInfo methodInfo = AccessTools.Method(clanTierModel.GetType(), "GetCompanionLimit");
			if (!(methodInfo == null))
			{
				_harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(CompanionLimitPatchRuntime), "Postfix"));
				_limitPatched = true;
			}
		}
	}
}


