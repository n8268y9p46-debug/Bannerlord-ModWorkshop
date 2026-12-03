using System;
using System.Collections.Generic;
using System.Linq;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace PrisonerConscription;

public class PrisonerConscriptionBehavior : MissionLogic
{
	private bool _hasTriggered = false;

	private float _timer = 0f;

	private const int ENGINE_HARD_LIMIT = 1000;

	private const float SPAWN_DISTANCE = 15f;

	private const float UNIT_SPACING_WIDTH = 1f;

	private const float UNIT_SPACING_DEPTH = 1.5f;

	private const int MAX_UNITS_PER_ROW = 40;

	private const FormationClass CANNON_FODDER_CLASS = FormationClass.Infantry;

	private bool Settings_EnableInquiry => GlobalSettings<PrisonerSettings>.Instance?.EnableInquiry ?? true;

	private int Settings_MaxPrisonerLimit => GlobalSettings<PrisonerSettings>.Instance?.MaxPrisonerLimit ?? 200;

	private float Settings_HealthMultiplier => GlobalSettings<PrisonerSettings>.Instance?.HealthMultiplier ?? 0.5f;

	private int Settings_MinTier => GlobalSettings<PrisonerSettings>.Instance?.MinTier ?? 0;

	public override void AfterStart()
	{
		base.AfterStart();
		_hasTriggered = false;
		_timer = 0f;
	}

	public override void OnMissionTick(float dt)
	{
		base.OnMissionTick(dt);
		if (Mission.Current.MainAgent == null || !Mission.Current.MainAgent.IsActive() || Mission.Current.Mode != MissionMode.Battle || _hasTriggered)
		{
			return;
		}
		_timer += dt;
		if (!(_timer >= 4f))
		{
			return;
		}
		_hasTriggered = true;
		try
		{
			CheckAndExecuteLogic();
		}
		catch (Exception ex)
		{
			InformationManager.DisplayMessage(new InformationMessage("[战俘营] 异常: " + ex.Message, Colors.Red));
		}
	}

	private void CheckAndExecuteLogic()
	{
		MapEvent playerMapEvent = MapEvent.PlayerMapEvent;
		if (playerMapEvent == null)
		{
			return;
		}
		bool flag = false;
		string unitName = "炮灰";
		bool isSiegeDefenseOwnFief = false;
		if (playerMapEvent.IsFieldBattle && !playerMapEvent.IsHideoutBattle)
		{
			flag = true;
			unitName = "团战炮灰";
		}
		else if (playerMapEvent.IsSiegeAssault)
		{
			if (!playerMapEvent.IsSallyOut)
			{
				flag = true;
				if (Mission.Current.PlayerTeam.Side == BattleSideEnum.Defender)
				{
					if (Settlement.CurrentSettlement != null && Settlement.CurrentSettlement.OwnerClan == Clan.PlayerClan)
					{
						isSiegeDefenseOwnFief = true;
						unitName = "守城死士";
					}
					else
					{
						unitName = "协防炮灰";
					}
				}
				else
				{
					unitName = "攻城死士";
				}
			}
		}
		else if (playerMapEvent.IsSallyOut)
		{
			flag = true;
			unitName = "反突袭死士";
		}
		else if (playerMapEvent.IsSiegeOutside)
		{
			flag = true;
			unitName = "解围炮灰";
		}
		else if (playerMapEvent.IsRaid)
		{
			flag = true;
			unitName = "掠夺炮灰";
		}
		if (!flag)
		{
			return;
		}
		string text = Mission.Current.SceneName?.ToLower() ?? "";
		string[] array = new string[10] { "naval", "ship", "boat", "sea_", "ocean", "water", "island", "beach", "port", "landing" };
		string[] array2 = array;
		foreach (string value in array2)
		{
			if (text.Contains(value))
			{
				return;
			}
		}
		TroopRoster prisonerSource = GetPrisonerSource(isSiegeDefenseOwnFief);
		if (prisonerSource != null && prisonerSource.TotalRegulars > 0)
		{
			if (Settings_EnableInquiry)
			{
				ShowConscriptionInquiry(unitName, isSiegeDefenseOwnFief);
			}
			else
			{
				ExecuteSpawning(unitName, isSiegeDefenseOwnFief);
			}
		}
	}

	private void ShowConscriptionInquiry(string unitName, bool isSiegeDefenseOwnFief)
	{
		string titleText = "战俘征召 | Prisoner Conscription";
		string text = "战场符合条件。是否将 " + unitName + " 编入敢死队冲锋？\n(Conscript prisoners as suicide squad?)";
		InformationManager.ShowInquiry(new InquiryData(titleText, text, isAffirmativeOptionShown: true, isNegativeOptionShown: true, "征召 (Yes)", "保留 (No)", delegate
		{
			ExecuteSpawning(unitName, isSiegeDefenseOwnFief);
		}, delegate
		{
			InformationManager.DisplayMessage(new InformationMessage("[战俘营] 取消征召。", Colors.Yellow));
		}), pauseGameActiveState: true);
	}

