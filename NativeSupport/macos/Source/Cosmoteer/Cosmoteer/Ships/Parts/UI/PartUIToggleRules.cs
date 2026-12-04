using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Stores rules for a part UI toggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UIToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartUIToggleRules : OperationalPartComponentRules, IBlueprintComponentMode, IBlueprintComponentToggle
{
	[Serialize]
	[PortableHash]
	public ID<PartToggleGuiRules> ToggleID;

	[Serialize]
	[PortableHash]
	public int Default;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<int>? AvailableChoices;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<int>? ToggledOnChoices;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RememberValue = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequiresCommand = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AlwaysAllowInBuildMode = true;

	/// <summary>
	/// ID of the toggle that determines whether this UIToggle's button is shown when its part is selected.
	/// If this references another <see cref="T:Cosmoteer.Ships.Parts.UI.PartUIToggleRules" />, it additionally controls visibility in blueprint mode.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? VisibilityToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? AutoOnTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? AutoOffTrigger;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartUIToggle(this);
	}

	/// <summary>
	/// Returns the current mode of this component.
	/// </summary>
	public int GetBlueprintMode(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		if (getToggleMode == null)
		{
			throw new ArgumentNullException("getToggleMode");
		}
		return getToggleMode(ToggleID) ?? Default;
	}

	/// <summary>
	/// Returns whether this toggle is currently on.
	/// </summary>
	public bool IsBlueprintToggleOn(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		if (getToggleMode == null)
		{
			throw new ArgumentNullException("getToggleMode");
		}
		int mode = getToggleMode(ToggleID) ?? Default;
		return ToggledOnChoices?.Contains(mode) ?? (mode != 0);
	}
}
