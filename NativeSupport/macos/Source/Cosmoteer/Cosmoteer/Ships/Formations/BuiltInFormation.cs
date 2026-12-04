using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Formations;

/// <summary>
/// A formation that is built-in to the game as opposed to created by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BuiltInFormation : Formation
{
	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public ISprite Icon;
}
