namespace Bandit_Black_Hole;

public class XMLConfig
{
	private static XMLConfig _instance;

	public static XMLConfig Instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = new XMLConfig();
			}
			return _instance;
		}
		set
		{
			_instance = value ?? new XMLConfig();
		}
	}

	public int Radius { get; set; }

	public bool Alltypes { get; set; }

	public bool IncludeDeserters { get; set; }
}
