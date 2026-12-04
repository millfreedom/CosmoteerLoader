using System;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the UI color metadata for a single color picker without modifying the color of any physical part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetUIColorMetadata")]
internal class MPSetUIColorMetadataInput : MPInput
{
	/// <summary>
	/// The ship with the part whose color value is being changed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// The blueprint and/or physical part whose color value is being changed.
	/// </summary>
	[Serialize]
	public PartSaveData Part { get; private set; }

	/// <summary>
	/// The ID of the color whose state is being changed.
	/// </summary>
	[Serialize]
	public ID<PartColorGuiRules> ColorID { get; private set; }

	/// <summary>
	/// The new color value.
	/// </summary>
	[Serialize]
	public Color Color { get; private set; }

	/// <summary>
	/// Gets or sets whether the blueprint metadata should be changed.
	/// </summary>
	[Serialize]
	public bool BlueprintMode { get; private set; }

	/// <summary>
	/// Creates a new MPSetUIColorMetadataInput.
	/// </summary>
	public MPSetUIColorMetadataInput(Ship ship, PartSaveData part, ID<PartColorGuiRules> colorID, Color color, bool blueprintMode)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		Part = part;
		ColorID = colorID;
		Color = color;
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
			(PartSaveData, ID<PartColorGuiRules>) key = (Part, ColorID);
			Ship.Metadata.PartUIColorValues.Set(key, Color, BlueprintMode);
		}
	}
}
