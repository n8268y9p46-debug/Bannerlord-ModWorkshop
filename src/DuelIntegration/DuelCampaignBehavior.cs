using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace MolochsDuels;

public class DuelCampaignBehavior : CampaignBehaviorBase
{
	private enum DuelFightResultEnum
	{
		None,
		PlayerWon,
		PlayerLost
	}

	private static readonly string MDMenu = "MolochsDuelMenu";

	private bool _duelAccepted;

	public bool _duelStarted;

	private float _playerStrengthRatio;

	private bool _spawnBothSidesWithHorses;

	private bool _surrenderDemand;

	private bool _isFriendlyDuel;

	private bool _isCompanionDuel;

	private CharacterObject _duelOpponent;

	private DuelFightResultEnum _duelFightResult;

	private List<KeyValuePair<CharacterObject, CampaignTime>> _duelsFought = new List<KeyValuePair<CharacterObject, CampaignTime>>();

	private int _friendlyDuelWager;

	private bool _rewardsApplied;

	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
	}

	public override void SyncData(IDataStore dataStore)
	{
		if (!dataStore.SyncData("_molochsDuels_Opponent", ref _duelOpponent))
		{
			_duelOpponent = null;
		}
	}

	private void OnSessionLaunched(CampaignGameStarter campaignGameStarter)
	{
		AddDialogs();
		AddMenus(campaignGameStarter);
	}

	private void AddDialogs()
	{
		AddFriendlyChallengeDialogFlow();
		AddFriendlyDuelResponseFlow();
		AddEnemyChallengeDialogToInputToken("player_responds_to_surrender_demand");
		AddEnemyChallengeDialogToInputToken("player_verify_attack_on_enemy_lord");
		AddDuelResponseDialogFlow();
		AddCompanionDuelDialogFlow();
	}

	private void AddEnemyChallengeDialogToInputToken(string inputToken)
	{
		Campaign.Current.ConversationManager.AddDialogFlow(DialogFlow.CreateDialogFlow(inputToken).PlayerLine(new TextObject("{=molochsduels_player_challanges_enemy_entry}Let us settle this according to the old ways. I challenge you to a duel!")).Condition(can_challenge_enemy_duel)
			.NpcLine(new TextObject("{=molochsduels_enemy_terms}What are your terms?"))
			.BeginPlayerOptions()
			.PlayerOption(new TextObject("{=molochsduels_player_expects_surrender}I expect you to surrender, should you lose!"))
			.Condition(player_can_demand_surrender)
			.Consequence(calculate_npc_response_to_surrender_demand)
			.GotoDialogState("duel_response_flow")
			.PlayerOption(new TextObject("{=molochsduels_duel_before_battle}We shall meet one on one before our armies clash in battle!"))
			.Condition(player_is_attacker)
			.Consequence(calculate_npc_response_to_duel)
			.GotoDialogState("duel_response_flow")
			.PlayerOption(new TextObject("{=molochsduels_player_expects_safe_passage}I expect you to allow us safe passage!"))
			.Condition(player_is_defender)
			.Consequence(calculate_npc_response_to_duel)
			.GotoDialogState("duel_response_flow")
			.EndPlayerOptions());
	}

	private void AddDuelResponseDialogFlow()
	{
		Campaign.Current.ConversationManager.AddDialogFlow(DialogFlow.CreateDialogFlow("duel_response_flow").BeginNpcOptions().NpcOption(new TextObject("{=molochsduels_enemy_accepts_duel}I accept to meet you in honorable combat."), duel_accepted)
			.BeginPlayerOptions()
			.PlayerOption(new TextObject("{=molochsduels_enemy_accepts_duel_player_response}We shall meet on the field, then."))
			.Consequence(start_enemy_duel)
			.CloseDialog()
			.EndPlayerOptions()
			.NpcOption(new TextObject("{=molochsduels_enemy_declines_duel}I think not. Our armies will clash in battle!"), duel_rejected)
			.Consequence(ResetDuelResult)
			.EndNpcOptions()
			.CloseDialog());
	}

	private void AddFriendlyChallengeDialogFlow()
	{
		Campaign.Current.ConversationManager.AddDialogFlow(DialogFlow.CreateDialogFlow("lord_talk_speak_diplomacy_2").PlayerLine(new TextObject("{=molochsduels_player_challanges_friendly_entry}I challenge you to a duel!")).Condition(can_challenge_friendly_duel)
			.NpcLine(new TextObject("{=molochsduels_friendly_accepts_duel}Very well, we shall test our strengths."))
			.BeginPlayerOptions()
			.PlayerOption(new TextObject("{=molochsduels_friendly_accepts_duel_player_response}We shall meet on the field, then."))
			.Consequence(start_friendly_duel)
			.CloseDialog()
			.PlayerOption(new TextObject("{=molochsduels_player_propose_wager}I propose a wager."))
			.Condition(characters_have_100_denars)
			.NpcLine(new TextObject("{=molochsduels_player_propose_wager_friendly_response}How much do you care to bet on your skills?"))
			.BeginPlayerOptions()
			.PlayerOption($"100 {new TextObject("{=molochsduels_money}denars")}")
			.Condition(characters_have_100_denars)
			.Consequence(set_100_duel_wager)
			.GotoDialogState("friendly_duel_response_flow")
			.PlayerOption($"250 {new TextObject("{= molochsduels_money}denars")}")
			.Condition(characters_have_250_denars)
			.Consequence(set_250_duel_wager)
			.GotoDialogState("friendly_duel_response_flow")
			.PlayerOption($"500 {new TextObject("{= molochsduels_money}denars")}")
			.Condition(characters_have_500_denars)
			.Consequence(set_500_duel_wager)
			.GotoDialogState("friendly_duel_response_flow")
			.PlayerOption($"1000 {new TextObject("{=molochsduels_money}denars")}")
			.Condition(characters_have_1000_denars)
			.Consequence(set_1000_duel_wager)
			.GotoDialogState("friendly_duel_response_flow")
			.PlayerOption($"1500 {new TextObject("{=molochsduels_money}denars")}")
			.Condition(characters_have_1500_denars)
			.Consequence(set_1500_duel_wager)
			.GotoDialogState("friendly_duel_response_flow")
			.EndPlayerOptions()
			.EndPlayerOptions());
	}

	private void AddFriendlyDuelResponseFlow()
	{
		Campaign.Current.ConversationManager.AddDialogFlow(DialogFlow.CreateDialogFlow("friendly_duel_response_flow").NpcLine(new TextObject("{=molochsduels_friendly_accepts_wager}I accept.")).Consequence(start_friendly_duel)
			.CloseDialog());
	}

	private void AddCompanionDuelDialogFlow()
	{
		Campaign.Current.ConversationManager.AddDialogFlow(DialogFlow.CreateDialogFlow("hero_main_options").PlayerLine(new TextObject("{=molochsduels_player_challanges_companion_entry}Let's test our skills one on one.")).Condition(can_challenge_companion_duel)
			.NpcLine(new TextObject("{=molochsduels_companion_accepts_duel}Very well."))
			.Consequence(start_companion_duel)
			.CloseDialog());
	}

	private void AddMenus(CampaignGameStarter campaignGameStarter)
	{
		campaignGameStarter.AddGameMenu(MDMenu, "{=!}{DUEL_MENU_TEXT}", initiate_menu);
		campaignGameStarter.AddGameMenuOption(MDMenu, MDMenu + "_start_duel", new TextObject("{=molochsduels_menu_begin_duel}Begin the duel").ToString(), start_duel_menu_option_condition, start_duel_mission_consequence);
		campaignGameStarter.AddGameMenuOption(MDMenu, MDMenu + "_duel_ended_capture_enemy", new TextObject("{=molochsduels_menu_capture_enemy}Capture the enemy").ToString(), capture_enemy_option_condition, capture_enemy_consequence);
		campaignGameStarter.AddGameMenuOption(MDMenu, MDMenu + "_duel_ended_let_party_go", new TextObject("{=molochsduels_menu_player_win_let_enemy_go}Leave").ToString(), let_enemy_go_option_condition, let_enemy_go_consequence);
		campaignGameStarter.AddGameMenuOption(MDMenu, MDMenu + "_duel_ended_player_let_go", new TextObject("{=molochsduels_menu_player_lost_let_player_go}Leave").ToString(), enemy_lets_player_go_option_condition, enemy_lets_player_go_consequence);
		campaignGameStarter.AddGameMenuOption(MDMenu, MDMenu + "_duel_ended_player_surrender", new TextObject("{=molochsduels_menu_player_surrender}Surrender").ToString(), player_surrenders_option_condition, player_surrenders_consequence);
		campaignGameStarter.AddGameMenuOption(MDMenu, MDMenu + "_set_horseback", "{=!}{DUEL_HORSEBACK_ON_OFF}", horseback_option_condition, horseback_on_off_consequence);
		MBTextManager.SetTextVariable("DUEL_HORSEBACK_ON_OFF", new TextObject("{=molochsduels_menu_duel_horseback_off}Duel on horseback: OFF"));
		campaignGameStarter.AddGameMenuOption(MDMenu, MDMenu + "_exit_to_encounter", new TextObject("{=molochsduels_menu_go_to_encouter}Go to battle").ToString(), leave_duel_menu_to_encounter_option_condition, leave_duel_menu_to_encounter_consequence);
	}

	public void setDuelMissionResult(bool playerWon)
	{
		if (playerWon)
		{
			_duelFightResult = DuelFightResultEnum.PlayerWon;
		}
		else
		{
			_duelFightResult = DuelFightResultEnum.PlayerLost;
		}
	}

	private void initiate_menu(MenuCallbackArgs args)
	{
		bool firstResult = !_rewardsApplied;
		switch (_duelFightResult)
		{
		case DuelFightResultEnum.None:
			MBTextManager.SetTextVariable("DUEL_MENU_TEXT", new TextObject("{=molochsduels_menu_header}You make your preparations to meet your opponent in honorable combat."));
			break;
		case DuelFightResultEnum.PlayerWon:
		{
			bool flag = _duelOpponent.HeroObject.GetTraitLevel(DefaultTraits.Honor) >= 0;
			if (!_rewardsApplied && !_isCompanionDuel)
			{
				if (_isFriendlyDuel)
				{
					PartyBase.MainParty.MobileParty.RecentEventsMorale += 2f;
					if (_duelOpponent.HeroObject.Clan?.Leader != null)
					{
						float relationWithPlayer = _duelOpponent.HeroObject.Clan.Leader.GetRelationWithPlayer();
						if (flag)
						{
							CharacterRelationManager.SetHeroRelation(Hero.MainHero, _duelOpponent.HeroObject.Clan.Leader, (int)((double)relationWithPlayer + 3.0));
							InformationManager.DisplayMessage(new InformationMessage(string.Format(new TextObject("{=molochsduels_relationship_increased}Your relation with {0} has increased to {1}.").ToString(), _duelOpponent.HeroObject.Clan.Name, (int)((double)relationWithPlayer + 3.0))));
						}
						else
						{
							CharacterRelationManager.SetHeroRelation(Hero.MainHero, _duelOpponent.HeroObject.Clan.Leader, (int)((double)relationWithPlayer - 3.0));
							InformationManager.DisplayMessage(new InformationMessage(string.Format(new TextObject("{=molochsduels_relationship_decreased}Your relation with {0} has decreased to {1}.").ToString(), _duelOpponent.HeroObject.Clan.Name, (int)((double)relationWithPlayer - 3.0))));
						}
					}
					if (_friendlyDuelWager > 0)
					{
						Hero.MainHero.ChangeHeroGold(_friendlyDuelWager);
						_duelOpponent.HeroObject.ChangeHeroGold(_friendlyDuelWager * -1);
						InformationManager.DisplayMessage(new InformationMessage(string.Format(new TextObject("{=molochsduels_received_gold}You have received {0} denars.").ToString(), _friendlyDuelWager.ToString())));
					}
				}
				else
				{
					PartyBase.MainParty.MobileParty.RecentEventsMorale += 5f;
					if (PlayerEncounter.EncounteredMobileParty != null) PlayerEncounter.EncounteredMobileParty.RecentEventsMorale -= 5f;
				}
			}
			if (flag || !_surrenderDemand)
			{
				MBTextManager.SetTextVariable("DUEL_MENU_TEXT", new TextObject("{=molochsduels_menu_duel_won}You have won the duel!"));
			}
			else if (!flag && _surrenderDemand)
			{
				MBTextManager.SetTextVariable("DUEL_MENU_TEXT", new TextObject("{=molochsduels_menu_duel_won_enemy_refuses_surrender}You have won the duel! However, the dishonorable lord refuses to surrender!"));
			}
			_rewardsApplied = true;
			break;
		}
		case DuelFightResultEnum.PlayerLost:
			MBTextManager.SetTextVariable("DUEL_MENU_TEXT", new TextObject("{=molochsduels_menu_duel_lost}You have lost the duel!"));
			if (!_rewardsApplied && !_isCompanionDuel)
			{
				if (_isFriendlyDuel)
				{
					PartyBase.MainParty.MobileParty.RecentEventsMorale -= 2f;
					if (_friendlyDuelWager > 0)
					{
						Hero.MainHero.ChangeHeroGold(_friendlyDuelWager * -1);
						_duelOpponent.HeroObject.ChangeHeroGold(_friendlyDuelWager);
						InformationManager.DisplayMessage(new InformationMessage(string.Format(new TextObject("{=molochsduels_lost_gold}You have lost {0} denars.").ToString(), _friendlyDuelWager.ToString())));
					}
				}
				else
				{
					PartyBase.MainParty.MobileParty.RecentEventsMorale -= 5f;
					if (PlayerEncounter.EncounteredMobileParty != null) PlayerEncounter.EncounteredMobileParty.RecentEventsMorale += 5f;
				}
			}
			_rewardsApplied = true;
			break;
		}
		if (firstResult && _duelFightResult != DuelFightResultEnum.None && _isFriendlyDuel)
		{
			_duelsFought.Add(new KeyValuePair<CharacterObject, CampaignTime>(_duelOpponent, CampaignTime.Now));
		}
	}

	private bool SetDuelOpponent()
	{
		var candidate = Campaign.Current?.ConversationManager?.OneToOneConversationCharacter;
		if (candidate?.HeroObject?.Clan == null || Hero.MainHero?.Clan == null) return false;
		_duelOpponent = candidate;
		return true;
	}

	private bool can_challenge_enemy_duel()
	{
		if (!SetDuelOpponent()) return false;
		return !PlayerEncounter.InsideSettlement && !Hero.MainHero.IsWounded && !_duelOpponent.HeroObject.IsWounded;
	}

	private bool can_challenge_friendly_duel()
	{
		if (!SetDuelOpponent()) return false;
		if (Hero.MainHero.IsWounded || (PlayerEncounter.Current != null && PlayerEncounter.InsideSettlement && Settlement.CurrentSettlement?.IsTown != true) || DuelOpponentIsEnemy())
		{
			return false;
		}
		foreach (KeyValuePair<CharacterObject, CampaignTime> item in new List<KeyValuePair<CharacterObject, CampaignTime>>(_duelsFought))
		{
			CampaignTime value = item.Value;
			CampaignTime campaignTime = value;
			if ((double)campaignTime.ElapsedDaysUntilNow > 3.0)
			{
				_duelsFought.Remove(item);
			}
			else if (item.Key == _duelOpponent)
			{
				return false;
			}
		}
		return (double)_duelOpponent.HitPoints >= (double)_duelOpponent.MaxHitPoints() * 0.800000011920929;
	}

	private bool can_challenge_companion_duel()
	{
		if (!SetDuelOpponent()) return false;
		return (PlayerEncounter.Current == null || !PlayerEncounter.InsideSettlement || Settlement.CurrentSettlement?.IsTown == true) && ((uint)((Hero.OneToOneConversationHero != null) ? ((Hero.OneToOneConversationHero.Clan == Clan.PlayerClan) ? 1 : 0) : 0) & ((!Hero.MainHero.IsWounded && !_duelOpponent.HeroObject.IsWounded) ? 1u : 0u)) != 0;
	}

	private bool player_can_demand_surrender()
	{
		return PlayerEncounter.PlayerIsAttacker && PlayerEncounter.EncounteredMobileParty != null && PlayerEncounter.EncounteredMobileParty.Army == null;
	}

	private bool player_is_attacker()
	{
		return PlayerEncounter.PlayerIsAttacker;
	}

	private bool player_is_defender()
	{
		return PlayerEncounter.PlayerIsDefender;
	}

	private bool start_duel_menu_option_condition(MenuCallbackArgs args)
	{
		args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
		return _duelFightResult == DuelFightResultEnum.None;
	}

	private bool leave_duel_menu_to_encounter_option_condition(MenuCallbackArgs args)
	{
		args.optionLeaveType = GameMenuOption.LeaveType.Leave;
		return DuelOpponentIsEnemy();
	}

	private bool capture_enemy_option_condition(MenuCallbackArgs args)
	{
		if (!_surrenderDemand || _isFriendlyDuel)
		{
			return false;
		}
		args.optionLeaveType = GameMenuOption.LeaveType.WaitQuest;
		return _duelOpponent?.HeroObject != null && PlayerEncounter.PlayerIsAttacker && _duelFightResult == DuelFightResultEnum.PlayerWon && _duelOpponent.HeroObject.GetTraitLevel(DefaultTraits.Honor) >= 0;
	}

	private bool let_enemy_go_option_condition(MenuCallbackArgs args)
	{
		args.optionLeaveType = GameMenuOption.LeaveType.Continue;
		return _isCompanionDuel || _isFriendlyDuel || PlayerEncounter.Current == null || PlayerEncounter.PlayerIsAttacker;
	}

	private bool enemy_lets_player_go_option_condition(MenuCallbackArgs args)
	{
		if (_isFriendlyDuel)
		{
			return false;
		}
		args.optionLeaveType = GameMenuOption.LeaveType.Leave;
		return PlayerEncounter.PlayerIsDefender && _duelFightResult == DuelFightResultEnum.PlayerWon;
	}

	private bool player_surrenders_option_condition(MenuCallbackArgs args)
	{
		if (_isFriendlyDuel)
		{
			return false;
		}
		args.optionLeaveType = GameMenuOption.LeaveType.WaitQuest;
		return PlayerEncounter.PlayerIsDefender && _duelFightResult == DuelFightResultEnum.PlayerLost;
	}

	private bool horseback_option_condition(MenuCallbackArgs args)
	{
		if (_duelOpponent == null)
		{
			return false;
		}
		args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
		if (_duelFightResult != DuelFightResultEnum.None)
		{
			return false;
		}
		int num = (CharacterObject.PlayerCharacter.HasMount() ? (_duelOpponent.HasMount() ? 1 : 0) : 0);
		if (num != 0)
		{
			return num != 0;
		}
		if (!_spawnBothSidesWithHorses)
		{
			return num != 0;
		}
		_spawnBothSidesWithHorses = false;
		MBTextManager.SetTextVariable("DUEL_HORSEBACK_ON_OFF", new TextObject("{=molochsduels_menu_duel_horseback_off}Duel on horseback: OFF"));
		return num != 0;
	}

	private void start_friendly_duel()
	{
		_isFriendlyDuel = true;
		OpenDuelMenu();
	}

	private void start_enemy_duel()
	{
		_isFriendlyDuel = false;
		OpenDuelMenu();
	}

	private void start_companion_duel()
	{
		_isCompanionDuel = true;
		_isFriendlyDuel = true;
		OpenDuelMenu();
	}

	private void OpenDuelMenu()
	{
		_duelStarted = true;
	}

	private bool CharactersHaveEnoughMoney(int value)
	{
		return Hero.MainHero?.Gold >= value && _duelOpponent?.HeroObject?.Gold >= value;
	}

	private bool characters_have_100_denars()
	{
		return CharactersHaveEnoughMoney(100);
	}

	private bool characters_have_250_denars()
	{
		return CharactersHaveEnoughMoney(250);
	}

	private bool characters_have_500_denars()
	{
		return CharactersHaveEnoughMoney(500);
	}

	private bool characters_have_1000_denars()
	{
		return CharactersHaveEnoughMoney(1000);
	}

	private bool characters_have_1500_denars()
	{
		return CharactersHaveEnoughMoney(1500);
	}

	private void SetFriendlyDuelWager(int value)
	{
		_friendlyDuelWager = value;
	}

	private void set_100_duel_wager()
	{
		SetFriendlyDuelWager(100);
	}

	private void set_250_duel_wager()
	{
		SetFriendlyDuelWager(250);
	}

	private void set_500_duel_wager()
	{
		SetFriendlyDuelWager(500);
	}

	private void set_1000_duel_wager()
	{
		SetFriendlyDuelWager(1000);
	}

	private void set_1500_duel_wager()
	{
		SetFriendlyDuelWager(1500);
	}

	private void start_duel_mission_consequence(MenuCallbackArgs args)
	{
		List<string> list = new List<string> { "battle_terrain_biome_030", "battle_terrain_biome_053", "battle_terrain_biome_088" };
		if (_duelOpponent == null)
		{
			_duelOpponent = PlayerEncounter.EncounteredParty?.LeaderHero?.CharacterObject;
		}
		if (_duelOpponent?.HeroObject?.Clan == null || Hero.MainHero?.Clan == null) return;
		_isFriendlyDuel = !DuelOpponentIsEnemy();
		if (!_isFriendlyDuel && (_duelOpponent.HeroObject.PartyBelongedTo == null || Hero.MainHero.PartyBelongedTo == null)) return;
		string text;
		bool isInsideSettlement;
		if (PlayerEncounter.Current != null && PlayerEncounter.InsideSettlement)
		{
			LocationEncounter locationEncounter = PlayerEncounter.LocationEncounter;
			Settlement currentSettlement = Settlement.CurrentSettlement;
			var arena = currentSettlement?.LocationComplex?.GetLocationWithId("arena");
			if (arena == null || (currentSettlement.IsTown && currentSettlement.Town == null)) return;
			text = arena.GetSceneName((!currentSettlement.IsTown) ? 1 : currentSettlement.Town.GetWallLevel());
			isInsideSettlement = true;
		}
		else
		{
			MapPatchData mapPatchAtPosition = Campaign.Current.MapSceneWrapper.GetMapPatchAtPosition(MobileParty.MainParty.Position);
			text = Campaign.Current.Models.SceneModel.GetBattleSceneForMapPatch(mapPatchAtPosition, isNavalEncounter: false);
			isInsideSettlement = false;
		}
		if (list.Contains(text))
		{
			text = "battle_terrain_biome_065";
		}
		DuelMissions.OpenDuelMission(text, _duelOpponent, _spawnBothSidesWithHorses, _isFriendlyDuel, isInsideSettlement);
	}

	private void leave_duel_menu_to_encounter_consequence(MenuCallbackArgs args)
	{
		ResetDuelResult();
		_surrenderDemand = false;
		GameMenu.SwitchToMenu("encounter");
	}

	private void capture_enemy_consequence(MenuCallbackArgs args)
	{
		ResetDuelResult();
		GameMenu.SwitchToMenu("encounter");
		float num = 10f / _playerStrengthRatio;
		CharacterObject.PlayerCharacter.HeroObject.Clan.AddRenown(num);
		CharacterObject.PlayerCharacter.HeroObject.AddInfluenceWithKingdom(num);
		InformationManager.DisplayMessage(new InformationMessage(string.Format(new TextObject("{=molochsduels_receive_renown_and_influence}You have gained {0} renown and influence.").ToString(), num)));
		PlayerEncounter.Battle.DoSurrender(BattleSideEnum.Defender);
		PlayerEncounter.Update();
	}

	private void let_enemy_go_consequence(MenuCallbackArgs args)
	{
		ResetDuelResult();
		if (Settlement.CurrentSettlement != null)
		{
			GameMenu.SwitchToMenu("town");
		}
		else if (PlayerEncounter.Current != null)
		{
			PlayerEncounter.Finish();
		}
		else
		{
			GameMenu.ExitToLast();
		}
	}

	private void enemy_lets_player_go_consequence(MenuCallbackArgs args)
	{
		ResetDuelResult();
		float num = 6f;
		CharacterObject.PlayerCharacter.HeroObject.Clan.AddRenown(5f);
		InformationManager.DisplayMessage(new InformationMessage(string.Format(new TextObject("{=molochsduels_receive_renown}You have gained {0} renown.").ToString(), 5f)));
		if (MobileParty.MainParty.BesiegedSettlement != null)
		{
			MobileParty.MainParty.IgnoreForHours(num);
			PlayerEncounter.Finish();
			GameMenu.ActivateGameMenu("menu_siege_strategies");
		}
		else
		{
			PlayerEncounter.ProtectPlayerSide(num);
			PlayerEncounter.Finish();
		}
	}

	private void player_surrenders_consequence(MenuCallbackArgs args)
	{
		ResetDuelResult();
		PlayerEncounter.PlayerSurrender = true;
		PlayerEncounter.Update();
	}

	private void horseback_on_off_consequence(MenuCallbackArgs args)
	{
		_spawnBothSidesWithHorses = !_spawnBothSidesWithHorses;
		if (_spawnBothSidesWithHorses)
		{
			MBTextManager.SetTextVariable("DUEL_HORSEBACK_ON_OFF", new TextObject("{=molochsduels_menu_duel_horseback_on}Duel on horseback: ON"));
		}
		else
		{
			MBTextManager.SetTextVariable("DUEL_HORSEBACK_ON_OFF", new TextObject("{=molochsduels_menu_duel_horseback_off}Duel on horseback: OFF"));
		}
		GameMenu.SwitchToMenu(MDMenu);
	}

	private void ResetDuelResult()
	{
		_duelFightResult = DuelFightResultEnum.None;
		_duelOpponent = null;
		_friendlyDuelWager = 0;
		_isCompanionDuel = false;
		_rewardsApplied = false;
	}

	private void calculate_npc_response_to_surrender_demand()
	{
		_surrenderDemand = true;
		int num = new Random().Next(1, 100);
		float successThreshold = GetSuccessThreshold(30f);
		_duelAccepted = (double)num >= (double)successThreshold;
		if (_duelAccepted)
		{
			Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 10f * successThreshold);
		}
	}

	private void calculate_npc_response_to_duel()
	{
		_surrenderDemand = false;
		int num = new Random().Next(1, 100);
		float successThreshold = GetSuccessThreshold(40f);
		_duelAccepted = (double)num >= (double)successThreshold;
		if (_duelAccepted)
		{
			Hero.MainHero.AddSkillXp(DefaultSkills.Charm, 10f * successThreshold);
		}
	}

	private float GetSuccessThreshold(float baseNumber)
	{
		Hero mainHero = Hero.MainHero;
		Hero heroObject = _duelOpponent.HeroObject;
		float num = baseNumber;
		_playerStrengthRatio = PlayerEncounter.Current.PartiesStrengthRatioBeforePlayerJoin;
		if (_surrenderDemand)
		{
			if ((double)_playerStrengthRatio > 2.0)
			{
				num += 10f;
			}
			num += 30f / _playerStrengthRatio;
			if (_duelOpponent.HeroObject.IsFactionLeader)
			{
				num += 20f;
			}
			else if (_duelOpponent.HeroObject.Clan?.Leader == _duelOpponent.HeroObject)
			{
				num += 10f;
			}
		}
		float num2 = mainHero.GetSkillValue(DefaultSkills.Charm);
		double num3 = (double)num - (double)num2 / 20.0;
		int traitLevel = heroObject.GetTraitLevel(DefaultTraits.Honor);
		int traitLevel2 = heroObject.GetTraitLevel(DefaultTraits.Valor);
		double num4 = traitLevel2 * 10;
		float num5 = (float)(num3 - num4) - (float)(traitLevel * 10);
		float num6 = mainHero.HitPoints / heroObject.HitPoints;
		float num7 = (float)(((double)num5 - (double)num5 * (double)num6) / 3.0);
		float num8 = num5 - num7;
		float num9 = (((double)num8 <= 91.0) ? num8 : 91f);
		return ((double)num9 < 11.0) ? 11f : num9;
	}

	private bool duel_accepted()
	{
		return _duelAccepted;
	}

	private bool duel_rejected()
	{
		return !_duelAccepted;
	}

	private bool DuelOpponentIsEnemy()
	{
		if (Campaign.Current == null) return false;
		if (_duelOpponent == null)
		{
			_duelOpponent = PlayerEncounter.EncounteredParty?.LeaderHero?.CharacterObject;
		}
		return Hero.MainHero?.MapFaction != null && _duelOpponent?.HeroObject?.MapFaction != null && FactionManager.IsAtWarAgainstFaction(Hero.MainHero.MapFaction, _duelOpponent.HeroObject.MapFaction);
	}
}
