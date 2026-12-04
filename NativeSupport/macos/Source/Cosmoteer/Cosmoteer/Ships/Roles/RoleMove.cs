using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a role being moved from one index to another.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct RoleMove(int RoleID, int FromIndex, int ToIndex)
{
	[Serialize]
	public int RoleID = RoleID;

	[Serialize]
	public int FromIndex = FromIndex;

	[Serialize]
	public int ToIndex = ToIndex;

	/// <summary>
	/// Returns the reverse of this RoleMove.
	/// </summary>
	public readonly RoleMove Reverse()
	{
		return new RoleMove(RoleID, ToIndex, FromIndex);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out int RoleID, out int FromIndex, out int ToIndex)
	{
		RoleID = this.RoleID;
		FromIndex = this.FromIndex;
		ToIndex = this.ToIndex;
	}
}
