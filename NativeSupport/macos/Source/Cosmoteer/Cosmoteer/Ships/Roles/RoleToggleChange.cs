using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a change to a role's toggle.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct RoleToggleChange(int RoleID, bool ToToggle)
{
	[Serialize]
	public int RoleID = RoleID;

	[Serialize]
	public bool ToToggle = ToToggle;

	public bool FromToggle => !ToToggle;

	/// <summary>
	/// Returns the reverse of this RoleToggleChange.
	/// </summary>
	public readonly RoleToggleChange Reverse()
	{
		return this with
		{
			ToToggle = !ToToggle
		};
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out int RoleID, out bool ToToggle)
	{
		RoleID = this.RoleID;
		ToToggle = this.ToToggle;
	}
}
