using Cosmoteer.Localization;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Formations;

/// <summary>
/// Stores the rules for a single custom formation slot.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CustomFormationSlotRules
{
	[Serialize]
	public KeyString LetterKey;

	[Serialize]
	public KeyString NameKey;
}
