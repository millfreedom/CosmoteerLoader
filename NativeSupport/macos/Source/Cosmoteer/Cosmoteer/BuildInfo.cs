using System;
using System.Globalization;
using Cosmoteer.Properties;

namespace Cosmoteer;

/// <summary>
/// Contains information about the current build.
/// </summary>
internal static class BuildInfo
{
	/// <summary>
	/// The date and time at which the build was created.
	/// </summary>
	public static DateTime BuildDate { get; } = DateTime.Parse(Cosmoteer.Properties.Resources.BuildDate.Trim(), CultureInfo.InvariantCulture);

	/// <summary>
	/// The hash of the git commit checked out when the build was created.
	/// </summary>
	public static string GitCommitHash { get; } = Cosmoteer.Properties.Resources.GitHash.Trim();
}
