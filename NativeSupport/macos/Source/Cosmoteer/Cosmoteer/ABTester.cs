using Halfling;

namespace Cosmoteer;

/// <summary>
/// Assists with reporting of A/B test results.
/// </summary>
internal static class ABTester
{
	/// <summary>
	/// Reports an A/B test result to the specified metrics key.
	/// </summary>
	public static async void Report(string key)
	{
		try
		{
			await Util.DownloadStringAsync("https://cosmoteer.net/abtests/" + key + ".txt");
		}
		catch
		{
		}
	}
}
