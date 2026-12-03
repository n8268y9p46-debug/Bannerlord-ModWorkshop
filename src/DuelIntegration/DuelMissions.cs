using SandBox.Missions.MissionLogics;
using SandBox.View.Missions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.GauntletUI.Mission;
using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.MissionViews;

namespace MolochsDuels;

internal class DuelMissions
{
	public static MissionInitializerRecord CreateDuelMissionInitializerRecord(string sceneName, string sceneLevels = "", bool doNotUseLoadingScreen = false)
	{
		MissionInitializerRecord result = new MissionInitializerRecord(sceneName);
		result.DamageToFriendsMultiplier = Campaign.Current.Models.DifficultyModel.GetPlayerTroopsReceivedDamageMultiplier();
		result.PlayingInCampaignMode = Campaign.Current.GameMode == CampaignGameMode.Campaign;
		result.AtmosphereOnCampaign = Campaign.Current.Models.MapWeatherModel.GetAtmosphereModel(MobileParty.MainParty.Position);
		result.SceneLevels = sceneLevels;
		result.DoNotUseLoadingScreen = doNotUseLoadingScreen;
		return result;
	}

	public static Mission OpenDuelMission(string scene, CharacterObject duelCharacter, bool spawnBothSidesWithHorse, bool friendlyDuel, bool isInsideSettlement)
	{
		return MissionState.OpenNew("DuelMission", CreateDuelMissionInitializerRecord(scene), (Mission a) => {
            DuelRules.MarkCampaignMission(a);
            return new MissionBehavior[18]
		{
			(MissionBehavior)(object)new MissionCampaignView(),
			new CampaignMissionComponent(),
			new MissionOptionsComponent(),
			new DuelMissionController(duelCharacter, spawnBothSidesWithHorse, friendlyDuel, isInsideSettlement),
			(MissionBehavior)(object)ViewCreator.CreateMissionSingleplayerEscapeMenu(CampaignOptions.IsIronmanMode),
			(MissionBehavior)(object)ViewCreator.CreateMissionAgentStatusUIHandler(a),
			(MissionBehavior)(object)ViewCreator.CreateMissionMainAgentEquipmentController(a),
			(MissionBehavior)(object)new MissionSingleplayerViewHandler(),
			(MissionBehavior)(object)(isInsideSettlement ? new MissionAudienceHandler(0.4f + MBRandom.RandomFloat * 0.3f) : null),
			(MissionBehavior)new MissionBoundaryWallView(),
			(MissionBehavior)new MissionItemContourControllerView(),
			(MissionBehavior)new MissionAgentContourControllerView(),
			(MissionBehavior)new MissionGauntletOptionsUIHandler(),
			new AgentHumanAILogic(),
			(MissionBehavior)(object)ViewCreator.CreateOptionsUIHandler(),
			(MissionBehavior)(object)ViewCreator.CreateMissionLeaveView(),
			(MissionBehavior)(object)ViewCreator.CreateSingleplayerMissionKillNotificationUIHandler(),
			(MissionBehavior)(object)ViewCreator.CreatePhotoModeView()
		}; });
	}
}

