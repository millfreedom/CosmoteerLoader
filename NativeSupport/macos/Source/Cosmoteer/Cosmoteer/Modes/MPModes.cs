using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Halfling;
using Halfling.Network.Rpc;

namespace Cosmoteer.Modes;

/// <summary>
/// Provides access to all of the multiplayer game modes.
/// </summary>
internal static class MPModes
{
	/// <summary>
	/// Stores information about a single game mode.
	/// </summary>
	public struct ModeInfo
	{
		public MPGameModeConfigAttribute Metadata;

		public Type ConfigGuiType;

		public MPModeConfigGui ConfigGuiPrototype;
	}

	/// <summary>
	/// Implements the IGameInfo interface for the purposes of creating the mode prototypes.
	/// </summary>
	private class PrototypeGameInfo : MPModeConfigGui.IGameInfo
	{
		public static readonly PrototypeGameInfo Instance = new PrototypeGameInfo();

		public bool IsHost => false;

		public bool IsPrototype => true;

		public RpcManager RpcManager
		{
			get
			{
				throw new NotSupportedException();
			}
		}

		public MPModeConfigGui.IPlayerInfo LocalPlayer
		{
			get
			{
				throw new NotSupportedException();
			}
		}

		public IEnumerable<MPModeConfigGui.IPlayerInfo> Players
		{
			get
			{
				throw new NotSupportedException();
			}
		}

		public event EventHandler<MPModeConfigGui.PlayerEventArgs> PlayerAdded
		{
			add
			{
				throw new NotSupportedException();
			}
			remove
			{
				throw new NotSupportedException();
			}
		}

		public event EventHandler<MPModeConfigGui.PlayerEventArgs> PlayerRemoved
		{
			add
			{
				throw new NotSupportedException();
			}
			remove
			{
				throw new NotSupportedException();
			}
		}

		private PrototypeGameInfo()
		{
		}
	}

	/// <summary>
	/// Gets a collection of all of the multiplayer game modes in the order in which they should be shown to the player.
	/// </summary>
	public static ReadOnlyCollection<ModeInfo> ModesInOrder { get; }

	/// <summary>
	/// Gets a dictionary that maps mode IDs to the mode information.
	/// </summary>
	public static ReadOnlyDictionary<string, ModeInfo> ModesByID { get; }

	/// <summary>
	/// Initializes the collections of game modes.
	/// </summary>
	static MPModes()
	{
		List<ModeInfo> modesInOrder = new List<ModeInfo>();
		Dictionary<string, ModeInfo> modesByID = new Dictionary<string, ModeInfo>();
		IEnumerable<(Type, MPGameModeConfigAttribute)> modes = Util.GetTypesWithAttribute<MPGameModeConfigAttribute>(typeof(MPModeConfigGui));
		ModeInfo modeInfo = default;
		foreach (var item in modes.OrderBy(((Type Type, MPGameModeConfigAttribute Attribute) m) => m.Attribute.SortOrder))
		{
			Type type = item.Item1;
			MPGameModeConfigAttribute attr = (modeInfo.Metadata = item.Item2);
			modeInfo.ConfigGuiType = type;
			modeInfo.ConfigGuiPrototype = (MPModeConfigGui)Activator.CreateInstance(type, PrototypeGameInfo.Instance);
			modesInOrder.Add(modeInfo);
			modesByID.Add(attr.ID, modeInfo);
		}
		ModesInOrder = modesInOrder.AsReadOnly();
		ModesByID = new ReadOnlyDictionary<string, ModeInfo>(modesByID);
	}
}
