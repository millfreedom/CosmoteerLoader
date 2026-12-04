using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a change to a role's priority for a particular job.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct RolePriorityChange(int RoleID, PriorityKey PriorityKey, int FromPriority, int ToPriority)
{
	[Serialize]
	public int RoleID = RoleID;

	[Serialize]
	public PriorityKey PriorityKey = PriorityKey;

	[Serialize]
	public int FromPriority = FromPriority;

	[Serialize]
	public int ToPriority = ToPriority;

	/// <summary>
	/// Returns the reverse of this RolePriorityChange.
	/// </summary>
	public readonly RolePriorityChange Reverse()
	{
		return this with
		{
			FromPriority = ToPriority,
			ToPriority = FromPriority
		};
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out int RoleID, out PriorityKey PriorityKey, out int FromPriority, out int ToPriority)
	{
		RoleID = this.RoleID;
		PriorityKey = this.PriorityKey;
		FromPriority = this.FromPriority;
		ToPriority = this.ToPriority;
	}
}
