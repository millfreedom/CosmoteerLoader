using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for ship commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class CommandRules
{
	[Serialize]
	[PortableHash]
	public MoveCommandRules Move;

	[Serialize]
	[PortableHash]
	public AttackCommandRules Attack;

	[Serialize]
	[PortableHash]
	public FollowCommandRules Follow;

	[Serialize]
	[PortableHash]
	public SalvageCommandRules Salvage;

	[Serialize]
	[PortableHash]
	public BaseCommandRules DirectControl;

	[Serialize]
	[PortableHash]
	public FtlGateJumpCommandRules FtlGateJump;

	[Serialize]
	[PortableHash]
	public FtlLocalJumpCommandRules FtlLocalJump;

	[Serialize]
	[PortableHash]
	public WeaponTargetRules WeaponTarget;
}
