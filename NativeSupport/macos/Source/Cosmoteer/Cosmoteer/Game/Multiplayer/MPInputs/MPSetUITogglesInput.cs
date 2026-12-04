using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts.UI;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets multiple PartUIToggle values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetUIToggles")]
internal class MPSetUITogglesInput : MPInput
{
	/// <summary>
	/// A dictionary mapping PartUIToggle components to their new values.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<(PartUIToggle?, int)> ToggleValues { get; } = new List<(PartUIToggle, int)>();

	/// <summary>
	/// Gets or sets whether this command is being invoked from build mode.
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsBuildMode { get; set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => ToggleValues.Count == 0;

	/// <summary>
	/// Creates a new MPSetUITogglesInput.
	/// </summary>
	public MPSetUITogglesInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetUITogglesInput that sets the specified toggle to the specified value.
	/// </summary>
	public MPSetUITogglesInput(PartUIToggle toggle, int value)
	{
		if (toggle == null)
		{
			throw new ArgumentNullException("toggle");
		}
		ToggleValues.Add((toggle, value));
	}

	/// <summary>
	/// Creates a new MPSetUITogglesInput that sets the specified toggles to the specified values.
	/// </summary>
	public MPSetUITogglesInput(IDictionary<PartUIToggle, int> toggleValues)
	{
		if (toggleValues == null)
		{
			throw new ArgumentNullException("toggleValues");
		}
		foreach (KeyValuePair<PartUIToggle, int> kvp in toggleValues)
		{
			ToggleValues.Add((kvp.Key, kvp.Value));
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
		using TempList<(PartUIToggle, int)> toChange = TempList<(PartUIToggle, int)>.Alloc();
		foreach (var (toggle, value) in ToggleValues)
		{
			if (toggle != null && (force || (toggle.Ship != null && toggle.IsOperational && toggle.Ship.ExistsInSim(game.Sim) && !toggle.Part.IsDestroyed && !game.Mode.IsToggleChoiceLocked(toggle.Part.Rules, toggle.Rules.ToggleID, value, toggle.Ship) && ((IsBuildMode && toggle.Rules.AlwaysAllowInBuildMode && toggle.Ship.IsConstructionLegal) || !toggle.Rules.RequiresCommand || toggle.Ship.Commands.CanExecuteCommandsFrom(playerIndex)))))
			{
				toChange.Add((toggle, value));
			}
		}
		foreach (var item in toChange)
		{
			PartUIToggle toggle2 = item.Item1;
			int value2 = item.Item2;
			toggle2.Mode = value2;
			toggle2.Part.MatchingBlueprintPart?.OnPartUIToggleStatesChanged();
		}
	}
}
