using System.Runtime.CompilerServices;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a change to a role's color.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal record struct RoleColorChange(int RoleID, Color FromColor, Color ToColor)
{
	[Serialize]
	public int RoleID = RoleID;

	[Serialize]
	public Color FromColor = FromColor;

	[Serialize]
	public Color ToColor = ToColor;

	/// <summary>
	/// Returns the reverse of this RoleColorChange.
	/// </summary>
	public readonly RoleColorChange Reverse()
	{
		return new RoleColorChange(RoleID, ToColor, FromColor);
	}

	[CompilerGenerated]
	public readonly void Deconstruct(out int RoleID, out Color FromColor, out Color ToColor)
	{
		RoleID = this.RoleID;
		FromColor = this.FromColor;
		ToColor = this.ToColor;
	}
}
