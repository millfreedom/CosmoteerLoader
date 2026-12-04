using System;
using Cosmoteer.Localization;
using Halfling.Audio;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation;

/// <summary>
/// Stores info for a particular speed that can be selected by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal readonly struct GameSpeed : IComparable<GameSpeed>
{
	[Serialize]
	[PortableHash]
	public readonly float Speed;

	[Serialize]
	public readonly KeyString? NameKey;

	[Serialize]
	public readonly KeyString? LongNameKey;

	[Serialize]
	public readonly ISoundEffect? DecreaseToSound;

	[Serialize]
	public readonly ISoundEffect? IncreaseToSound;

	public GameSpeed(float speed)
	{
		DecreaseToSound = null;
		IncreaseToSound = null;
		Speed = speed;
		NameKey = null;
		LongNameKey = null;
		DecreaseToSound = null;
		IncreaseToSound = null;
	}

	int IComparable<GameSpeed>.CompareTo(GameSpeed other)
	{
		return Speed.CompareTo(other.Speed);
	}
}
