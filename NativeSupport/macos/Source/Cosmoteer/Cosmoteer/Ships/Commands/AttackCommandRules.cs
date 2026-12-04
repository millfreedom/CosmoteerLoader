using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for attack commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class AttackCommandRules : BaseFollowCommandRules
{
	[Serialize]
	public CommandWidgetRules FocusWidget;
}
