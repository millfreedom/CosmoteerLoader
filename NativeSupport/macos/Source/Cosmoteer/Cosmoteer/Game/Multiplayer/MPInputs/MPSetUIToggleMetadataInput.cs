using System;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the UI toggle metadata for a single toggle without modifying the toggle of any physical part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetUIToggleMetadata")]
internal class MPSetUIToggleMetadataInput : MPInput
{
	/// <summary>
	/// The ship with the part whose toggle state is being changed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// The blueprint and/or physical part whose toggle state is being changed.
	/// </summary>
	[Serialize]
	public PartSaveData Part { get; private set; }

	/// <summary>
	/// The ID of the toggle whose state is being changed.
	/// </summary>
	[Serialize]
	public ID<PartToggleGuiRules> ToggleID { get; private set; }

	/// <summary>
	/// The new state of the toggle.
	/// </summary>
	[Serialize]
	public int Mode { get; private set; }

	/// <summary>
	/// Gets or sets whether the blueprint metadata should be changed.
	/// </summary>
	[Serialize]
	public bool BlueprintMode { get; private set; }

	/// <summary>
	/// Creates a new MPSetUIToggleMetadataInput.
	/// </summary>
	public MPSetUIToggleMetadataInput(Ship ship, PartSaveData part, ID<PartToggleGuiRules> toggleID, int mode, bool blueprintMode)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		Part = part;
		ToggleID = toggleID;
		Mode = mode;
		BlueprintMode = blueprintMode;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null)
		{
			(PartSaveData, ID<PartToggleGuiRules>) key = (Part, ToggleID);
			Ship.Metadata.PartUIToggleStates.Set(key, Mode, BlueprintMode);
			Ship.BlueprintParts.GetExactPart(Part)?.OnPartUIToggleStatesChanged();
		}
	}
}
