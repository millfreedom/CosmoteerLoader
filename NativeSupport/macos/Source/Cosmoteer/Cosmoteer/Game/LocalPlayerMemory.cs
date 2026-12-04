using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Formations;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Game;

/// <summary>
/// Stores information that only needs to be remembered for the local player
/// and doesn't need to be tied to a specific player index.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class LocalPlayerMemory
{
	/// <summary>
	/// Gets a modifiable collection of custom player-created formations.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public Dictionary<int, CustomFormation> CustomFormations { get; } = new Dictionary<int, CustomFormation>();

	/// <summary>
	/// Gets a modifiable collection of pinned resources that are displayed in the GUI
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public HashSet<ID<ResourceRules>> PinedResources { get; } = new HashSet<ID<ResourceRules>>();

	/// <summary>
	/// Writes the current player state to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Reads the current player state from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
	}
}
