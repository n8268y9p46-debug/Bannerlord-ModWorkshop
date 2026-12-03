using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using TaleWorlds.Localization;

namespace Bandit_Black_Hole;

public class MCM_BBH : AttributeGlobalSettings<MCM_BBH>
{
	public override string Id => "BanditBlackHole_MCM";

	public override string DisplayName => new TextObject("{=mcmbbhmodname}Bandit Black Hole").ToString();

	public override string FolderName => "BanditBlackHole";

	public override string FormatType => "json2";

	[SettingPropertyGroup("{=mcmbbhgroup00}This option only applies when you select a choice added by the mod.", GroupOrder = 0)]
	[SettingPropertyInteger("{=mcmbbhtitle00}Radius", 5, 300, "0", Order = 0, HintText = "{=mcmbbhhint00}Sets the radius for pulling bandits. A value between 10 and 30 is recommended. A radius of 50 covers a very large area — roughly the distance between cities.", RequireRestart = false)]
	public int Radius { get; set; } = 30;

	[SettingPropertyGroup("{=mcmbbhtitle01}All types of bandits", GroupOrder = 1)]
	[SettingPropertyBool("{=mcmbbhtitle01}All types of bandits", Order = 1, IsToggle = true, HintText = "{=mcmbbhhint01}All nearby bandits are pulled. If off, only bandits of the same type as the one you encounter will be affected. For example, if you encounter a Forest Bandit, only nearby Forest Bandits will be pulled.", RequireRestart = false)]
	public bool Alltypes { get; set; } = true;

	[SettingPropertyGroup("{=mcmbbhtitle01}All types of bandits", GroupOrder = 1)]
	[SettingPropertyBool("{=mcmbbhtitle02}Include deserters", Order = 1, HintText = "{=mcmbbhhint02}Deserters are always included when initiating a pull. However, if this option is disabled, deserters can only be pulled when you encounter a deserter directly.", RequireRestart = false)]
	public bool IncludeDeserters { get; set; } = true;
}
