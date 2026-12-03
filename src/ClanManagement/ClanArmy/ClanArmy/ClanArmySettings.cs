using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace ClanArmy;

public class ClanArmySettings : AttributeGlobalSettings<ClanArmySettings>
{
	public override string Id => "ClanArmySettings";

	public override string DisplayName => "Clan Army";

	public override string FolderName => "ClanArmy";

	public override string FormatType => "json";

	[SettingPropertyGroup("1. 军团组建设置", GroupOrder = 1)]
	[SettingPropertyBool("允许玩家独立建军", Order = 0, RequireRestart = false, HintText = "开启后，允许玩家在雇佣兵或独立家族(无国家)状态下，通过与家族部队对话的方式组建军团。")]
	public bool EnableIndependentArmy { get; set; } = true;

	[SettingPropertyGroup("1. 军团组建设置")]
	[SettingPropertyBool("允许同伴自动建军", Order = 1, RequireRestart = false, HintText = "开启后，满足条件的家族同伴/家属会尝试建立自己的军团(在拥有王国时生效)。")]
	public bool EnableCompanionArmyCreation { get; set; } = true;

	[SettingPropertyGroup("1. 军团组建设置")]
	[SettingPropertyInteger("同伴建军兵力阈值", 30, 300, "0", Order = 2, RequireRestart = false, HintText = "同伴部队的士兵数量只有达到这个数值时，才会尝试建立军团。")]
	public int CompanionArmyThreshold { get; set; } = 80;

	[SettingPropertyGroup("1. 军团组建设置")]
	[SettingPropertyFloatingInteger("同伴建军每日概率", 0f, 1f, "#0%", Order = 3, RequireRestart = false, HintText = "同伴每天尝试组建军团的概率。")]
	public float CompanionArmyCreationChance { get; set; } = 0.3f;

	[SettingPropertyGroup("2. AI行为保护", GroupOrder = 2)]
	[SettingPropertyBool("禁止被其他军团征召", Order = 0, RequireRestart = false, HintText = "防止你的家族部队被王国的其他领主(AI)拉入他们的军团。")]
	public bool PreventRecruitmentByOthers { get; set; } = true;

	[SettingPropertyGroup("2. AI行为保护")]
	[SettingPropertyBool("禁止与驻军互动", Order = 1, RequireRestart = false, HintText = "防止你的家族部队进入城镇/城堡时自动捐赠士兵或拿取士兵。")]
	public bool PreventGarrisonInteraction { get; set; } = true;

	[SettingPropertyGroup("3. 调试与杂项", GroupOrder = 3)]
	[SettingPropertyBool("开启调试日志", Order = 0, RequireRestart = false, HintText = "显示调试日志。")]
	public bool DebugMode { get; set; } = false;
}
