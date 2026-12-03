using System.Collections.Generic;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;

namespace ClanArmy;

public class CustomArmyModel : DefaultArmyManagementCalculationModel
{
	public override float AIMobilePartySizeRatioToCallToArmy => 0.4f;

	public override float PlayerMobilePartySizeRatioToCallToArmy => 0.4f;

	public override float MinimumNeededFoodInDaysToCallToArmy => 5f;

	public override float MaximumDistanceToCallToArmy => 150f;

	public override float MaximumWaitTime => 24f;

	public override List<MobileParty> GetMobilePartiesToCallToArmy(MobileParty leaderParty)
	{
		List<MobileParty> mobilePartiesToCallToArmy = base.GetMobilePartiesToCallToArmy(leaderParty);
		ClanArmySettings instance = GlobalSettings<ClanArmySettings>.Instance;
		bool flag = instance?.PreventRecruitmentByOthers ?? false;
		bool flag2 = instance?.EnableIndependentArmy ?? false;
		if (leaderParty.LeaderHero != Hero.MainHero && flag)
		{
			mobilePartiesToCallToArmy.RemoveAll((MobileParty p) => p.ActualClan == Clan.PlayerClan);
		}
		if ((leaderParty.LeaderHero == Hero.MainHero || leaderParty.LeaderHero.Clan == Clan.PlayerClan) && (flag2 || leaderParty.LeaderHero.Clan.Kingdom != null))
		{
			foreach (WarPartyComponent warPartyComponent in Clan.PlayerClan.WarPartyComponents)
			{
				if (warPartyComponent.MobileParty != MobileParty.MainParty && warPartyComponent.MobileParty != leaderParty && warPartyComponent.MobileParty.Army == null && warPartyComponent.MobileParty.IsActive && !mobilePartiesToCallToArmy.Contains(warPartyComponent.MobileParty))
				{
					mobilePartiesToCallToArmy.Add(warPartyComponent.MobileParty);
				}
			}
		}
		return mobilePartiesToCallToArmy;
	}
}
