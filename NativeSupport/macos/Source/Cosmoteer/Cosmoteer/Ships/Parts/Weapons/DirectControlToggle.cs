using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A part component toggle that is "on" whenever its weapon is being fired in direct control mode.
/// </summary>
internal class DirectControlToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private static readonly ConditionalWeakTable<Ship, List<DirectControlToggle>> s_shipToggles = new ConditionalWeakTable<Ship, List<DirectControlToggle>>();

	private Weapon? _weapon;

	private bool _fuEnabled;

	/// <summary>
	/// Gets the rules for this DirectControlToggle.
	/// </summary>
	public new DirectControlToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<DirectControlToggleRules>(base.Rules);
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
	/// Creates a new DirectControlToggle component.
	/// </summary>
	public DirectControlToggle(DirectControlToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Should be called by DirectControlCommand when the specified ship enters DC mode.
	/// </summary>
	public static void OnDirectControlActivated(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipToggles.TryGetValue(ship, out List<DirectControlToggle> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				list[i].OnDirectControlActivated();
			}
		}
	}

	/// <summary>
	/// Should be called by DirectControlCommand when the specified ship leaves DC mode.
	/// </summary>
	public static void OnDirectControlDeactivated(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipToggles.TryGetValue(ship, out List<DirectControlToggle> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				list[i].OnDirectControlDeactivated();
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		ID<PartComponentRules>? weapon = Rules.Weapon;
		if (weapon.HasValue)
		{
			ID<PartComponentRules> id = weapon.GetValueOrDefault();
			_weapon = part.GetComponent<Weapon>(id);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		_weapon = null;
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		if (Ship.Commands.CurConfirmedCommand is DirectControlCommand)
		{
			OnDirectControlActivated();
		}
		List<DirectControlToggle> list = s_shipToggles.GetValue(Ship, (Ship _) => new List<DirectControlToggle>());
		list.Add(this);
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		if (!s_shipToggles.TryGetValue(Ship, out List<DirectControlToggle> list) || !list.Remove(this))
		{
			throw new Exception("DirectControlToggle was not associated with a ship.");
		}
		IsToggleOn = false;
		if (_fuEnabled)
		{
			Ship.Parts.UnregisterFixedUpdateCallback(-28, OnFixedUpdate);
			_fuEnabled = false;
		}
	}

	/// <summary>
	/// Should be called when the ship enters direct control mode.
	/// </summary>
	private void OnDirectControlActivated()
	{
		if (Rules.Weapon.HasValue)
		{
			if (!_fuEnabled)
			{
				Ship.Parts.RegisterFixedUpdateCallback(-28, OnFixedUpdate);
				_fuEnabled = true;
			}
		}
		else
		{
			IsToggleOn = true;
		}
	}

	/// <summary>
	/// Should be called when the ship leaves direct control mode.
	/// </summary>
	private void OnDirectControlDeactivated()
	{
		if (!Rules.Weapon.HasValue)
		{
			IsToggleOn = false;
		}
	}

	/// <summary>
	/// Called every tick while direct control mode is active (if we have a weapon).
	/// </summary>
	private void OnFixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		IsToggleOn = _weapon.IsUnderDirectControl && (!Rules.RequireWeaponBindingPressed || _weapon.IsDirectControlBindingPressed);
		if (!(Ship.Commands.CurConfirmedCommand is DirectControlCommand))
		{
			Ship.Parts.UnregisterFixedUpdateCallback(-28, OnFixedUpdate);
			_fuEnabled = false;
		}
	}
}
