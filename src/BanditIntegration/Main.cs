using System.IO;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bandit_Black_Hole;

public class Main : global::BanditSiege.SubModule
{
	protected override void OnSubModuleLoad()
	{
		base.OnSubModuleLoad();
		Settings.Instance = SettingsLoader.LoadSettings(Path.Combine(new string[4]
		{
			BasePath.Name,
			"Modules",
			"BanditIntegration",
			"config.xml"
		}));
	}

	protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
	{
		base.OnGameStart(game, gameStarterObject);
		Campaign current = Campaign.Current;
		if (current != null && current.GameMode == CampaignGameMode.Campaign)
		{
			((CampaignGameStarter)gameStarterObject).AddBehavior(new BBH_Core());
		}
	}
}

