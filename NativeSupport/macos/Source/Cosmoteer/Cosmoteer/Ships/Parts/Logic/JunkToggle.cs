using System;
using System.Runtime.CompilerServices;
using Halfling.Events;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part toggle that is on whenever its ship is junk.
/// </summary>
internal class JunkToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	/// <summary>
	/// Gets the rules for this JunkToggle.
	/// </summary>
	public new JunkToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<JunkToggleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new part component.
	/// </summary>
	public JunkToggle(PartComponentRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		Ship.Metadata.PlayerIndexChanged += OnPlayerIndexChanged;
		OnPlayerIndexChanged(null, null);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		Ship.Metadata.PlayerIndexChanged -= OnPlayerIndexChanged;
	}

	/// <summary>
	/// Called when the player index of the attached ship has changed.
	/// </summary>
	private void OnPlayerIndexChanged(object? sender, ValueChangedEventArgs<int>? e)
	{
		IsToggleOn = Ship.IsJunk == Rules.OnWhenJunk;
	}
}
