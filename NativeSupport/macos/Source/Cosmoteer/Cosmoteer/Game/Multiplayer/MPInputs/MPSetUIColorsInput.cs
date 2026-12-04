using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts.UI;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets multiple PartUIColor values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetUIColors")]
internal class MPSetUIColorsInput : MPInput
{
	/// <summary>
	/// A dictionary mapping PartUIColor components to their new values.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<(PartUIColor?, Color)> ColorValues { get; } = new List<(PartUIColor, Color)>();

	/// <summary>
	/// Gets or sets whether this command is being invoked from build mode.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsBuildMode { get; set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => ColorValues.Count == 0;

	/// <summary>
	/// Creates a new MPSetUIColorsInput.
	/// </summary>
	public MPSetUIColorsInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetUIColorsInput that sets the specified PartUIColor to the specified color.
	/// </summary>
	public MPSetUIColorsInput(PartUIColor uiColor, Color color)
	{
		if (uiColor == null)
		{
			throw new ArgumentNullException("uiColor");
		}
		ColorValues.Add((uiColor, color));
	}

	/// <summary>
	/// Creates a new MPSetUIColorsInput that sets the specified PartUIColor components to the specified colors.
	/// </summary>
	public MPSetUIColorsInput(IDictionary<PartUIColor, Color> colorValues)
	{
		if (colorValues == null)
		{
			throw new ArgumentNullException("colorValues");
		}
		foreach (KeyValuePair<PartUIColor, Color> kvp in colorValues)
		{
			ColorValues.Add((kvp.Key, kvp.Value));
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		foreach (var (uiColor, newColor) in ColorValues)
		{
			if (uiColor != null && (force || (uiColor.Ship != null && uiColor.IsOperational && uiColor.Ship.ExistsInSim(game.Sim) && !uiColor.Part.IsDestroyed && ((IsBuildMode && uiColor.Rules.AlwaysAllowInBuildMode && uiColor.Ship.IsConstructionLegal) || !uiColor.Rules.RequiresCommand || uiColor.Ship.Commands.CanExecuteCommandsFrom(playerIndex)))))
			{
				uiColor.Color = newColor;
			}
		}
	}
}
