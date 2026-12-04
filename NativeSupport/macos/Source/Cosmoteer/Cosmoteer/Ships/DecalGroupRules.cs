using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// Stores rules related to decal categories.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class DecalGroupRules
{
	[Serialize]
	public AbsolutePath[] Folders;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public ISprite Icon;

	[Serialize(Optional = true)]
	public KeyString? IconTextKey;
}
