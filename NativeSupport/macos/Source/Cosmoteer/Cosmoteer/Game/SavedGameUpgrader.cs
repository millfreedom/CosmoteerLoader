using System;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.ObjectBits;

namespace Cosmoteer.Game;

/// <summary>
/// Performs operations necessary for upgrading saved game data from an old version to the latest version.
/// </summary>
internal static class SavedGameUpgrader
{
	/// <summary>
	/// Upgrades the specified ObjectBits saved game to the latest version,
	/// or throws an IncompatibleSavedGameVersionException if it cannot be upgraded.
	/// </summary>
	public static void Upgrade(OBNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		int version = App.ObjectBitsSerializer.ReadOptionalFromPath(node, "Version", 0);
		while (true)
		{
			switch (version)
			{
			case 9:
				break;
			default:
				throw new IncompatibleSavedGameVersionException();
			case 10:
				SavedSimUpgrader.Upgrade(node["Sim"]);
				return;
			}
			version = UpdateDataFromVersion9(node);
			App.ObjectBitsSerializer.Write(node.GetOrMakeChild("Version"), version);
		}
	}

	/// <summary>
	/// Updates the specified saved game from version 9 to version 10.
	/// </summary>
	/// <returns>The new version of the saved game data.</returns>
	private static int UpdateDataFromVersion9(OBNode node)
	{
		return 10;
	}
}
