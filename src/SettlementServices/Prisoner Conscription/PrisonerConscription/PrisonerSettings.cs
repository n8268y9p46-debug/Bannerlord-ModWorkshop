using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace PrisonerConscription;

public class PrisonerSettings : AttributeGlobalSettings<PrisonerSettings>
{
	public override string Id => "PrisonerConscription_vFinal";

	public override string DisplayName => "战俘征召令 | Prisoner Conscription";

	public override string FolderName => "PrisonerConscription";

	public override string FormatType => "json";

	[SettingPropertyBool("每次对局前询问 | Ask Before Battle", Order = 0, RequireRestart = false, HintText = "开启：进入战斗时弹窗询问是否征召。\n关闭：跳过询问，只要条件满足直接自动征召。\nEnable: Ask via popup. Disable: Auto-conscript without asking.")]
	public bool EnableInquiry { get; set; } = true;

	[SettingPropertyInteger("最大俘虏上阵人数 | Max Prisoner Limit", 0, 300, "0", Order = 1, RequireRestart = false, HintText = "限制每次战斗最多能上场的俘虏数量。此数量受战场剩余空位限制。\nLimit the maximum number of prisoners fielded per battle. Subject to available battle slots.")]
	public int MaxPrisonerLimit { get; set; } = 200;

	[SettingPropertyFloatingInteger("炮灰血量倍率 | Health Multiplier", 0.1f, 2f, "0%", Order = 2, RequireRestart = false, HintText = "炮灰的生命值倍率。0.5 = 50%血量 (默认)。\nHealth multiplier for conscripted prisoners. 0.5 = 50% HP (Default).")]
	public float HealthMultiplier { get; set; } = 0.5f;

	[SettingPropertyInteger("最低兵种阶级 | Minimum Tier", 0, 6, "0", Order = 3, RequireRestart = false, HintText = "低于此等级的战俘不会被征召。\nPrisoners below this tier will not be conscripted. ")]
	public int MinTier { get; set; } = 0;
}
