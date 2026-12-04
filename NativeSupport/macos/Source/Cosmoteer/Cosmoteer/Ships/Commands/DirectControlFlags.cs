using System;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Flags indicating which direct control keys are being held by the player.
/// </summary>
[Flags]
public enum DirectControlFlags : byte
{
	Forward = 1,
	Reverse = 2,
	RotateLeft = 4,
	RotateRight = 8,
	StrafeLeft = 0x10,
	StrafeRight = 0x20,
	AutoBrake = 0x40,
	RotateEither = RotateLeft | RotateRight
}
