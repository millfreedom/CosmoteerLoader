using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that renders a sprite indicator depending on the state of other components.
/// </summary>
internal class PartIndicatorSprites : ChainablePartComponent
{
	private static readonly ConditionalWeakTable<Ship, List<PartIndicatorSprites>> s_buildModeIndicatorSprites = new ConditionalWeakTable<Ship, List<PartIndicatorSprites>>();

	private readonly IPartComponentToggle?[] _indicatorToggles;

	private readonly IManagedIndicatorHandle?[] _indicatorHandles;

	/// <summary>
	/// Gets the rules for this part indicator sprite.
	/// </summary>
	public new PartIndicatorSpritesRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartIndicatorSpritesRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part indicator sprites component.
	/// </summary>
	public PartIndicatorSprites(PartIndicatorSpritesRules rules)
		: base(rules)
	{
		_indicatorToggles = new IPartComponentToggle[rules.Indicators.Length];
		_indicatorHandles = new IManagedIndicatorHandle[rules.Indicators.Length];
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		for (int i = 0; i < _indicatorToggles.Length; i++)
		{
			PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_indicatorToggles[i], $"#{i}");
		}
	}

	/// <summary>
	/// Should be called when build mode has been toggled for the specified ship.
	/// </summary>
	public static void OnBuildModeToggled(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (!s_buildModeIndicatorSprites.TryGetValue(ship, out List<PartIndicatorSprites> list))
		{
			return;
		}
		foreach (PartIndicatorSprites pis in list)
		{
			pis.UpdateAllIndicators();
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		for (int i = 0; i < Rules.Indicators.Length; i++)
		{
			PartIndicatorSpritesRules.IndicatorRules indicator = Rules.Indicators[i];
			ref IPartComponentToggle toggle = ref _indicatorToggles[i];
			toggle = part.GetComponent<IPartComponentToggle>(indicator.Toggle);
			toggle.ToggleChanged += OnIndicatorToggleChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		for (int i = 0; i < _indicatorToggles.Length; i++)
		{
			ref IPartComponentToggle toggle = ref _indicatorToggles[i];
			toggle.ToggleChanged -= OnIndicatorToggleChanged;
			toggle = null;
		}
	}

	/// <summary>
	/// Called when one of the indicator toggles has changed.
	/// </summary>
	private async void OnIndicatorToggleChanged(object? sender, EventArgs e)
	{
		Ship ship = Ship;
		if (ship != null && !ship.IsDisposed)
		{
			IPartComponentToggle toggle = (IPartComponentToggle)sender;
			int index = Array.IndexOf(_indicatorToggles, toggle);
			Time delay = Rules.Indicators[index].Delay;
			if (Sim != null && delay > 0f && toggle.IsToggleOn == Rules.Indicators[index].ShowWhenToggleOn)
			{
				await Sim.UntilLogicalTimeElapsed(delay);
			}
			UpdateIndicator(index);
		}
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected sealed override void OnPartAttaching(Ship ship)
	{
		if (!s_buildModeIndicatorSprites.TryGetValue(ship, out List<PartIndicatorSprites> list))
		{
			s_buildModeIndicatorSprites.Add(ship, list = new List<PartIndicatorSprites>());
		}
		list.Add(this);
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetached(Ship ship)
	{
		if (!s_buildModeIndicatorSprites.TryGetValue(ship, out List<PartIndicatorSprites> list) || !list.Remove(this))
		{
			throw new Exception("Wasn't registered to the ship.");
		}
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached()
	{
		UpdateAllIndicators();
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching()
	{
		for (int i = 0; i < _indicatorHandles.Length; i++)
		{
			_indicatorHandles[i]?.Dispose();
			_indicatorHandles[i] = null;
		}
	}

	private void UpdateAllIndicators()
	{
		for (int i = 0; i < _indicatorToggles.Length; i++)
		{
			UpdateIndicator(i);
		}
	}

	private void UpdateIndicator(int index)
	{
		Ship ship = Ship;
		IPartComponentToggle toggle;
		if (ship != null && !ship.IsDisposed)
		{
			toggle = _indicatorToggles[index];
			if (_HideForToggle() || _HideForBuildMode() || _HiddenByOtherIndicator())
			{
				EnsureIndicatorDestroyed(index);
			}
			else
			{
				EnsureIndicatorCreated(index);
			}
		}
		bool _HiddenByOtherIndicator()
		{
			int[] hiddenBy = Rules.Indicators[index].HiddenByIndicators;
			int[] array = hiddenBy;
			foreach (int hider in array)
			{
				if (_indicatorHandles[hider] != null)
				{
					return true;
				}
			}
			return false;
		}
		bool _HideForBuildMode()
		{
			if (Game != null && !Rules.Indicators[index].ShowInBuildMode)
			{
				return Game.Gui.ShipGui.BuildToolbox.SelfActive;
			}
			return false;
		}
		bool _HideForToggle()
		{
			return toggle.IsToggleOn != Rules.Indicators[index].ShowWhenToggleOn;
		}
	}

	private void EnsureIndicatorCreated(int index)
	{
		ref IManagedIndicatorHandle handle = ref _indicatorHandles[index];
		PartIndicatorSpritesRules.IndicatorRules indicator;
		if (handle == null)
		{
			indicator = Rules.Indicators[index];
			AtlasSprite sprite = indicator.AtlasSprite;
			handle = Ship.Renderer.Indicators.CreateIndicator(MakeQuad(sprite), sprite.SubLayerIndex);
			_HideOtherIndicators();
		}
		void _HideOtherIndicators()
		{
			int[] hidesIndicators = indicator.HidesIndicators;
			foreach (int hiddenIndicator in hidesIndicators)
			{
				EnsureIndicatorDestroyed(hiddenIndicator);
			}
		}
	}

	private void EnsureIndicatorDestroyed(int index)
	{
		ref IManagedIndicatorHandle handle = ref _indicatorHandles[index];
		if (handle != null)
		{
			handle.Dispose();
			handle = null;
			_TryUnhideOtherIndicators();
		}
		void _TryUnhideOtherIndicators()
		{
			int[] hidesIndicators = Rules.Indicators[index].HidesIndicators;
			foreach (int hiddenIndicator in hidesIndicators)
			{
				UpdateIndicator(hiddenIndicator);
			}
		}
	}

	private AtlasQuad MakeQuad(AtlasSprite sprite)
	{
		Vector2 location = ShipLocation;
		Vector2 size = sprite.Size;
		Rect rect = new Rect(location - size / 2f + sprite.Offset, in size);
		return new AtlasQuad(rect, Color.White, sprite.GetAnimationStartTime(Part.Sim?.Clock), 1f, sprite, Ship.WorldUniformScale);
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected override void OnLocationChanged()
	{
		RebuildIndicatorQuads();
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected override void OnRotationChanged()
	{
		RebuildIndicatorQuads();
	}

	private void RebuildIndicatorQuads()
	{
		for (int i = 0; i < _indicatorHandles.Length; i++)
		{
			ref IManagedIndicatorHandle handle = ref _indicatorHandles[i];
			if (handle != null)
			{
				handle.Dispose();
				handle = null;
			}
		}
		UpdateAllIndicators();
	}
}
