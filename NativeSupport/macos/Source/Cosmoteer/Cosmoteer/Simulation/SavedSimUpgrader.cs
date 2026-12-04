using System;
using Cosmoteer.Game;
using Halfling;
using Halfling.ObjectBits;

namespace Cosmoteer.Simulation;

/// <summary>
/// Performs operations necessary for upgrading saved sim data from an old version to the latest version.
/// </summary>
internal static class SavedSimUpgrader
{
	/// <summary>
	/// Upgrades the specified ObjectBits saved sim to the latest version,
	/// or throws an IncompatibleSavedGameVersionException if it cannot be upgraded.
	/// </summary>
	public static void Upgrade(OBNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		if (App.ObjectBitsSerializer.ReadOptionalFromPath(node, "Version", 0) != 0)
		{
			throw new IncompatibleSavedGameVersionException();
		}
	}
}
