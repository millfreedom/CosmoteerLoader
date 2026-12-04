using Cosmoteer.Source.Ships.Parts.Regions;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a <see cref="T:Cosmoteer.Ships.Parts.Logic.PartTileScoreValue" /> component.
/// <i>(<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartTileScoreValue" />)</i>
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TileScoreValue")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTileScoreValueRules : BaseTileScoreValueRules
{
	/// <summary>
	/// The region that will be included in the calculations.
	/// </summary>
	[Serialize]
	[PortableHash]
	public IPartRelativeRegion Region;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Falloff;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeSelf;

	public override PartComponent CreateComponent()
	{
		return new PartTileScoreValue(this);
	}
}