	private void ExecuteSpawning(string unitName, bool isSiegeDefenseOwnFief)
	{
		int num = Mission.Current.AllAgents.Count((Agent a) => a.IsActive());
		int num2 = 1000 - num;
		if (num2 <= 0 && !isSiegeDefenseOwnFief)
		{
			InformationManager.DisplayMessage(new InformationMessage("[战俘营] 战场人数已满，无法增援。", Colors.Yellow));
			return;
		}
		TroopRoster prisonerSource = GetPrisonerSource(isSiegeDefenseOwnFief);
		if (prisonerSource == null || prisonerSource.TotalRegulars == 0)
		{
			return;
		}
		List<CharacterObject> list = new List<CharacterObject>();
		for (int num3 = 0; num3 < prisonerSource.Count; num3++)
		{
			CharacterObject characterAtIndex = prisonerSource.GetCharacterAtIndex(num3);
			int elementNumber = prisonerSource.GetElementNumber(num3);
			if (!characterAtIndex.IsHero && characterAtIndex.Tier >= Settings_MinTier)
			{
				for (int num4 = 0; num4 < elementNumber; num4++)
				{
					list.Add(characterAtIndex);
				}
			}
		}
		int val = list.Count;
		if (!isSiegeDefenseOwnFief)
		{
			val = Math.Min(list.Count, Settings_MaxPrisonerLimit);
		}
		val = Math.Min(val, num2);
		if (val <= 0)
		{
			return;
		}
		Formation formation = Mission.Current.PlayerTeam.GetFormation(FormationClass.Infantry);
		if (formation != null)
		{
			formation.SetControlledByAI(isControlledByAI: false);
			formation.SetArrangementOrder(ArrangementOrder.ArrangementOrderLine);
			formation.SetFiringOrder(FiringOrder.FiringOrderHoldYourFire);
		}
		MatrixFrame frame = Mission.Current.MainAgent.Frame;
		Vec3 vec = frame.origin + frame.rotation.f * 15f;
		if (IsPositionRisky(vec))
		{
			vec = frame.origin - frame.rotation.f * 5f;
			if (IsPositionRisky(vec))
			{
				return;
			}
		}
		Monster monster = MBObjectManager.Instance.GetObject<Monster>("human");
		int num5 = 0;
		for (int num6 = 0; num6 < val; num6++)
		{
			Vec3 targetPos = CalculateFormationPosition(frame, vec, num6);
			Vec3 safeGroundPosition = GetSafeGroundPosition(targetPos);
			if (safeGroundPosition.z > -500f && !IsPositionRisky(safeGroundPosition) && SpawnSingleUnit(list[num6], formation, safeGroundPosition, monster))
			{
				num5++;
			}
		}
		if (num5 > 0 && formation != null)
		{
			formation.SetMovementOrder(MovementOrder.MovementOrderCharge);
			InformationManager.DisplayMessage(new InformationMessage($"[战俘营] {num5} 名{unitName}已编入【步兵队(I)】正在冲锋！", Colors.Green));
		}
	}

	private bool IsPositionRisky(Vec3 pos)
	{
		float groundHeightAtPosition = Mission.Current.Scene.GetGroundHeightAtPosition(pos);
		if (groundHeightAtPosition < -500f)
		{
			return true;
		}
		return false;
	}

