using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Data;

/// <summary>
/// Stores rules about a post shader option.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PostShaderRules
{
	[Serialize]
	public KeyString NameKey;

	[Serialize(Optional = true)]
	public IMaterial? Material;
}
