using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Resources;

/// <summary>
/// Stores rules for resource rarity types.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceRarityRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseFogDot = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public int BucketOrder;

	[Serialize(Optional = true)]
	public Sprite FogDotSprite;

	[Serialize(Optional = true)]
	[PortableHash]
	public float FogDotSizeExponent;
}
