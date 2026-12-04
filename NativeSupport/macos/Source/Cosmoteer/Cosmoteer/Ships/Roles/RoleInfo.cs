using System;
using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a role being added or removed.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct RoleInfo
{
	[Serialize]
	public Role Role;

	[Serialize]
	public int Index;

	/// <summary>
	/// Stores information about a role being added or removed.
	/// </summary>
	public RoleInfo(Role Role, int Index)
	{
		this.Role = Role ?? throw new ArgumentNullException("Role");
		this.Index = Index;
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out Role Role, out int Index)
	{
		Role = this.Role;
		Index = this.Index;
	}
}
