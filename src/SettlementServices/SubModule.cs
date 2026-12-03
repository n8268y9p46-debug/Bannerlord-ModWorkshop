using DonateFoodToSettlement;
using PrisonerConscription;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace SettlementServices;

public sealed class SubModule : MBSubModuleBase
{
    protected override void OnBeforeInitialModuleScreenSetAsRoot()
    {
        InformationManager.DisplayMessage(new InformationMessage("城镇捐粮与俘虏招募已加载", Colors.Green));
    }

    protected override void InitializeGameStarter(Game game, IGameStarter starter)
    {
        base.InitializeGameStarter(game, starter);
        if (starter is CampaignGameStarter campaign)
            campaign.AddBehavior(new PrisonerTradeBehavior());
    }

    protected override void OnGameStart(Game game, IGameStarter starter)
    {
        base.OnGameStart(game, starter);
        if (game.GameType is Campaign && starter is CampaignGameStarter campaign)
            campaign.AddBehavior(new DonateFoodToSettlementBehavior());
    }

    public override void OnMissionBehaviorInitialize(Mission mission)
    {
        base.OnMissionBehaviorInitialize(mission);
        mission?.AddMissionBehavior(new PrisonerConscriptionBehavior());
    }
}
