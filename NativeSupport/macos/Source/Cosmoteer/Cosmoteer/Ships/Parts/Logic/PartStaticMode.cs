using System;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that stores a single unchanging integer mode value usable by other components.
/// </summary>
internal class PartStaticMode : PartComponent, IPartComponentMode
{
	/// <summary>
	/// Gets the current mode of this component.
	/// </summary>
	public int Mode { get; }

	/// <summary>
	/// Invoked when the Mode property changes.
	/// </summary>
	event EventHandler<EventArgs> IPartComponentMode.ModeChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Creates a new PartStaticMode component.
	/// </summary>
	public PartStaticMode(PartStaticModeRules rules)
		: base(rules)
	{
		Mode = rules.Mode;
	}
}
