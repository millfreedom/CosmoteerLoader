using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// A part sub-component that tracks a value whose state can be toggled by the player.
/// </summary>
internal class PartUIToggle : OperationalPartComponent, IPartComponentToggle, IComponentToggleProvider, IPartComponentMode
{
	private static readonly ConditionalWeakTable<Part, Dictionary<ID<PartToggleGuiRules>, PartUIToggle>> s_partUIToggles = new ConditionalWeakTable<Part, Dictionary<ID<PartToggleGuiRules>, PartUIToggle>>();

	private static readonly ConditionalWeakTable<Ship, Dictionary<ID<PartToggleGuiRules>, List<PartUIToggle>>> s_shipUIToggles = new ConditionalWeakTable<Ship, Dictionary<ID<PartToggleGuiRules>, List<PartUIToggle>>>();

	private IComponentTriggerProvider? _autoOnTrigger;

	private IComponentTriggerProvider? _autoOffTrigger;

	private IComponentToggleProvider? _visibilityToggle;

	/// <summary>
	/// Gets the rules for this part UI toggle component.
	/// </summary>
	public new PartUIToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartUIToggleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the value of this UI toggle.
	/// </summary>
	[Serialize(Optional = true)]
	public int Mode
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			bool wasOn = IsToggleOn;
			PrevMode = field;
			field = value;
			if (Ship != null && Rules.RememberValue)
			{
				(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(Part), Rules.ToggleID);
				if (value == Rules.Default)
				{
					Ship.Metadata.PartUIToggleStates.Set(key, null);
				}
				else
				{
					Ship.Metadata.PartUIToggleStates.Set(key, value);
				}
			}
			ModeChanged?.Invoke(this, EventArgs.Empty);
			if (wasOn != IsToggleOn)
			{
				IsToggledOnChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets the previous toggle mode. Used for reverting back to the previous mode.
	/// </summary>
	public int PrevMode { get; private set; }

	public bool IsVisible => _visibilityToggle?.IsToggleOn ?? true;

	/// <summary>
	/// Gets whether this UI toggle is considered "on".
	/// </summary>
	public bool IsToggleOn => Rules.ToggledOnChoices?.Contains(Mode) ?? (Mode != 0);

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the Mode property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ModeChanged;

	/// <summary>
	/// Invoked when the value of the ToggledOn property has changed.
	/// </summary>
	public event EventHandler<EventArgs>? IsToggledOnChanged;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentToggleProvider.ToggleChanged
	{
		add
		{
			IsToggledOnChanged += value;
		}
		remove
		{
			IsToggledOnChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new part UI toggle component.
	/// </summary>
	public PartUIToggle(PartUIToggleRules rules)
		: base(rules)
	{
		Mode = rules.Default;
	}

	/// <summary>
	/// Returns the PartUIToggle on the specified part matching the specified toggle ID, or null if there is no such toggle.
	/// </summary>
	public static PartUIToggle? GetOnPart(Part part, ID<PartToggleGuiRules> toggleID)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partUIToggles.TryGetValue(part, out Dictionary<ID<PartToggleGuiRules>, PartUIToggle> partToggles) && partToggles.TryGetValue(toggleID, out var ret))
		{
			return ret;
		}
		return null;
	}

	/// <summary>
	/// Fills the specified collection with all of the toggles on the specified ship matching the specified toggle ID.
	/// </summary>
	public static void GetAllOnShip(Ship ship, ID<PartToggleGuiRules> toggleID, ICollection<PartUIToggle> toggles)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (toggles == null)
		{
			throw new ArgumentNullException("toggles");
		}
		if (s_shipUIToggles.TryGetValue(ship, out Dictionary<ID<PartToggleGuiRules>, List<PartUIToggle>> shipToggles) && shipToggles.TryGetValue(toggleID, out var togglesList))
		{
			for (int i = 0; i < togglesList.Count; i++)
			{
				toggles.Add(togglesList[i]);
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		ID<PartComponentRules>? visibilityToggle = Rules.VisibilityToggle;
		if (visibilityToggle.HasValue)
		{
			ID<PartComponentRules> visibilityToggleID = visibilityToggle.GetValueOrDefault();
			_visibilityToggle = part.GetComponent<IComponentToggleProvider>(visibilityToggleID);
		}
		if (Rules.AutoOnTrigger != null)
		{
			_autoOnTrigger = Rules.AutoOnTrigger.Get(part);
			_autoOnTrigger.Triggered += OnAutoOnTriggered;
		}
		if (Rules.AutoOffTrigger != null)
		{
			_autoOffTrigger = Rules.AutoOffTrigger.Get(part);
			_autoOffTrigger.Triggered += OnAutoOffTriggered;
		}
		Dictionary<ID<PartToggleGuiRules>, PartUIToggle> partUIToggles = s_partUIToggles.GetValue(part, (Part _) => new Dictionary<ID<PartToggleGuiRules>, PartUIToggle>());
		partUIToggles.Add(Rules.ToggleID, this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_visibilityToggle = null;
		if (_autoOnTrigger != null)
		{
			_autoOnTrigger.Triggered -= OnAutoOnTriggered;
			_autoOnTrigger = null;
		}
		if (_autoOffTrigger != null)
		{
			_autoOffTrigger.Triggered -= OnAutoOffTriggered;
			_autoOffTrigger = null;
		}
		if (!s_partUIToggles.TryGetValue(part, out Dictionary<ID<PartToggleGuiRules>, PartUIToggle> partUIToggles) || !partUIToggles.Remove(Rules.ToggleID))
		{
			throw new InvalidOperationException("Wasn't associated with the part.");
		}
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected sealed override void OnPartAttaching(Ship ship)
	{
		Dictionary<ID<PartToggleGuiRules>, List<PartUIToggle>> shipUIToggles = s_shipUIToggles.GetValue(ship, (Ship _) => new Dictionary<ID<PartToggleGuiRules>, List<PartUIToggle>>());
		if (!shipUIToggles.TryGetValue(Rules.ToggleID, out var toggles))
		{
			shipUIToggles.Add(Rules.ToggleID, toggles = new List<PartUIToggle>());
		}
		toggles.Add(this);
		if (Rules.RememberValue)
		{
			int? num = ship.Metadata.PartUIToggleStates.Get((new PartSaveData(Part), Rules.ToggleID));
			if (num.HasValue)
			{
				int mode = num.GetValueOrDefault();
				Mode = mode;
			}
		}
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		int? num = Game?.Mode.GetValidToggleChoice(Part.Rules, Rules.ToggleID, Mode, Ship);
		if (num.HasValue)
		{
			int validChoice = num.GetValueOrDefault();
			Mode = validChoice;
		}
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetached(Ship ship)
	{
		if (!s_shipUIToggles.TryGetValue(ship, out Dictionary<ID<PartToggleGuiRules>, List<PartUIToggle>> shipUIToggles) || !shipUIToggles.TryGetValue(Rules.ToggleID, out var toggles) || !toggles.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with the ship.");
		}
		if (toggles.Count == 0)
		{
			shipUIToggles.Remove(Rules.ToggleID);
		}
	}

	/// <summary>
	/// Called when this UI toggle has been automatically toggled on.
	/// </summary>
	private void OnAutoOnTriggered(object? sender, EventArgs e)
	{
		if (!IsToggleOn)
		{
			Mode = Rules.ToggledOnChoices?[0] ?? 1;
		}
	}

	/// <summary>
	/// Called when this UI toggle has been automatically toggled off.
	/// </summary>
	private void OnAutoOffTriggered(object? sender, EventArgs e)
	{
		if (!IsToggleOn)
		{
			return;
		}
		if (Rules.ToggledOnChoices != null)
		{
			int i;
			for (i = 0; Rules.ToggledOnChoices.Contains(i); i++)
			{
			}
			Mode = i;
		}
		else
		{
			Mode = 0;
		}
	}
}
