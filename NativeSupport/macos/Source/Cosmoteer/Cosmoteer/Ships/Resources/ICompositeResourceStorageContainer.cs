using System.Collections.Generic;
using Cosmoteer.Ships.Parts.Resources;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Represents an object that owns and contains <see cref="T:Cosmoteer.Ships.Parts.Resources.ISimpleResourceStorage" /> objects.
/// </summary>
internal interface ICompositeResourceStorageContainer
{
	IEnumerable<ISimpleResourceStorage> SubStorages { get; }
}