	private bool SpawnSingleUnit(CharacterObject troop, Formation targetFormation, Vec3 spawnPos, Monster monster)
	{
		try
		{
			Equipment equipment = troop.FirstBattleEquipment.Clone();
			StripNonMeleeWeapons(equipment);
			PartyBase partyBase = Settlement.CurrentSettlement?.Party ?? PartyBase.MainParty;
			PartyAgentOrigin agentOrigin = new PartyAgentOrigin(partyBase, troop);
			Vec2 direction = Mission.Current.MainAgent.LookDirection.AsVec2;
			AgentBuildData agentBuildData = new AgentBuildData(agentOrigin).Team(Mission.Current.PlayerTeam).Banner(Mission.Current.PlayerTeam.Banner).Equipment(equipment)
				.NoHorses(noHorses: true)
				.Formation(targetFormation)
				.Monster(monster)
				.CivilianEquipment(civilianEquipment: false)
				.InitialPosition(in spawnPos)
				.InitialDirection(in direction);
			Agent agent = Mission.Current.SpawnAgent(agentBuildData);
			if (agent != null)
			{
				agent.Health = agent.HealthLimit * Settings_HealthMultiplier;
				agent.UpdateSpawnEquipmentAndRefreshVisuals(equipment);
				EquipmentIndex equipmentIndex = EquipmentIndex.None;
				for (EquipmentIndex equipmentIndex2 = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex2 < EquipmentIndex.ExtraWeaponSlot; equipmentIndex2++)
				{
					if (!equipment[equipmentIndex2].IsEmpty && equipment[equipmentIndex2].Item.PrimaryWeapon.IsMeleeWeapon)
					{
						equipmentIndex = equipmentIndex2;
						break;
					}
				}
				if (equipmentIndex != EquipmentIndex.None)
				{
					agent.TryToWieldWeaponInSlot(equipmentIndex, Agent.WeaponWieldActionType.Instant, isWieldedOnSpawn: false);
					agent.SetWieldedItemIndexAsClient(Agent.HandIndex.MainHand, equipmentIndex, isWieldedInstantly: true, isWieldedOnSpawn: false, 0);
				}
				agent.SetWatchState(Agent.WatchState.Alarmed);
				agent.SetMorale(100f);
				agent.Formation = targetFormation;
				agent.SetTeam(Mission.Current.PlayerTeam, sync: true);
				return true;
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	private void StripNonMeleeWeapons(Equipment equipment)
	{
		for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex < EquipmentIndex.ExtraWeaponSlot; equipmentIndex++)
		{
			EquipmentElement equipmentElement = equipment[equipmentIndex];
			if (equipmentElement.Item != null)
			{
				bool isMeleeWeapon = equipmentElement.Item.PrimaryWeapon.IsMeleeWeapon;
				bool isShield = equipmentElement.Item.PrimaryWeapon.IsShield;
				if (!isMeleeWeapon && !isShield)
				{
					equipment.AddEquipmentToSlotWithoutAgent(equipmentIndex, new EquipmentElement(null));
				}
			}
		}
	}

	private Vec3 CalculateFormationPosition(MatrixFrame playerFrame, Vec3 centerPos, int index)
	{
		int num = index / 40;
		int num2 = index % 40;
		float num3 = (float)(((num2 % 2 == 0) ? 1 : (-1)) * ((num2 + 1) / 2)) * 1f;
		float num4 = (float)num * 1.5f * -1f;
		Vec3 s = playerFrame.rotation.s;
		Vec3 f = playerFrame.rotation.f;
		return centerPos + s * num3 + f * num4;
	}

	private Vec3 GetSafeGroundPosition(Vec3 targetPos)
	{
		float groundHeightAtPosition = Mission.Current.Scene.GetGroundHeightAtPosition(targetPos);
		if (groundHeightAtPosition < -500f || Math.Abs(groundHeightAtPosition - Mission.Current.MainAgent.Position.z) > 20f)
		{
			return new Vec3(0f, 0f, -999f);
		}
		return new Vec3(targetPos.x, targetPos.y, groundHeightAtPosition);
	}

	public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
	{
		if (affectedAgent == null || agentState != AgentState.Killed || !(affectedAgent.Origin is PartyAgentOrigin partyAgentOrigin) || affectedAgent.Team != Mission.Current.PlayerTeam || affectedAgent.Formation == null || affectedAgent.Formation.FormationIndex != FormationClass.Infantry || !(partyAgentOrigin.Troop is CharacterObject characterObject))
		{
			return;
		}
		if (MapEvent.PlayerMapEvent != null && MapEvent.PlayerMapEvent.IsSiegeAssault && Mission.Current.PlayerTeam.Side == BattleSideEnum.Defender && Settlement.CurrentSettlement?.OwnerClan == Clan.PlayerClan && Settlement.CurrentSettlement != null)
		{
			TroopRoster prisonRoster = Settlement.CurrentSettlement.Party.PrisonRoster;
			if (prisonRoster.GetTroopCount(characterObject) > 0)
			{
				prisonRoster.AddToCounts(characterObject, -1);
				return;
			}
		}
		if (MobileParty.MainParty.PrisonRoster.GetTroopCount(characterObject) > 0)
		{
			MobileParty.MainParty.PrisonRoster.AddToCounts(characterObject, -1);
		}
	}

	private TroopRoster GetPrisonerSource(bool isSiegeDefenseOwnFief)
	{
		if (isSiegeDefenseOwnFief && Settlement.CurrentSettlement != null)
		{
			return Settlement.CurrentSettlement.Party.PrisonRoster;
		}
		return MobileParty.MainParty.PrisonRoster;
	}
}
