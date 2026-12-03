using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace MolochsDuels;

public class MolochsDuels : global::MissionDuel.SubModule
{
	private DuelCampaignBehavior GetDuelCampaignBehavior()
	{
		return Campaign.Current.GetCampaignBehavior<DuelCampaignBehavior>();
	}

	protected override void OnApplicationTick(float dt)
	{
		GameStateManager current = GameStateManager.Current;
		if (current != null && current.ActiveState is MapState && Campaign.Current?.GetCampaignBehavior<DuelCampaignBehavior>()?._duelStarted == true)
		{
			GameMenu.ActivateGameMenu("MolochsDuelMenu");
			GetDuelCampaignBehavior()._duelStarted = false;
		}
	}

	protected override void OnBeforeInitialModuleScreenSetAsRoot()
	{
		base.OnBeforeInitialModuleScreenSetAsRoot();
		InformationManager.DisplayMessage(new InformationMessage("Moloch's Duels Mod Loaded", Color.FromUint(6491457u)));
	}

	protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
	{
		if (gameStarterObject is CampaignGameStarter campaignGameStarter)
		{
			campaignGameStarter.AddBehavior(new DuelCampaignBehavior());
		}
	}

	public override void OnMissionBehaviorInitialize(Mission mission)
	{
        if (DuelRules.IsCampaignMission(mission)) return;
        base.OnMissionBehaviorInitialize(mission);
        mission.AddMissionBehavior(new FieldDuelCleanup());
    }
}



