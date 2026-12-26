using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace ClanArmy;

public class ClanArmyDialogueBehavior : CampaignBehaviorBase
{
	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
	}

	public override void SyncData(IDataStore dataStore)
	{
	}

	private void OnSessionLaunched(CampaignGameStarter starter)
	{
		starter.AddPlayerLine("player_ask_clan_join_army", "hero_main_options", "clan_join_army_response", "{=CA_JoinArmy}Follow me. I am forming an army.", Condition_CanAskToJoin, null);
		starter.AddDialogLine("npc_accept_join_army", "clan_join_army_response", "close_window", "{=CA_AcceptJoin}As you command!", null, Consequence_JoinArmy);
	}

	private bool Condition_CanAskToJoin()
	{
		Hero oneToOneConversationHero = Hero.OneToOneConversationHero;
		if (Clan.PlayerClan == null || oneToOneConversationHero == null || oneToOneConversationHero.Clan != Clan.PlayerClan)
		{
			return false;
		}
		MobileParty partyBelongedTo = oneToOneConversationHero.PartyBelongedTo;
		if (partyBelongedTo == null)
		{
			return false;
		}
		if (MobileParty.MainParty == null)
		{
			return false;
		}
		if (MobileParty.MainParty.Army == null && !CustomArmyModel.CanFormClanArmy(Clan.PlayerClan))
            return false;
        if (partyBelongedTo.MapEvent != null || partyBelongedTo.SiegeEvent != null ||
            partyBelongedTo == MobileParty.MainParty || partyBelongedTo.LeaderHero != oneToOneConversationHero ||
            !partyBelongedTo.IsActive || partyBelongedTo.IsDisbanding || partyBelongedTo.Army != null)
		{
			return false;
		}
		return MobileParty.MainParty.Army == null || MobileParty.MainParty.Army.LeaderParty == MobileParty.MainParty;
	}

	private void Consequence_JoinArmy()
	{
		Hero oneToOneConversationHero = Hero.OneToOneConversationHero;
		if (Condition_CanAskToJoin())
		{
			MobileParty partyBelongedTo = oneToOneConversationHero.PartyBelongedTo;
			MobileParty mainParty = MobileParty.MainParty;
			if (mainParty.Army == null)
			{
				Army army = new Army(Clan.PlayerClan.Kingdom, mainParty, Army.ArmyTypes.Patrolling);
				CampaignEventDispatcher.Instance.OnArmyCreated(army);
			}
			if (mainParty.Army != null)
			{
				partyBelongedTo.Army = mainParty.Army;
				SetPartyAiAction.GetActionForEscortingParty(partyBelongedTo, mainParty, partyBelongedTo.DesiredAiNavigationType, isFromPort: false, isTargetingPort: false);
				InformationManager.DisplayMessage(new InformationMessage($"{oneToOneConversationHero.Name} has joined your army.", Colors.Green));
			}
			if (PlayerEncounter.Current != null)
			{
				PlayerEncounter.LeaveEncounter = true;
			}
		}
	}
}
