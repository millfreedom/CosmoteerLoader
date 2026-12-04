using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a change to a CrewSource's set of targets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct SourceTargetChange(PartInfo SourcePart, PartInfo TargetPart)
{
	[Serialize]
	public PartInfo SourcePart = SourcePart;

	[Serialize]
	public PartInfo TargetPart = TargetPart;

	[CompilerGenerated]
	public readonly void Deconstruct(out PartInfo SourcePart, out PartInfo TargetPart)
	{
		SourcePart = this.SourcePart;
		TargetPart = this.TargetPart;
	}
}
