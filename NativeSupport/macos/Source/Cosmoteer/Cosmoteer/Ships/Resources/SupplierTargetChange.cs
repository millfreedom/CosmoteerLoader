using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Stores information about a change to a supplier part's set of consumer targets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct SupplierTargetChange(PartInfo SupplierPart, PartInfo TargetPart)
{
	[Serialize]
	public PartInfo SupplierPart = SupplierPart;

	[Serialize]
	public PartInfo TargetPart = TargetPart;

	[CompilerGenerated]
	public readonly void Deconstruct(out PartInfo SupplierPart, out PartInfo TargetPart)
	{
		SupplierPart = this.SupplierPart;
		TargetPart = this.TargetPart;
	}
}
