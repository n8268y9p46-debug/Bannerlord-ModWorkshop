using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace PrisonerConscription;

public class MainSubModule : MBSubModuleBase
{
	protected override void InitializeGameStarter(Game game, IGameStarter starterObject)
	{
		base.InitializeGameStarter(game, starterObject);
		if (starterObject is CampaignGameStarter campaignGameStarter)
		{
			campaignGameStarter.AddBehavior(new PrisonerTradeBehavior());
			InformationManager.DisplayMessage(new InformationMessage(">>>> [调试] 战俘黑市 Mod 已成功加载！ <<<<", Colors.Green));
		}
	}

	public override void OnMissionBehaviorInitialize(Mission mission)
	{
		base.OnMissionBehaviorInitialize(mission);
		mission?.AddMissionBehavior(new PrisonerConscriptionBehavior());
	}
}
