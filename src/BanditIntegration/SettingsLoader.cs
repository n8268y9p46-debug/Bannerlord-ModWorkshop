using System.IO;

using System.Xml;
using System.Xml.Serialization;
using TaleWorlds.LinQuick;
using TaleWorlds.ModuleManager;

namespace Bandit_Black_Hole;

public static class SettingsLoader
{
	public static bool MCM_Mode;

	public static Settings LoadSettings(string filepath)
	{
		if (ModuleHelper.GetActiveModules().ContainsQ((ModuleInfo a) => a?.Id == "Bannerlord.MBOptionScreen"))
		{
			
			
			MCM_Mode = true;
		}
		XMLConfig instance;
		using (XmlReader xmlReader = XmlReader.Create(filepath))
		{
			xmlReader.MoveToContent();
			instance = (XMLConfig)new XmlSerializer(typeof(XMLConfig), new XmlRootAttribute
			{
				ElementName = xmlReader.Name
			}).Deserialize(xmlReader);
		}
		XMLConfig.Instance = instance;
		return Settings.Instance;
	}
}


