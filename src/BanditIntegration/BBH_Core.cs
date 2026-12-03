using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace Bandit_Black_Hole;

internal class BBH_Core : CampaignBehaviorBase
{
	private bool BBHswitch;

	public override void RegisterEvents()
	{
		CampaignEvents.OnAfterSessionLaunchedEvent.AddNonSerializedListener(this, OnAfterSessionLaunched);
		CampaignEvents.MapEventStarted.AddNonSerializedListener(this, OnMapEventStarted);
	}

	public override void SyncData(IDataStore dataStore)
	{
	}

	private void OnAfterSessionLaunched(CampaignGameStarter starter)
	{
		starter.AddPlayerLine("mfybbhdefender", "bandit_defender", "mfybbhreact0", "{=mfybbhcom00}With those numbers, do you really think you can beat us? Bring everyone around!", CanInviteReinforcements, null, 101);
		starter.AddPlayerLine("mfybbhattacker", "bandit_attacker", "mfybbhreact1", "{=mfybbhcom00}With those numbers, do you really think you can beat us? Bring everyone around!", CanInviteReinforcements, null, 101);
		starter.AddDialogLine("mfybbhreact0", "mfybbhreact0", "close_window", "{=!}{ROBBERY_START_FIGHT}[ib:aggressive]", null, BBH_Consequence);
		starter.AddDialogLine("mfybbhreact1", "mfybbhreact1", "close_window", "{=!}{ROBBERY_START_FIGHT}[ib:aggressive]", null, BBH_Consequence);
	}

	private static bool CanInviteReinforcements()
    {
        var party = MobileParty.ConversationParty;
        // A normal field encounter can already have a MapEvent when the dialogue opens.
        return party != null && party.IsBandit && !IsCommitted(party, true);
    }

	private void BBH_Consequence()
	{
		if (!CanInviteReinforcements()) return;
        BanditInteractionsCampaignBehavior campaignBehavior = Campaign.Current.GetCampaignBehavior<BanditInteractionsCampaignBehavior>();
		MethodInfo method = campaignBehavior.GetType().GetMethod("SetPlayerInteraction", BindingFlags.Instance | BindingFlags.NonPublic);
		if (!(method != null))
		{
			return;
		}
		int num = 3;
		method.Invoke(campaignBehavior, new object[2]
		{
			MobileParty.ConversationParty,
			num
		});
		PartyBase encounteredParty = PlayerEncounter.EncounteredParty;
		if (encounteredParty == null || encounteredParty.MobileParty?.IsBandit != true)
		{
			return;
		}
		foreach (MobileParty item in MobileParty.AllBanditParties.FindAll((MobileParty a) => Campaign.Current.MainParty.GetPosition2D.Distance(a.GetPosition2D) <= (float)Settings.Instance.Radius))
		{
			if (item == MobileParty.ConversationParty || item.IsEngaging || IsCommitted(item))
			{
				continue;
			}
			Settlement currentSettlement = item.CurrentSettlement;
			if (currentSettlement != null && currentSettlement.IsHideout)
			{
				continue;
			}
			if (Campaign.Current.MainParty.IsCurrentlyAtSea)
			{
				if (!item.IsCurrentlyAtSea)
				{
					continue;
				}
			}
			else if (item.IsCurrentlyAtSea)
			{
				continue;
			}
			string text = PlayerEncounter.EncounteredParty.MobileParty.ActualClan?.StringId;
			string text2 = item.ActualClan?.StringId;
			if (Settings.Instance.Alltypes)
			{
				if (!Settings.Instance.IncludeDeserters && text != "deserters" && text2 == "deserters")
				{
					continue;
				}
			}
			else if (text == null || text2 == null || text != text2)
			{
				continue;
			}
			method.Invoke(campaignBehavior, new object[2] { item, num });
			item.Position = Campaign.Current.MainParty.Position;
			BBHswitch = true;
		}
	}

	private static bool IsCommitted(MobileParty party, bool currentEncounter = false)
	{
		return BanditRules.IsReserved(party.IsActive, !currentEncounter && party.MapEvent != null,
			party.SiegeEvent != null || party.BesiegerCamp != null, party.Army != null,
			party.AttachedTo != null, party.StringId, party.TargetParty?.StringId,
			party.Ai.DoNotMakeNewDecisions && (party.TargetSettlement != null ||
                (party.TargetParty != null && (!currentEncounter || party.TargetParty != MobileParty.MainParty))),
			party.DefaultBehavior == AiBehavior.BesiegeSettlement);
	}

	private void OnMapEventStarted(MapEvent mapevent, PartyBase party0, PartyBase party1)
	{
		if (mapevent != null && mapevent.IsPlayerMapEvent && BBHswitch)
		{
			if (mapevent.PlayerSide == BattleSideEnum.Attacker)
			{
				foreach (MapEventParty item in mapevent.PartiesOnSide(BattleSideEnum.Defender))
				{
					if (item?.Party != party1 && item != null)
					{
						MapEvent.PlayerMapEvent.RecalculateRenownAndInfluenceValues(item.Party);
					}
				}
			}
			else if (mapevent.PlayerSide == BattleSideEnum.Defender)
			{
				foreach (MapEventParty item2 in mapevent.PartiesOnSide(BattleSideEnum.Attacker))
				{
					if (item2?.Party != party0 && item2 != null)
					{
						MapEvent.PlayerMapEvent.RecalculateRenownAndInfluenceValues(item2.Party);
					}
				}
			}
			BBHswitch = false;
		}
		if (BBHswitch)
		{
			BBHswitch = false;
		}
	}
}



