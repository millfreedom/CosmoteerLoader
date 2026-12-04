using System;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Ships.Roles;

/// <summary>
/// Stores information about a specific job priority that can be changed by the player.
/// </summary>
internal class PriorityInfo
{
	public readonly PriorityKey Key;

	public readonly ITextProvider Name;

	public readonly int DefaultPriority;

	public readonly int Sort;

	/// <summary>
	/// Creates a new PriorityInfo.
	/// </summary>
	public PriorityInfo(PriorityKey key, ITextProvider name, int defaultPriority, int sort)
	{
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		Key = key;
		Name = name;
		DefaultPriority = defaultPriority;
		Sort = sort;
	}
}
