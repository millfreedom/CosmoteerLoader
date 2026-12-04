using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Resources;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// A collection of <see cref="T:Cosmoteer.Ships.Resources.CostedQuantities" /> by resource type.
/// </summary>
internal interface IReadOnlyCostedResourceMap : IEnumerable<(ID<ResourceRules> resourceType, IReadOnlyCostedQuantities purchases)>, IEnumerable
{
	/// <summary>
	/// The number of unique resource types in the map with non-zero purchase quantities. 
	/// </summary>
	int Count { get; }

	/// <summary>
	/// Returns a read-only view of the <see cref="T:Cosmoteer.Ships.Resources.CostedQuantities" /> for <paramref name="resourceType" />.
	/// </summary>
	IReadOnlyCostedQuantities GetResources(ID<ResourceRules> resourceType);

	/// <summary>
	/// Returns whether a <see cref="T:Cosmoteer.Ships.Resources.CostedQuantities" /> for <paramref name="resourceType" /> is present, and outputs it if so.
	/// </summary>
	bool TryGetResources(ID<ResourceRules> resourceType, [MaybeNullWhen(false)] out IReadOnlyCostedQuantities resources);

	/// <summary>
	/// Returns the total quantity for a <paramref name="resourceType" />.
	/// </summary>
	int GetTotalQuantity(ID<ResourceRules> resourceType);

	/// <summary>
	/// Returns the total value of all purchases in the map.
	/// </summary>
	int GetTotalValue();
}
