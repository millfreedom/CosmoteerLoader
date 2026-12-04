using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a change to a CrewSource's role.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct SourceRoleChange(PartInfo SourcePart, int FromRoleID, int ToRoleID)
{
	[Serialize]
	public PartInfo SourcePart = SourcePart;

	[Serialize]
	public int FromRoleID = FromRoleID;

	[Serialize]
	public int ToRoleID = ToRoleID;

	/// <summary>
	/// Reverses this SourceRoleChange.
	/// </summary>
	public readonly SourceRoleChange Reverse()
	{
		return new SourceRoleChange(SourcePart, ToRoleID, FromRoleID);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out PartInfo SourcePart, out int FromRoleID, out int ToRoleID)
	{
		SourcePart = this.SourcePart;
		FromRoleID = this.FromRoleID;
		ToRoleID = this.ToRoleID;
	}
}
