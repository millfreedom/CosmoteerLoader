using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Pairs a UI toggle ID with a mode number.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal record struct UIToggleModePair(ID<PartToggleGuiRules> ToggleID, int Mode)
{
	[Serialize]
	[PortableHash]
	public ID<PartToggleGuiRules> ToggleID = ToggleID;

	[Serialize]
	[PortableHash]
	public int Mode = Mode;

	[CompilerGenerated]
	public readonly void Deconstruct(out ID<PartToggleGuiRules> ToggleID, out int Mode)
	{
		ToggleID = this.ToggleID;
		Mode = this.Mode;
	}
}
