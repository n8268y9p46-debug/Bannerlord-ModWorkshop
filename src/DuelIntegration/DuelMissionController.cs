using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace MolochsDuels;

internal class DuelMissionController : MissionLogic
{
	private CharacterObject _duelCharacter;

	private bool _spawnBothSidesWithHorses;

	private bool _duelHasEnded;

	private BasicMissionTimer _duelEndTimer;

	private Agent _playerAgent;

	private Agent _duelAgent;

	private bool _duelWon;

	private bool _friendlyDuel;

	private bool _isInsideSettlement;

	

	public DuelMissionController(CharacterObject duelCharacter, bool spawnBothSidesWithHorses, bool friendlyDuel, bool isInsideSettlement)
	{
		_duelCharacter = duelCharacter;
		_spawnBothSidesWithHorses = spawnBothSidesWithHorses;
		_friendlyDuel = friendlyDuel;
		_isInsideSettlement = isInsideSettlement;
	}

	public override void AfterStart()
	{
		base.Mission.SetMissionMode(MissionMode.Duel, atStart: true);
		_duelHasEnded = false;
		_duelEndTimer = new BasicMissionTimer();
		InitializeMissionTeams();
		MatrixFrame playerSpawnFrame;
		MatrixFrame opponentSpawnFrame;
		if (_isInsideSettlement)
		{
			getArenaSpawnFrames(out playerSpawnFrame, out opponentSpawnFrame);
		}
		else
		{
			GameEntity gameEntity = Mission.Current.Scene.FindEntityWithTag("attacker_infantry") ?? Mission.Current.Scene.FindEntityWithName("sp_attacker_infantry");
			getBattleSpawnFrames(gameEntity.GlobalPosition.AsVec2, out playerSpawnFrame, out opponentSpawnFrame);
		}
		_playerAgent = SpawnAgent(CharacterObject.PlayerCharacter, playerSpawnFrame);
		base.Mission.CameraIsFirstPerson = false;
		_duelAgent = SpawnAgent(_duelCharacter, opponentSpawnFrame);
	}

	public override void OnMissionTick(float dt)
	{
		if (_duelHasEnded && !((double)_duelEndTimer.ElapsedTime <= 4.0))
		{
			GameTexts.SetVariable("leave_key", Game.Current.GameTextManager.GetHotKeyGameTextFromKeyID(HotKeyManager.GetAllCategories().FirstOrDefault((GameKeyContext r) => r.GameKeyCategoryId == "Generic").RegisteredGameKeys[4].KeyboardKey.ToString()).ToString());
			MBInformationManager.AddQuickInformation(GameTexts.FindText("str_duel_has_ended"));
			_duelEndTimer.Reset();
		}
	}

	public override InquiryData OnEndMissionRequest(out bool canLeave)
	{
		canLeave = true;
		return _duelHasEnded ? null : new InquiryData("", GameTexts.FindText("str_give_up_fight").ToString(), isAffirmativeOptionShown: true, isNegativeOptionShown: true, GameTexts.FindText("str_ok").ToString(), GameTexts.FindText("str_cancel").ToString(), base.Mission.OnEndMissionResult, null);
	}

