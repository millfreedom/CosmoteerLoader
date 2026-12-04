using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Stores information about a change to a resource supplier or consumer's toggle state.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct ResourceToggleChange(PartInfo Part, ID<PartComponentRules> ComponentID, bool ToToggle)
{
	[Serialize]
	public PartInfo Part = Part;

	[Serialize]
	public ID<PartComponentRules> ComponentID = ComponentID;

	[Serialize]
	public bool ToToggle = ToToggle;

	public readonly bool FromToggle => !ToToggle;

	/// <summary>
	/// Reverses this ResourceToggleChange.
	/// </summary>
	public readonly ResourceToggleChange Reverse()
	{
		return new ResourceToggleChange(Part, ComponentID, FromToggle);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out PartInfo Part, out ID<PartComponentRules> ComponentID, out bool ToToggle)
	{
		Part = this.Part;
		ComponentID = this.ComponentID;
		ToToggle = this.ToToggle;
	}
}
