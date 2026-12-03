using System;
using System.Collections.Generic;
using System.Linq;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace ClanArmy;

public class ClanArmyBehavior : CampaignBehaviorBase
{
	public override void RegisterEvents()
	{
		CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, OnDailyTick);
	}

	public override void SyncData(IDataStore dataStore)
	{
	}

	private void OnDailyTick()
	{
		if ((GlobalSettings<ClanArmySettings>.Instance != null && !GlobalSettings<ClanArmySettings>.Instance.EnableCompanionArmyCreation) || Clan.PlayerClan.Kingdom == null)
		{
			return;
		}
		foreach (WarPartyComponent warPartyComponent in Clan.PlayerClan.WarPartyComponents)
		{
			MobileParty mobileParty = warPartyComponent.MobileParty;
			if (mobileParty == null || mobileParty.LeaderHero == Hero.MainHero || mobileParty.Army != null || mobileParty.IsDisbanding || !mobileParty.IsActive)
			{
				continue;
			}
			int num = ((GlobalSettings<ClanArmySettings>.Instance != null) ? GlobalSettings<ClanArmySettings>.Instance.CompanionArmyThreshold : 80);
			if (mobileParty.MemberRoster.TotalManCount >= num)
			{
				float num2 = ((GlobalSettings<ClanArmySettings>.Instance != null) ? GlobalSettings<ClanArmySettings>.Instance.CompanionArmyCreationChance : 0.3f);
				if (!(MBRandom.RandomFloat > num2))
				{
					CreateArmyForParty(mobileParty);
				}
			}
		}
	}

	private void CreateArmyForParty(MobileParty leaderParty)
	{
		Hero leaderHero = leaderParty.LeaderHero;
		if (leaderHero == null)
		{
			return;
		}
		try
		{
			Army army = new Army(leaderHero.Clan.Kingdom, leaderParty, Army.ArmyTypes.Patrolling);
			Settlement settlement = FindNearestSettlement(leaderParty);
			if (settlement != null)
			{
				army.Gather(settlement);
			}
			CampaignEventDispatcher.Instance.OnArmyCreated(army);
			InformationManager.DisplayMessage(new InformationMessage($"{leaderHero.Name} 正在组建军团并召集王国领主！", Colors.Green));
			RecruitPartiesFullMap(army);
		}
		catch (Exception)
		{
		}
	}

	private Settlement FindNearestSettlement(MobileParty party)
	{
		return Settlement.All.Where((Settlement s) => (s.IsTown || s.IsCastle) && (s.OwnerClan == Clan.PlayerClan || s.MapFaction == party.MapFaction)).OrderBy(delegate(Settlement s)
		{
			float x = party.Position.X;
			float y = party.Position.Y;
			float x2 = s.Position.X;
			float y2 = s.Position.Y;
			return (x - x2) * (x - x2) + (y - y2) * (y - y2);
		}).FirstOrDefault();
	}

	private void RecruitPartiesFullMap(Army army)
	{
		if (army == null || army.LeaderParty == null)
		{
			return;
		}
		MobileParty leaderParty = army.LeaderParty;
		ArmyManagementCalculationModel armyManagementCalculationModel = Campaign.Current.Models.ArmyManagementCalculationModel;
		if (armyManagementCalculationModel == null)
		{
			return;
		}
		List<MobileParty> mobilePartiesToCallToArmy = armyManagementCalculationModel.GetMobilePartiesToCallToArmy(leaderParty);
		foreach (MobileParty item in mobilePartiesToCallToArmy)
		{
			if (item != MobileParty.MainParty && item.Army == null)
			{
				item.Army = army;
				SetPartyAiAction.GetActionForEscortingParty(item, leaderParty, item.DesiredAiNavigationType, isFromPort: false, isTargetingPort: false);
			}
		}
	}
}
