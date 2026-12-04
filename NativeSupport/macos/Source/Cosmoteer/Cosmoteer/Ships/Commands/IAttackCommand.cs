namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Exposes the target of an attack command.
/// </summary>
internal interface IAttackCommand
{
	/// <summary>
	/// Gets the ship being targeted by this command.
	/// </summary>
	Ship? Target { get; }
}
