using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace DonateFoodToSettlement;

public class DonateFoodToSettlementBehavior : CampaignBehaviorBase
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
		starter.AddGameMenuOption("town", "donate_food", "向定居点捐赠食物", DonateCondition, DonateConsequence);
		starter.AddGameMenuOption("castle", "donate_food", "向定居点捐赠食物", DonateCondition, DonateConsequence);
	}

	private bool DonateCondition(MenuCallbackArgs args)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement == null)
		{
			return false;
		}
		if (currentSettlement.Town == null)
		{
			return false;
		}
		if (currentSettlement.OwnerClan != Clan.PlayerClan)
		{
			return false;
		}
		int totalFoodInInventory = GetTotalFoodInInventory();
		args.IsEnabled = totalFoodInInventory > 0;
		args.optionLeaveType = GameMenuOption.LeaveType.Manage;
		return true;
	}

	private void DonateConsequence(MenuCallbackArgs args)
	{
		Settlement currentSettlement = Settlement.CurrentSettlement;
		if (currentSettlement != null)
		{
			ShowFoodSelection(currentSettlement);
		}
	}

	private int GetTotalFoodInInventory()
	{
		if (Campaign.Current == null || MobileParty.MainParty?.ItemRoster == null) return 0;
		int num = 0;
		foreach (ItemRosterElement item2 in MobileParty.MainParty.ItemRoster)
		{
			ItemObject item = item2.EquipmentElement.Item;
			if (item != null && item.IsFood)
			{
				num += item2.Amount;
			}
		}
		return num;
	}

	private void ShowFoodSelection(Settlement settlement)
	{
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty == null)
		{
			return;
		}
		List<InquiryElement> list = new List<InquiryElement>();
		foreach (ItemRosterElement item2 in mainParty.ItemRoster)
		{
			ItemObject item = item2.EquipmentElement.Item;
			if (item != null && item.IsFood && item2.Amount > 0)
			{
				list.Add(new InquiryElement(item2.EquipmentElement, $"{item.Name} ({item2.Amount})", null));
			}
		}
		if (list.Count == 0)
		{
			InformationManager.DisplayMessage(new InformationMessage("你没有食物可以捐赠。", Colors.Red));
			return;
		}
		MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData("捐赠食物", "选择要捐赠的食物类型：", list, isExitShown: true, 1, 1, "选择", "返回", delegate(List<InquiryElement> selected)
		{
			if (selected != null && selected.Count > 0)
			{
				if (!(selected[0].Identifier is EquipmentElement foodItem)) return;
				ShowAmountSelection(settlement, foodItem);
			}
		}, null));
	}

	private static int StackAmount(MobileParty party, EquipmentElement stack)
    {
        int i = party.ItemRoster.FindIndexOfElement(stack);
        return i < 0 ? 0 : party.ItemRoster.GetElementNumber(i);
    }

    private void ShowAmountSelection(Settlement settlement, EquipmentElement foodItem)
	{
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty?.ItemRoster == null || foodItem.Item?.IsFood != true || settlement?.Town == null || settlement != Settlement.CurrentSettlement || settlement.OwnerClan != Clan.PlayerClan)
		{
			return;
		}
		int itemNumber = StackAmount(mainParty, foodItem);
		if (itemNumber <= 0) return;
		List<InquiryElement> list = new List<InquiryElement>();
		int[] array = new int[4] { 50, 100, 200, 500 };
		for (int i = 0; i < array.Length; i++)
		{
			int num = array[i];
			if (itemNumber >= num)
			{
				list.Add(new InquiryElement(num, num.ToString(), null));
			}
		}
		if (itemNumber > 0 && list.Count == 0)
		{
			list.Add(new InquiryElement(itemNumber, itemNumber.ToString(), null));
		}
		MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData("捐赠数量", $"你想捐多少{foodItem.Item.Name}？", list, isExitShown: true, 1, 1, "捐赠", "返回", delegate(List<InquiryElement> selected)
		{
			if (selected != null && selected.Count > 0)
			{
				int amount = (int)selected[0].Identifier;
				DonateFood(settlement, foodItem, amount);
			}
		}, null));
	}

	private void DonateFood(Settlement settlement, EquipmentElement foodItem, int amount)
	{
		MobileParty mainParty = MobileParty.MainParty;
		if (mainParty?.ItemRoster == null || foodItem.Item?.IsFood != true || settlement?.Town == null || settlement != Settlement.CurrentSettlement || settlement.OwnerClan != Clan.PlayerClan)
		{
			return;
		}
		if (amount <= 0 || StackAmount(mainParty, foodItem) < amount)
		{
			InformationManager.DisplayMessage(new InformationMessage("你的食物不够。", Colors.Red));
			return;
		}
		float upperLimit = settlement.Town.FoodStocksUpperLimit();
		float availableRoom = System.Math.Max(0f, upperLimit - settlement.Town.FoodStocks);
		int actualAmount = System.Math.Min(amount, (int)System.Math.Floor(availableRoom));
		if (actualAmount <= 0)
		{
			InformationManager.DisplayMessage(new InformationMessage($"{settlement.Name} 粮仓已满，无法继续捐赠。", Colors.Yellow));
			return;
		}
		mainParty.ItemRoster.AddToCounts(foodItem, -actualAmount);
		settlement.Town.FoodStocks = System.Math.Min(upperLimit, settlement.Town.FoodStocks + actualAmount);
		InformationManager.DisplayMessage(new InformationMessage($"已捐赠 {actualAmount} {foodItem.Item.Name} 给 {settlement.Name}. (+{actualAmount} food)", Colors.Green));
	}
}
