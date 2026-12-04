using System;
using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a change to a role's name.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct RoleNameChange
{
	[Serialize]
	public int RoleID;

	[Serialize]
	public string FromName;

	[Serialize]
	public string ToName;

	/// <summary>
	/// Stores information about a change to a role's name.
	/// </summary>
	public RoleNameChange(int RoleID, string FromName, string ToName)
	{
		this.RoleID = RoleID;
		this.FromName = FromName ?? throw new ArgumentNullException("FromName");
		this.ToName = ToName ?? throw new ArgumentNullException("ToName");
	}

	/// <summary>
	/// Returns the reverse of this RoleNameChange.
	/// </summary>
	public readonly RoleNameChange Reverse()
	{
		return new RoleNameChange(RoleID, ToName, FromName);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out int RoleID, out string FromName, out string ToName)
	{
		RoleID = this.RoleID;
		FromName = this.FromName;
		ToName = this.ToName;
	}
}
