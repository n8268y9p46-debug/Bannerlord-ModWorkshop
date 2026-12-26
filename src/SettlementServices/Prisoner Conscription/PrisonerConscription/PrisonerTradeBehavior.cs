using System;
using System.Collections.Generic;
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
			OpenMarketScreen();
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

	private void OpenMarketScreen()
	{
		try
		{
			InformationManager.DisplayMessage(new InformationMessage(">>>> 黑市已开启：请将左侧战俘拖入右侧，点击【完成】结账 <<<<", Colors.Green));
			PartyBase party = Settlement.CurrentSettlement.Party;
			TroopRoster prisonRoster = party.PrisonRoster;
			TroopRoster memberRoster = MobileParty.MainParty.MemberRoster;
			TroopRoster prisonRoster2 = MobileParty.MainParty.PrisonRoster;
            var startingCounts = new Dictionary<CharacterObject, int>(prisonRoster2.Count);
            foreach (var item in prisonRoster2.GetTroopRoster())
            {
                startingCounts.TryGetValue(item.Character, out int count);
                startingCounts[item.Character] = count + item.Number;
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
				MemberTransferState = PartyScreenLogic.TransferState.NotTransferable,
                IsTroopUpgradesDisabled = true,
                TroopTransferableDelegate = (character, type, side, owner) =>
                    type == PartyScreenLogic.TroopType.Prisoner && character != null && !character.IsHero,
                PartyPresentationDoneButtonConditionDelegate = (lm, lp, rm, rp, leftLimit, rightLimit) =>
                    CheckPurchase(rp, startingCounts, out _),
				PartyScreenMode = Helpers.PartyScreenHelper.PartyScreenMode.Loot,
				PartyPresentationDoneButtonDelegate = (lm, lp, rm, rp, taken, released, forced, left, right) =>
                    FinishPurchase(rp, startingCounts)
			};
			var logic = new PartyScreenLogic();
			logic.Initialize(market);
			var gameStates = Game.Current.GameStateManager;
			var state = gameStates.CreateState<TaleWorlds.CampaignSystem.GameState.PartyState>();
			state.PartyScreenLogic = logic;
			gameStates.PushState(state);
		}
		catch (Exception ex)
		{
			string text = ((ex.InnerException != null) ? ex.InnerException.Message : ex.Message);
			InformationManager.ShowInquiry(new InquiryData("启动错误", text, isAffirmativeOptionShown: true, isNegativeOptionShown: false, "OK", "", null, null));
		}
	}

    // Validate the proposed roster before accepting it. Never reconstruct a stack from
    // its count: that loses wounded prisoners and can move the wrong troops.
    private Tuple<bool, TextObject> CheckPurchase(TroopRoster proposed,
        Dictionary<CharacterObject, int> original, out int cost)
    {
        cost = 0;
        float discount = GetRogueryDiscount(out _);
        foreach (var row in proposed.GetTroopRoster())
        {
            original.TryGetValue(row.Character, out int before);
            int added = row.Number - before;
            if (added <= 0) continue;
            if (row.Character.IsHero)
                return Tuple.Create(false, new TextObject("贵族是非卖品。"));
            cost += LineCost(row.Character.Tier, added, discount);
        }
        return CheckFunds(Hero.MainHero.Gold, cost);
    }

    private static Tuple<bool, TextObject> CheckFunds(int gold, int cost)
    {
        return gold < cost
            ? Tuple.Create(false, new TextObject($"金币不足，需要 {cost}。请退回部分俘虏。"))
            : Tuple.Create(true, (TextObject)null);
    }

    private static int LineCost(int tier, int added, float discount)
    {
        int price = Math.Max(MIN_PRICE, tier * BASE_PRICE_PER_TIER);
        return (int)(price * (1f - discount)) * added;
    }

    private bool FinishPurchase(TroopRoster proposed, Dictionary<CharacterObject, int> original)
    {
        var result = CheckPurchase(proposed, original, out int cost);
        if (!result.Item1)
        {
            InformationManager.DisplayMessage(new InformationMessage(result.Item2.ToString(), Colors.Red));
            return false;
        }
        if (cost > 0)
        {
            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, cost, disableNotification: true);
            Hero.MainHero.AddSkillXp(DefaultSkills.Roguery, cost * 0.05f);
            InformationManager.DisplayMessage(new InformationMessage($"[黑市] 交易成功！花费 {cost}", Colors.Green));
        }
        GameMenu.SwitchToMenu("prison_market_main");
        return true;
    }
}
