using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Halfling.Collections;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part mode toggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ModeToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartModeToggleRules : PartComponentRules, IBlueprintComponentToggle
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Mode;

	[PortableHash]
	public HashSet<int> OnModes = new HashSet<int>();

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	/// <summary>
	/// Deserializes a PartModeToggleRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private PartModeToggleRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<int>("OnMode", out var onMode))
		{
			OnModes.Add(onMode);
		}
		if (reader.TryReadFromPath<int[]>("OnModes", out var onModes))
		{
			OnModes.AddRange(onModes);
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartModeToggle(this);
	}

	/// <summary>
	/// Returns whether this toggle is currently on.
	/// </summary>
	public bool IsBlueprintToggleOn(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		if (partRules == null)
		{
			throw new ArgumentNullException("partRules");
		}
		if (getToggleMode == null)
		{
			throw new ArgumentNullException("getToggleMode");
		}
		if (!partRules.ComponentsByID.TryGetValue(Mode, out PartComponentRules modeRules))
		{
			throw new InvalidOperationException($"Part {partRules.ID} has no component {Mode}");
		}
		if (!(modeRules is IBlueprintComponentMode bcm))
		{
			throw new InvalidOperationException($"Component {Mode} does not support sharing blueprint mode state.");
		}
		int mode = bcm.GetBlueprintMode(partRules, getToggleMode);
		return OnModes.Contains(mode) != Invert;
	}
}
