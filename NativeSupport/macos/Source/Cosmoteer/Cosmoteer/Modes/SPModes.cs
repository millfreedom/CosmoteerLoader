using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Halfling;

namespace Cosmoteer.Modes;

/// <summary>
/// Provides access to all of the single-player game modes.
/// </summary>
internal static class SPModes
{
	/// <summary>
	/// Stores information about a single game mode.
	/// </summary>
	public struct ModeInfo
	{
		public SPGameModeConfigAttribute Metadata;

		public Type ConfigGuiType;
	}

	/// <summary>
	/// Gets a collection of all of the single-player game modes in the order in which they should be shown to the player.
	/// </summary>
	public static ReadOnlyCollection<ModeInfo> ModesInOrder { get; }

	/// <summary>
	/// Gets a dictionary that maps mode IDs to the mode information.
	/// </summary>
	public static ReadOnlyDictionary<string, ModeInfo> ModesByID { get; }

	/// <summary>
	/// Initializes the collections of game modes.
	/// </summary>
	static SPModes()
	{
		List<ModeInfo> modesInOrder = new List<ModeInfo>();
		Dictionary<string, ModeInfo> modesByID = new Dictionary<string, ModeInfo>();
		IEnumerable<(Type, SPGameModeConfigAttribute)> modes = Util.GetTypesWithAttribute<SPGameModeConfigAttribute>(typeof(SPModeConfigGui));
		ModeInfo modeInfo = default;
		foreach (var item in modes.OrderBy(((Type Type, SPGameModeConfigAttribute Attribute) m) => m.Attribute.SortOrder))
		{
			Type type = item.Item1;
			SPGameModeConfigAttribute attr = (modeInfo.Metadata = item.Item2);
			modeInfo.ConfigGuiType = type;
			modesInOrder.Add(modeInfo);
			modesByID.Add(attr.ID, modeInfo);
		}
		ModesInOrder = modesInOrder.AsReadOnly();
		ModesByID = new ReadOnlyDictionary<string, ModeInfo>(modesByID);
	}
}
