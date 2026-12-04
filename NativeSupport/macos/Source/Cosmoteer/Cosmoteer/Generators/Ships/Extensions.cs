using System;
using System.Collections.Generic;
using Halfling.Random;

namespace Cosmoteer.Generators.Ships;

/// <summary>
/// Contains generator-related extension methods.
/// </summary>
internal static class Extensions
{
	/// <summary>
	/// Converts this enumerable of commands to a GeneratorCommand.Multiple.
	/// </summary>
	public static GeneratorCommand.Multiple ToMultiple<T>(this IEnumerable<T> commands, bool executeAsOne = false) where T : GeneratorCommand
	{
		return new GeneratorCommand.Multiple(commands, executeAsOne);
	}

	/// <summary>
	/// Returns a random number between min and max, inclusive.
	/// Does not crash if max is less than min (max will be returned).
	/// </summary>
	public static int SafeRange(this Rand rand, int min, int max)
	{
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		if (max > min)
		{
			return rand.Int32(min, max);
		}
		return max;
	}
}
