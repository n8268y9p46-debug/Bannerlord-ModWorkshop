using System.Collections;
using TaleWorlds.MountAndBlade;
namespace MolochsDuels;

internal sealed class FieldDuelCleanup : MissionLogic
{
    private static IDictionary formations;

    // Bound when the battlefield controller creates its shared formation cache.
    internal static void Bind(IDictionary cache) => formations = cache;

    protected override void OnEndMission()
    {
        formations?.Clear();
    }
}
