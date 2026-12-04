using System;
using System.Runtime.CompilerServices;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that combines multiple other toggle components into a single toggle component.
/// </summary>
internal class PartMultiToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	private readonly IComponentToggleProvider?[]? _toggles;

	private readonly BuffMultiProxyHandler<IPartComponentToggle>? _viaBuffs;

	/// <summary>
	/// Gets the rules for this part multi toggle component.
	/// </summary>
	public new PartMultiToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartMultiToggleRules>(base.Rules);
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
	public bool IsToggleOnAnticipated => Rules.Mode switch
	{
		MultiToggleMode.All => All((IComponentToggleProvider t) => t.IsToggleOnAnticipated), 
		MultiToggleMode.Any => Any((IComponentToggleProvider t) => t.IsToggleOnAnticipated), 
		MultiToggleMode.One => One((IComponentToggleProvider t) => t.IsToggleOnAnticipated), 
		MultiToggleMode.None => None((IComponentToggleProvider t) => t.IsToggleOnAnticipated), 
		_ => throw new ArgumentOutOfRangeException(), 
	} != Rules.Invert;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new part multi toggle component.
	/// </summary>
	public PartMultiToggle(PartMultiToggleRules rules)
		: base(rules)
	{
		if (rules.Toggles != null)
		{
			_toggles = new IComponentToggleProvider[rules.Toggles.Length];
		}
		if (Rules.ViaBuffs != null)
		{
			_viaBuffs = new BuffMultiProxyHandler<IPartComponentToggle>(Rules.ViaBuffs, OnViaBuffToggleAdded, OnViaBuffToggleRemoved);
		}
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		if (_toggles != null)
		{
			for (int i = 0; i < _toggles.Length; i++)
			{
				PartDebugger.DoComponentToggleProviderGui(gui, _toggles[i], $"#{i}");
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_viaBuffs.ProxiedComponents[j], "via buff");
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		if (Rules.Toggles != null)
		{
			for (int i = 0; i < Rules.Toggles.Length; i++)
			{
				ref IComponentToggleProvider toggle = ref _toggles[i];
				toggle = Rules.Toggles[i].Toggle.Get(part);
				toggle.ToggleChanged += OnToggleChanged;
			}
			OnToggleChanged(null, null);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		if (_toggles != null)
		{
			for (int i = 0; i < _toggles.Length; i++)
			{
				ref IComponentToggleProvider toggle = ref _toggles[i];
				toggle.ToggleChanged -= OnToggleChanged;
				toggle = null;
			}
		}
	}

	protected override void OnPartAttached()
	{
		_viaBuffs?.OnPartAttached(Part);
	}

	protected override void OnPartDetaching()
	{
		_viaBuffs?.OnPartDetaching(Part);
	}

	/// <summary>
	/// Called when the toggle state of one of the source toggles has changed.
	/// </summary>
	private void OnToggleChanged(object? sender, EventArgs? e)
	{
		IsToggleOn = Rules.Mode switch
		{
			MultiToggleMode.All => All((IComponentToggleProvider t) => t.IsToggleOn), 
			MultiToggleMode.Any => Any((IComponentToggleProvider t) => t.IsToggleOn), 
			MultiToggleMode.One => One((IComponentToggleProvider t) => t.IsToggleOn), 
			MultiToggleMode.None => None((IComponentToggleProvider t) => t.IsToggleOn), 
			_ => throw new ArgumentOutOfRangeException(), 
		} != Rules.Invert;
	}

	/// <summary>
	/// Returns whether all toggles match the specified condition.
	/// </summary>
	private bool All(Func<IComponentToggleProvider, bool> condition)
	{
		if (_toggles != null)
		{
			for (int i = 0; i < _toggles.Length; i++)
			{
				if (condition(_toggles[i]) == Rules.Toggles[i].Invert)
				{
					return false;
				}
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				if (!condition(_viaBuffs.ProxiedComponents[j]))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether at least one toggle matches the specified condition.
	/// </summary>
	private bool Any(Func<IComponentToggleProvider, bool> condition)
	{
		if (_toggles != null)
		{
			for (int i = 0; i < _toggles.Length; i++)
			{
				if (condition(_toggles[i]) != Rules.Toggles[i].Invert)
				{
					return true;
				}
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				if (condition(_viaBuffs.ProxiedComponents[j]))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether exactly one toggle matches the specified condition.
	/// </summary>
	private bool One(Func<IComponentToggleProvider, bool> condition)
	{
		bool found = false;
		if (_toggles != null)
		{
			for (int i = 0; i < _toggles.Length; i++)
			{
				if (condition(_toggles[i]) != Rules.Toggles[i].Invert)
				{
					if (found)
					{
						return false;
					}
					found = true;
				}
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				if (condition(_viaBuffs.ProxiedComponents[j]))
				{
					if (found)
					{
						return false;
					}
					found = true;
				}
			}
		}
		return found;
	}

	/// <summary>
	/// Returns whether none of the toggles match the specified condition.
	/// </summary>
	private bool None(Func<IComponentToggleProvider, bool> condition)
	{
		if (_toggles != null)
		{
			for (int i = 0; i < _toggles.Length; i++)
			{
				if (condition(_toggles[i]) != Rules.Toggles[i].Invert)
				{
					return false;
				}
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				if (condition(_viaBuffs.ProxiedComponents[j]))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Called when a toggle is added via the buff system.
	/// </summary>
	private void OnViaBuffToggleAdded(IPartComponentToggle toggle)
	{
		toggle.ToggleChanged += OnToggleChanged;
		OnToggleChanged(null, null);
	}

	/// <summary>
	/// Called when a toggle is removed via the buff system.
	/// </summary>
	private void OnViaBuffToggleRemoved(IPartComponentToggle toggle)
	{
		toggle.ToggleChanged -= OnToggleChanged;
		OnToggleChanged(null, null);
	}
}
