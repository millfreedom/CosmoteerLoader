using Halfling;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores rules about the roles on ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class RoleRules
{
	[Serialize]
	public Color DefaultRoleColor;

	[Serialize]
	public Color NewRoleColor;

	[Serialize]
	public Range<float> RoleColorSRange;

	[Serialize]
	public Range<float> RoleColorVRange;
}
