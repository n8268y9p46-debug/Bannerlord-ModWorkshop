using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace ClanManagement;

public sealed class ClanModule : MBSubModuleBase
{
    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        AstralJarl_CompanionPlus.SubModule.RegisterPatches();
        ClanArmy.SubModule.RegisterPatches();
    }

    protected override void OnGameStart(Game game, IGameStarter starter)
    {
        base.OnGameStart(game, starter);
        if (game.GameType is Campaign && starter is CampaignGameStarter campaign)
        {
            campaign.AddModel<TaleWorlds.CampaignSystem.ComponentInterfaces.ArmyManagementCalculationModel>(new ClanArmy.CustomArmyModel());
            campaign.AddBehavior(new AstralJarl_CompanionPlus.CompanionPlusBehavior());
            campaign.AddBehavior(new ClanArmy.ClanArmyBehavior());
            campaign.AddBehavior(new ClanArmy.ClanArmyDialogueBehavior());
        }
    }
}
