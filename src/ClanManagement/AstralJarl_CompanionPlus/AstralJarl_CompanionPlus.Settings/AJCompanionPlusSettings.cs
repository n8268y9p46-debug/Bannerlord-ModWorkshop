using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace AstralJarl_CompanionPlus.Settings;

internal sealed class AJCompanionPlusSettings : AttributeGlobalSettings<AJCompanionPlusSettings>
{
	public override string Id => "AstralJarl_CompanionPlus";

	public override string DisplayName => "AstralJarl - Companion Plus";

	public override string FolderName => "AstralJarl";

	public override string FormatType => "json2";

	[SettingPropertyBool("{=AJCP_Enable}Enable", Order = 0, RequireRestart = false)]
	public bool Enable { get; set; } = true;

	[SettingPropertyInteger("{=AJCP_ExtraSlots}Extra companion slots (+X)", 0, 200, "0", Order = 1, RequireRestart = false)]
	public int ExtraCompanionSlots { get; set; }

	[SettingPropertyBool("{=AJCP_ProtectOldAge}Protect player companions from OLD AGE", Order = 2, RequireRestart = false)]
	public bool ProtectFromOldAge { get; set; } = true;

	[SettingPropertyBool("{=AJCP_ProtectRandomDeaths}Protect player companions from RANDOM/PERMA deaths", Order = 3, RequireRestart = false)]
	public bool ProtectFromRandomDeaths { get; set; } = true;
}
