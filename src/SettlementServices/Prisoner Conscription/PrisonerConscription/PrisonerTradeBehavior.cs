using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace PrisonerConscription;

public class PrisonerTradeBehavior : CampaignBehaviorBase
{
	private const int BASE_PRICE_PER_TIER = 50;

	private const int MIN_PRICE = 50;

	private Dictionary<CharacterObject, int> _tempSnapshot;

	private TroopRoster _tempDungeon;

	private TroopRoster _tempPlayer;

	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
	}

	public override void SyncData(IDataStore dataStore)
	{
	}

	private void OnSessionLaunched(CampaignGameStarter starter)
	{
		AddGameMenus(starter);
	}

	private void AddGameMenus(CampaignGameStarter starter)
	{
		starter.AddGameMenuOption("town_backstreet", "prison_black_market_entry", "{=pbm_entry}Look for the Underground Slave Trader (寻找地下人贩子)", delegate(MenuCallbackArgs args)
		{
			args.optionLeaveType = GameMenuOption.LeaveType.Trade;
			return Settlement.CurrentSettlement != null && Settlement.CurrentSettlement.IsTown;
		}, delegate
		{
			GameMenu.SwitchToMenu("prison_market_main");
		}, isLeave: false, 0);
		starter.AddGameMenu("prison_market_main", "{=pbm_desc}人贩子把你带到了地牢。你可以随意挑选。\n(左侧是黑市库存，右侧是你的队伍。拖动即可交易。)", delegate
		{
		}, GameMenu.MenuOverlayType.SettlementWithBoth);
		starter.AddGameMenuOption("prison_market_main", "pbm_buy", "{=pbm_buy_opt}Enter Market (进入战俘集市) {DISCOUNT_TEXT}", delegate(MenuCallbackArgs args)
		{
			args.optionLeaveType = GameMenuOption.LeaveType.Recruit;
			int skillLevel;
			float rogueryDiscount = GetRogueryDiscount(out skillLevel);
			int num = (int)(rogueryDiscount * 100f);
			if (num > 0)
			{
				GameTexts.SetVariable("DISCOUNT_TEXT", $"\n<span style=\"Color:{Colors.Green.ToVec3()}\">[流氓习气 {skillLevel}: -{num}% 价格]</span>");
			}
			else
			{
				GameTexts.SetVariable("DISCOUNT_TEXT", "");
			}
			PartyBase partyBase = Settlement.CurrentSettlement?.Party;
			if (partyBase == null || partyBase.PrisonRoster.TotalRegulars <= 0)
			{
				args.IsEnabled = false;
				args.Tooltip = new TextObject("{=pbm_empty}地牢里现在是空的。");
			}
			return true;
		}, delegate
		{
			OpenHackScreen();
		});
		starter.AddGameMenuOption("prison_market_main", "pbm_leave", "{=pbm_leave}Leave (离开)", delegate(MenuCallbackArgs args)
		{
			args.optionLeaveType = GameMenuOption.LeaveType.Leave;
			return true;
		}, delegate
		{
			GameMenu.SwitchToMenu("town");
		});
	}

	private float GetRogueryDiscount(out int skillLevel)
	{
		skillLevel = Hero.MainHero.GetSkillValue(DefaultSkills.Roguery);
		float val = (float)skillLevel * 0.002f;
		return Math.Min(val, 0.6f);
	}

	private void OpenHackScreen()
	{
		try
		{
			InformationManager.DisplayMessage(new InformationMessage(">>>> 黑市已开启：请将左侧战俘拖入右侧，点击【完成】结账 <<<<", Colors.Green));
			PartyBase party = Settlement.CurrentSettlement.Party;
			TroopRoster prisonRoster = party.PrisonRoster;
			TroopRoster memberRoster = MobileParty.MainParty.MemberRoster;
			TroopRoster prisonRoster2 = MobileParty.MainParty.PrisonRoster;
			Dictionary<CharacterObject, int> dictionary = new Dictionary<CharacterObject, int>();
			foreach (TroopRosterElement item in prisonRoster2.GetTroopRoster())
			{
				if (dictionary.ContainsKey(item.Character))
				{
					dictionary[item.Character] += item.Number;
				}
				else
				{
					dictionary.Add(item.Character, item.Number);
				}
			}
			var market = new PartyScreenLogicInitializationData
			{
				LeftMemberRoster = TroopRoster.CreateDummyTroopRoster(),
				LeftPrisonerRoster = prisonRoster,
				RightMemberRoster = memberRoster,
				RightPrisonerRoster = prisonRoster2,
				LeftOwnerParty = party,
				RightOwnerParty = MobileParty.MainParty.Party,
				Header = new TextObject("{=pbm_hdr}Black Market (Payment at Exit)"),
				RightPartyPrisonersSizeLimit = 5000,
				PrisonerTransferState = PartyScreenLogic.TransferState.Transferable,
				MemberTransferState = PartyScreenLogic.TransferState.Transferable,
				PartyScreenMode = Helpers.PartyScreenHelper.PartyScreenMode.Loot,
				PartyPresentationDoneButtonDelegate = OnTransferDoneBool
			};
			var logic = new PartyScreenLogic();
			logic.Initialize(market);
			var gameStates = Game.Current.GameStateManager;
			var state = gameStates.CreateState<TaleWorlds.CampaignSystem.GameState.PartyState>();
			state.PartyScreenLogic = logic;
			gameStates.PushState(state);
			_tempSnapshot = dictionary;
			_tempDungeon = prisonRoster;
			_tempPlayer = prisonRoster2;
		}
		catch (Exception ex)
		{
			string text = ((ex.InnerException != null) ? ex.InnerException.Message : ex.Message);
			InformationManager.ShowInquiry(new InquiryData("启动错误", text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "OK", "", null, null));
		}
	}

	private bool OnTransferDoneBool(TroopRoster l, TroopRoster l2, TroopRoster r, TroopRoster r2, FlattenedTroopRoster t, FlattenedTroopRoster rel, bool f, PartyBase lp, PartyBase rp)
	{
		ProcessMarketTransaction(_tempPlayer, _tempDungeon, _tempSnapshot);
		return true;
	}

	private void ProcessMarketTransaction(TroopRoster currentPlayerPrisoners, TroopRoster dungeonSource, Dictionary<CharacterObject, int> initialSnapshot)
	{
		int skillLevel;
		float rogueryDiscount = GetRogueryDiscount(out skillLevel);
		int num = 0;
		int num2 = 0;
		Dictionary<CharacterObject, int> dictionary = new Dictionary<CharacterObject, int>();
		bool flag = false;
		foreach (TroopRosterElement item in currentPlayerPrisoners.GetTroopRoster())
		{
			int num3 = (initialSnapshot.ContainsKey(item.Character) ? initialSnapshot[item.Character] : 0);
			if (item.Number <= num3)
			{
				continue;
			}
			int num4 = item.Number - num3;
			if (item.Character.IsHero)
			{
				flag = true;
				if (dictionary.ContainsKey(item.Character))
				{
					dictionary[item.Character] += num4;
				}
				else
				{
					dictionary.Add(item.Character, num4);
				}
			}
			else
			{
				int num5 = Math.Max(50, item.Character.Tier * 50);
				int num6 = (int)((float)num5 * (1f - rogueryDiscount));
				num += num6 * num4;
				num2 += num4;
			}
		}
		if (flag)
		{
			InformationManager.DisplayMessage(new InformationMessage("[黑市警告] 贵族是非卖品！", Colors.Red));
		}
		if (num2 > 0 && Hero.MainHero.Gold < num)
		{
			InformationManager.DisplayMessage(new InformationMessage($"[交易失败] 没钱！需要: {num}", Colors.Red));
			foreach (TroopRosterElement item2 in currentPlayerPrisoners.GetTroopRoster())
			{
				if (item2.Character.IsHero)
				{
					continue;
				}
				int num7 = (initialSnapshot.ContainsKey(item2.Character) ? initialSnapshot[item2.Character] : 0);
				if (item2.Number > num7)
				{
					int value = item2.Number - num7;
					if (!dictionary.ContainsKey(item2.Character))
					{
						dictionary.Add(item2.Character, value);
					}
				}
			}
			num = 0;
		}
		foreach (KeyValuePair<CharacterObject, int> item3 in dictionary)
		{
			dungeonSource.AddToCounts(item3.Key, item3.Value);
			currentPlayerPrisoners.AddToCounts(item3.Key, -item3.Value);
		}
		if (num > 0)
		{
			GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, num, disableNotification: true);
			Hero.MainHero.AddSkillXp(DefaultSkills.Roguery, (float)num * 0.05f);
			InformationManager.DisplayMessage(new InformationMessage($"[黑市] 交易成功！花费 {num}", Colors.Green));
		}
		GameMenu.SwitchToMenu("prison_market_main");
	}
}


