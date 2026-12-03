using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace DonateFoodToSettlement;

public class DonateFoodToSettlementSubModule : MBSubModuleBase
{
	protected override void OnBeforeInitialModuleScreenSetAsRoot()
	{
		InformationManager.DisplayMessage(new InformationMessage("DonateFoodToSettlement (v1.1.0.0) loaded", Colors.Green));
	}

	protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
	{
		if (game.GameType is Campaign)
		{
			((CampaignGameStarter)gameStarterObject).AddBehavior(new DonateFoodToSettlementBehavior());
		}
	}
}
