namespace Bandit_Black_Hole;

public class Settings
{
	private static Settings _instance;

	public static Settings Instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = new Settings();
			}
			return _instance;
		}
		set
		{
			_instance = value ?? new Settings();
		}
	}

	public int Radius
	{
		get
		{
			if (!SettingsLoader.MCM_Mode)
			{
				return XMLConfig.Instance.Radius;
			}
			return MCMConfig.Instance.Radius;
		}
	}

	public bool Alltypes
	{
		get
		{
			if (!SettingsLoader.MCM_Mode)
			{
				return XMLConfig.Instance.Alltypes;
			}
			return MCMConfig.Instance.Alltypes;
		}
	}

	public bool IncludeDeserters
	{
		get
		{
			if (!SettingsLoader.MCM_Mode)
			{
				return XMLConfig.Instance.IncludeDeserters;
			}
			return MCMConfig.Instance.IncludeDeserters;
		}
	}
}
