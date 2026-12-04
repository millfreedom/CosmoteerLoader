using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Parts.Commands;

/// <summary>
/// A part toggle that is on whenever the ship has command ability.
/// </summary>
internal class CommandToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	/// <summary>
	/// Gets the rules for this CommandToggle.
	/// </summary>
	public new CommandToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CommandToggleRules>(base.Rules);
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
	/// Creates a new CommandToggle.
	/// </summary>
	public CommandToggle(CommandToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		IsToggleOn = Ship.Commands.CanExecuteCommands;
		Ship.Commands.CommandExecutionGained += OnCommandExecutionGained;
		Ship.Commands.CommandExecutionLost += OnCommandExecutionLost;
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		Ship.Commands.CommandExecutionGained -= OnCommandExecutionGained;
		Ship.Commands.CommandExecutionLost -= OnCommandExecutionLost;
	}

	/// <summary>
	/// Invoked when the ship gains the ability to execute commands.
	/// </summary>
	private void OnCommandExecutionGained(object? sender, EventArgs e)
	{
		IsToggleOn = true;
	}

	/// <summary>
	/// Invoked when the ship loses the ability to execute commands.
	/// </summary>
	private void OnCommandExecutionLost(object? sender, EventArgs e)
	{
		IsToggleOn = false;
	}
}
