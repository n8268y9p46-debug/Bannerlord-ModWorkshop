using MCM.Abstractions.Base.Global;

namespace Bandit_Black_Hole;

public class MCMConfig
{
	private static MCMConfig _instance;

	public static MCMConfig Instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = new MCMConfig();
			}
			return _instance;
		}
		set
		{
			_instance = value ?? new MCMConfig();
		}
	}

	public int Radius => GlobalSettings<MCM_BBH>.Instance.Radius;

	public bool Alltypes => GlobalSettings<MCM_BBH>.Instance.Alltypes;

	public bool IncludeDeserters => GlobalSettings<MCM_BBH>.Instance.IncludeDeserters;
}
