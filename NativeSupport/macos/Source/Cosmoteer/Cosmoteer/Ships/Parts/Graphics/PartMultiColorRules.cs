using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Stores rules for a part multi color component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MultiColor")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartMultiColorRules : PartComponentRules
{
	[Serialize(Optional = true)]
	public ID<PartComponentRules>[]? Colors;

	[Serialize(Optional = true)]
	[PortableHash]
	public BuffMultiProxyRules? ViaBuffs;

	[Serialize]
	public MultiValueMode RGBMode = MultiValueMode.Multiply;

	[Serialize]
	public MultiValueMode AMode = MultiValueMode.Multiply;

	[Serialize(Optional = true)]
	public bool InvertRGB;

	[Serialize(Optional = true)]
	public bool InvertA;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartMultiColor(this);
	}
}
