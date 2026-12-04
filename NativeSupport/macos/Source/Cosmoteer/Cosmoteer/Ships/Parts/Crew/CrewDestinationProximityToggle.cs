using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// A part sub-component that toggles on when crew intentionally approach the part.
/// </summary>
internal class CrewDestinationProximityToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private static readonly ConditionalWeakTable<Part, CrewDestinationProximityToggle> s_partToggles = new ConditionalWeakTable<Part, CrewDestinationProximityToggle>();

	private int _openCount;

	/// <summary>
	/// Gets the rules for this component.
	/// </summary>
	public new CrewDestinationProximityToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CrewDestinationProximityToggleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn => _openCount > 0;

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => _openCount > 0;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new CrewDestinationProximityToggle component.
	/// </summary>
	public CrewDestinationProximityToggle(CrewDestinationProximityToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Increases the number of objects holding the airlock outer door open by one.
	/// If that number is at least one then the door will be rendered as open.
	/// </summary>
	public void Open()
	{
		_openCount++;
		if (_openCount == 1)
		{
			ToggleChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Decreases the number of objects holding the airlock outer door open by one.
	/// If that number is zero then the door will be rendered as closed.
	/// </summary>
	public void Close()
	{
		_openCount--;
		if (_openCount < 0)
		{
			throw new InvalidOperationException("Close() called too many times.");
		}
		if (_openCount == 0)
		{
			ToggleChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Opens this airlock's outer door for the specified amount of time.
	/// </summary>
	public async void OpenForDuration(Time duration)
	{
		if (Sim != null)
		{
			Open();
			await Sim.UntilLogicalTimeElapsed(duration);
			Close();
		}
	}

	/// <summary>
	/// Returns the CrewDestinationProximityToggle, if any, attached to the specified part.
	/// </summary>
	public static CrewDestinationProximityToggle? GetOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		s_partToggles.TryGetValue(part, out CrewDestinationProximityToggle destToggle);
		return destToggle;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		s_partToggles.Add(part, this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		if (!s_partToggles.Remove(part))
		{
			throw new InvalidOperationException("Was not associated with a part.");
		}
	}
}
