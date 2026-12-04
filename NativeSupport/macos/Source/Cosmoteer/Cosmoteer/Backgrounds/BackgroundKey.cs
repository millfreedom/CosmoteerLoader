using System;
using Cosmoteer.Data;
using Halfling.Serialization;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Stores the data necessary to reconstruct an identical background.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal readonly struct BackgroundKey : IEquatable<BackgroundKey>
{
	[Serialize]
	public readonly ID<BackgroundStyleRules> Style;

	[Serialize]
	public readonly ulong Seed;

	/// <summary>
	/// Initializes a new BackgroundKey.
	/// </summary>
	public BackgroundKey(ID<BackgroundStyleRules> style, ulong seed)
	{
		Style = style;
		Seed = seed;
	}

	/// <summary>
	/// Returns whether this BackgroundKey is equal to the specified other BackgroundKey.
	/// </summary>
	public bool Equals(BackgroundKey other)
	{
		if (Style == other.Style)
		{
			return Seed == other.Seed;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this BackgroundKey is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (obj is BackgroundKey bk)
		{
			return Equals(bk);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this BackgroundKey.
	/// </summary>
	public override int GetHashCode()
	{
		return (Style.GetHashCode() * 397) ^ Seed.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this BackgroundKey.
	/// </summary>
	public override string ToString()
	{
		return $"Style: {Style}, Seed: {Seed}";
	}

	/// <summary>
	/// Returns whether the specified BackgroundKeys are equal.
	/// </summary>
	public static bool operator ==(BackgroundKey bk1, BackgroundKey bk2)
	{
		return bk1.Equals(bk2);
	}

	/// <summary>
	/// Returns whether the specified BackgroundKeys are not equal.
	/// </summary>
	public static bool operator !=(BackgroundKey bk1, BackgroundKey bk2)
	{
		return !bk1.Equals(bk2);
	}
}
