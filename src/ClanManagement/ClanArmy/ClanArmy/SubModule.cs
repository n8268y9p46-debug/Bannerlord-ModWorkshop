using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace ClanArmy;

internal static class SubModule
{
	internal static void RegisterPatches()
	{
		
		new Harmony("com.clanarmy.mod").CreateClassProcessor(typeof(GarrisonInteractionPatches)).Patch();
	}

}


