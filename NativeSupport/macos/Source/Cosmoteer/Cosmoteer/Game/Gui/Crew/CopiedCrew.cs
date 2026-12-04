using System;
using Cosmoteer.Crew;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// Stores information about a crew whose name and appearance have been copied.
/// </summary>
internal readonly struct CopiedCrew
{
	public readonly string Name;

	public readonly uint AppearanceSeed;

	public CopiedCrew(CrewSoul c)
	{
		if (c == null)
		{
			throw new ArgumentNullException("c");
		}
		Name = c.Name;
		AppearanceSeed = c.AppearanceSeed;
	}
}
