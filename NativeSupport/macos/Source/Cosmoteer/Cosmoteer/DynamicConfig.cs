using System;
using System.IO;
using Halfling;
using Halfling.Logging;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer;

/// <summary>
/// Contains configuration settings stored on the server so that they can be dynamically changed without pushing a new build.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class DynamicConfig
{
	/// <summary>
	/// Gets the global DynamicConfig instance.
	/// </summary>
	public static DynamicConfig Instance { get; } = new DynamicConfig();

	/// <summary>
	/// Invoked when the dynamic configuration has been updated from the server.
	/// </summary>
	public static event EventHandler<EventArgs>? DynamicConfigUpdated;

	/// <summary>
	/// Private constructor to enforce singleton usage.
	/// </summary>
	private DynamicConfig()
	{
	}

	/// <summary>
	/// Downloads the dynamic configuration from the server.
	/// The global instance object will be updated once the download is complete.
	/// </summary>
	public static async void DownloadDynamicConfig(string configUrl)
	{
		try
		{
			using TextReader reader = new StreamReader(await Util.DownloadFileAsync(configUrl));
			OTFile otf = new OTFile(reader);
			App.ObjectTextSerializer.ReadContent(otf, Instance);
			DynamicConfigUpdated?.Invoke(null, EventArgs.Empty);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
		}
	}
}
