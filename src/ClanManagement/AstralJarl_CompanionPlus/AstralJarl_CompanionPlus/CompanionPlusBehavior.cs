using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace AstralJarl_CompanionPlus;

internal sealed class CompanionPlusBehavior : CampaignBehaviorBase
{
	private static bool _loadedMessageShown;

	public override void RegisterEvents()
	{
		CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
	}

	private void OnSessionLaunched(CampaignGameStarter starter)
	{
		SubModule.EnsureCompanionLimitPatched();
		if (!_loadedMessageShown)
		{
			_loadedMessageShown = true;
			InformationManager.DisplayMessage(new InformationMessage("AstralJarl_CompanionPlus Loaded Successfully"));
		}
	}

	public override void SyncData(IDataStore dataStore)
	{
	}
}