	public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow killingBlow)
	{
		if (!_duelHasEnded && affectedAgent != null && (affectedAgent == _playerAgent || affectedAgent == _duelAgent))
		{
			if (affectedAgent == _duelAgent)
			{
				_duelWon = true;
			}
			_duelHasEnded = true;
		}
	}

	public override bool MissionEnded(ref MissionResult missionResult)
	{
		return false;
	}

	protected override void OnEndMission()
	{
		Campaign.Current.GetCampaignBehavior<DuelCampaignBehavior>().setDuelMissionResult(_duelWon);
	}

	private Agent SpawnAgent(CharacterObject character, MatrixFrame spawnFrame)
	{
		AgentBuildData agentBuildData = new AgentBuildData(character);
		agentBuildData.BodyProperties(character.GetBodyPropertiesMax());
		Team team = ((character == CharacterObject.PlayerCharacter) ? base.Mission.PlayerTeam : base.Mission.PlayerEnemyTeam);
		Mission mission = base.Mission;
		AgentBuildData agentBuildData2 = agentBuildData.Team(team).InitialPosition(in spawnFrame.origin);
		AgentBuildData agentBuildData3 = agentBuildData2.InitialDirection(spawnFrame.rotation.f.AsVec2.Normalized()).NoHorses(!_spawnBothSidesWithHorses).Equipment(character.FirstBattleEquipment)
			.TroopOrigin(GetAgentOrigin(character))
			.ClothingColor1(character.Culture.Color)
			.ClothingColor2(character.Culture.Color2);
		Agent agent = mission.SpawnAgent(agentBuildData3);
		agent.FadeIn();
		if (character == CharacterObject.PlayerCharacter)
		{
			agent.Controller = AgentControllerType.Player;
		}
		if (agent.IsAIControlled)
		{
			agent.SetWatchState(Agent.WatchState.Alarmed);
		}
		agent.WieldInitialWeapons();
		return agent;
	}

	private IAgentOriginBase GetAgentOrigin(CharacterObject character)
	{
		IAgentOriginBase result;
		if (_friendlyDuel)
		{
			IAgentOriginBase agentOriginBase = new SimpleAgentOrigin(character, character.Level);
			result = agentOriginBase;
		}
		else
		{
			IAgentOriginBase agentOriginBase = new PartyAgentOrigin(character.HeroObject.PartyBelongedTo.Party, character, character.Level);
			result = agentOriginBase;
		}
		return result;
	}

	private void InitializeMissionTeams()
	{
		base.Mission.Teams.Add(BattleSideEnum.Defender, Hero.MainHero.MapFaction.Color, Hero.MainHero.MapFaction.Color2, Hero.MainHero.Clan.Banner);
		base.Mission.Teams.Add(BattleSideEnum.Attacker, _duelCharacter.Culture.Color, _duelCharacter.Culture.Color2, _duelCharacter.HeroObject.Clan.Banner);
		base.Mission.PlayerTeam = base.Mission.Teams.Defender;
	}

	private void getBattleSpawnFrames(Vec2 spawnPoint, out MatrixFrame playerSpawnFrame, out MatrixFrame opponentSpawnFrame)
	{
		float height = 0f;
		Vec2 point = new Vec2(spawnPoint.X, spawnPoint.Y + 10f);
		base.Mission.Scene.GetHeightAtPoint(point, BodyFlags.Disabled | BodyFlags.Dynamic | BodyFlags.OnlyCollideWithRaycast | BodyFlags.AILimiter | BodyFlags.Ragdoll | BodyFlags.RagdollLimiter | BodyFlags.DroppedItem | BodyFlags.DoNotCollideWithRaycast | BodyFlags.AgentOnly, ref height);
		Vec3 o = new Vec3(point.X, point.Y, height);
		Mat3 rot = new Mat3(in Vec3.Side, new Vec3(0f, -1f), in Vec3.Up);
		Vec2 point2 = new Vec2(spawnPoint.X, spawnPoint.Y - 10f);
		base.Mission.Scene.GetHeightAtPoint(point2, BodyFlags.Disabled | BodyFlags.Dynamic | BodyFlags.OnlyCollideWithRaycast | BodyFlags.AILimiter | BodyFlags.Ragdoll | BodyFlags.RagdollLimiter | BodyFlags.DroppedItem | BodyFlags.DoNotCollideWithRaycast | BodyFlags.AgentOnly, ref height);
		Vec3 o2 = new Vec3(point2.X, point2.Y, height);
		Mat3 rot2 = new Mat3(in Vec3.Side, in Vec3.Forward, in Vec3.Up);
		playerSpawnFrame = new MatrixFrame(in rot, in o);
		opponentSpawnFrame = new MatrixFrame(in rot2, in o2);
	}

	private void getArenaSpawnFrames(out MatrixFrame playerSpawnFrame, out MatrixFrame opponentSpawnFrame)
	{
		List<MatrixFrame> list = (from e in base.Mission.Scene.FindEntitiesWithTag("sp_arena")
			select e.GetGlobalFrame()).ToList();
		for (int num = 0; num < list.Count; num++)
		{
			MatrixFrame value = list[num];
			value.rotation.OrthonormalizeAccordingToForwardAndKeepUpAsZAxis();
			list[num] = value;
		}
		playerSpawnFrame = list.GetRandomElement();
		list.Remove(playerSpawnFrame);
		opponentSpawnFrame = list.GetRandomElement();
	}

	private Vec2 getMiddlePoint(Vec3 pointA, Vec3 pointB)
	{
		return new Vec2((float)(((double)pointA.X + (double)pointB.X) / 2.0), (float)(((double)pointA.Y + (double)pointB.Y) / 2.0));
	}
}


