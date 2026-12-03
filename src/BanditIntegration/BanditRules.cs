using System;
namespace Bandit_Black_Hole;
internal static class BanditRules
{
    private static bool IsWarlord(string id) => id?.StartsWith("custom_bandit_warlord_", StringComparison.Ordinal) == true;
    internal static bool IsReserved(bool active, bool battle, bool siege, bool army, bool attached, string id, string target, bool lockedOrder, bool marchingToSiege)
        => !active || battle || siege || army || attached || IsWarlord(id) || IsWarlord(target) || lockedOrder || marchingToSiege;
}
