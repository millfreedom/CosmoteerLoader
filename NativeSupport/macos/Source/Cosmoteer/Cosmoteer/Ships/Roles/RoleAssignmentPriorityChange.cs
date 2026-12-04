using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a change to a role's assignment priority.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct RoleAssignmentPriorityChange(int RoleID, int FromPriority, int ToPriority)
{
	[Serialize]
	public int RoleID = RoleID;

	[Serialize]
	public int FromPriority = FromPriority;

	[Serialize]
	public int ToPriority = ToPriority;

	/// <summary>
	/// Returns the reverse of this RoleAssignmentPriorityChange.
	/// </summary>
	public readonly RoleAssignmentPriorityChange Reverse()
	{
		return this with
		{
			FromPriority = ToPriority,
			ToPriority = FromPriority
		};
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out int RoleID, out int FromPriority, out int ToPriority)
	{
		RoleID = this.RoleID;
		FromPriority = this.FromPriority;
		ToPriority = this.ToPriority;
	}
}
