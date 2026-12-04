using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Commands;

/// <summary>
/// A part component that provides "command points", allowing a ship to be controlled.
/// </summary>
internal class CommandProvider : OperationalPartComponent
{
	/// <summary>
	/// Contains methods of CommandManager that should only be called by CommandProvider.
	/// </summary>
	public interface ICommandManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY a CommandProvider when it has been added to a ship.
		/// CommandProviders should be added even when not operational.
		/// </summary>
		void OnCommandProviderAdded();

		/// <summary>
		/// Should be called ONLY BY a CommandProvider when it has been removed from a ship.
		/// CommandProviders should be removed even when not operational.
		/// </summary>
		void OnCommandProviderRemoved();

		/// <summary>
		/// Should be called ONLY BY a CommandProvider when it becomes operational.
		/// </summary>
		void OnCommandProviderOperational(int commandPoints);

		/// <summary>
		/// Should be called ONLY BY a CommandProvider when it becomes non-operational.
		/// </summary>
		void OnCommandProviderNonOperational(int commandPoints);

		/// <summary>
		/// Should be called ONLY BY a CommandProvider when its part becomes significant.
		/// </summary>
		void OnCommandProviderSignificance();

		/// <summary>
		/// Should be called ONLY BY a CommandProvider when its part becomes insignificant.
		/// </summary>
		void OnCommandProviderInsignificance();
	}

	/// <summary>
	/// Gets the rules for this CommandProvider.
	/// </summary>
	public new CommandProviderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CommandProviderRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new command provider component.
	/// </summary>
	public CommandProvider(CommandProviderRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		((ICommandManagerMembers)Ship.Commands).OnCommandProviderAdded();
		if (Part.IsSignificant)
		{
			((ICommandManagerMembers)Ship.Commands).OnCommandProviderSignificance();
		}
		Part.SignificanceChanged += OnPartSignificanceChanged;
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		Part.SignificanceChanged -= OnPartSignificanceChanged;
		if (Part.IsSignificant)
		{
			((ICommandManagerMembers)Ship.Commands).OnCommandProviderInsignificance();
		}
		((ICommandManagerMembers)Ship.Commands).OnCommandProviderRemoved();
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		((ICommandManagerMembers)Ship.Commands).OnCommandProviderOperational(Rules.CommandPoints);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		((ICommandManagerMembers)Ship.Commands).OnCommandProviderNonOperational(Rules.CommandPoints);
	}

	private void OnPartSignificanceChanged(object? sender, EventArgs e)
	{
		if (Part.IsSignificant)
		{
			((ICommandManagerMembers)Ship.Commands).OnCommandProviderSignificance();
		}
		else
		{
			((ICommandManagerMembers)Ship.Commands).OnCommandProviderInsignificance();
		}
	}
}
