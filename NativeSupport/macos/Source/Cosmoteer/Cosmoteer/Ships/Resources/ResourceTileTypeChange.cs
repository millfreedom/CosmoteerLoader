using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Stores information about a change to a flex resource tile's preferred resource type.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct ResourceTileTypeChange(IntVector2 ShipCell, ID<ResourceRules>? FromResourceType, ID<ResourceRules>? ToResourceType)
{
	[Serialize]
	public IntVector2 ShipCell = ShipCell;

	[Serialize]
	public ID<ResourceRules>? FromResourceType = FromResourceType;

	[Serialize]
	public ID<ResourceRules>? ToResourceType = ToResourceType;

	/// <summary>
	/// Reverses this ResourceTileTypeChange.
	/// </summary>
	public readonly ResourceTileTypeChange Reverse()
	{
		return new ResourceTileTypeChange(ShipCell, ToResourceType, FromResourceType);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out IntVector2 ShipCell, out ID<ResourceRules>? FromResourceType, out ID<ResourceRules>? ToResourceType)
	{
		ShipCell = this.ShipCell;
		FromResourceType = this.FromResourceType;
		ToResourceType = this.ToResourceType;
	}
}
