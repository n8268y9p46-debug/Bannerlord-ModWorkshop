using System.Collections.Generic;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Localization;
using MCM.Abstractions.Base.Global;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;

namespace ClanArmy;

public class CustomArmyModel : ArmyManagementCalculationModel
{
    // The previous campaign model owns all calculations outside clan recruitment.
    private DefaultArmyManagementCalculationModel fallback;
    private ArmyManagementCalculationModel Prev => BaseModel ?? (fallback ??= new DefaultArmyManagementCalculationModel());
    public override float AIMobilePartySizeRatioToCallToArmy => 0.4f;
    public override float PlayerMobilePartySizeRatioToCallToArmy => 0.4f;
    public override float MinimumNeededFoodInDaysToCallToArmy => 5f;
    public override float MaximumDistanceToCallToArmy => 150f;
    public override float MaximumWaitTime => 24f;
    public override int InfluenceValuePerGold => Prev.InfluenceValuePerGold;
    public override int AverageCallToArmyCost => Prev.AverageCallToArmyCost;
    public override int CohesionThresholdForDispersion => Prev.CohesionThresholdForDispersion;
    public override bool CanPlayerCreateArmy(out TextObject disabledReason) => Prev.CanPlayerCreateArmy(out disabledReason);
    public override int CalculatePartyInfluenceCost(MobileParty armyLeaderParty, MobileParty party) => Prev.CalculatePartyInfluenceCost(armyLeaderParty, party);
    public override float DailyBeingAtArmyInfluenceAward(MobileParty armyMemberParty) => Prev.DailyBeingAtArmyInfluenceAward(armyMemberParty);
    public override int CalculateTotalInfluenceCost(Army army, float percentage) => Prev.CalculateTotalInfluenceCost(army, percentage);
    public override float GetPartySizeScore(MobileParty party) => Prev.GetPartySizeScore(party);
    public override bool CheckPartyEligibility(MobileParty party, out TextObject explanation) => Prev.CheckPartyEligibility(party, out explanation);
    public override int GetPartyRelation(Hero hero) => Prev.GetPartyRelation(hero);
    public override ExplainedNumber CalculateDailyCohesionChange(Army army, bool includeDescriptions = false) => Prev.CalculateDailyCohesionChange(army, includeDescriptions);
    public override int CalculateNewCohesion(Army army, PartyBase newParty, int calculatedCohesion, int sign) => Prev.CalculateNewCohesion(army, newParty, calculatedCohesion, sign);
    public override int GetCohesionBoostInfluenceCost(Army army, int percentageToBoost = 100) => Prev.GetCohesionBoostInfluenceCost(army, percentageToBoost);

    public override List<MobileParty> GetMobilePartiesToCallToArmy(MobileParty leaderParty)
    {
        var leaderClan = leaderParty?.LeaderHero?.Clan;
        if (leaderClan == null) return new List<MobileParty>();
        var playerClan = Clan.PlayerClan;
        if (playerClan == null) return new List<MobileParty>();

        var existing = Prev.GetMobilePartiesToCallToArmy(leaderParty);
        var parties = existing == null ? new List<MobileParty>() : new List<MobileParty>(existing);
        parties.RemoveAll(p => p == null);
        var settings = GlobalSettings<ClanArmySettings>.Instance;
        if (leaderClan != playerClan)
        {
            if (settings?.PreventRecruitmentByOthers ?? true)
                parties.RemoveAll(p => p.ActualClan == playerClan);
            return parties;
        }

        if (!CanFormClanArmy(playerClan)) return parties;
        foreach (var component in playerClan.WarPartyComponents)
        {
            var party = component?.MobileParty;
            if (party == null || party == MobileParty.MainParty || party == leaderParty ||
                party.Army != null || !party.IsActive || party.IsDisbanding ||
                party.LeaderHero?.Clan != playerClan || party.MapEvent != null ||
                party.SiegeEvent != null || parties.Contains(party)) continue;
            parties.Add(party);
        }
        return parties;
    }

    internal static bool CanFormClanArmy(Clan clan)
    {
        return clan != null && ((clan.Kingdom != null && !clan.IsUnderMercenaryService) ||
            (GlobalSettings<ClanArmySettings>.Instance?.EnableIndependentArmy ?? true));
    }
}
