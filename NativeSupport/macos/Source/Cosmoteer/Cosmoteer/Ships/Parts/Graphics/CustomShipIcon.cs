using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Special;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that causes the ship's indicator to use a custom icon.
/// </summary>
internal class CustomShipIcon : OperationalPartComponent
{
	/// <summary>
	/// Manages the display of a single ship's custom indicator icon.
	/// </summary>
	private class CustomShipIconManager : ISpecialShipIndicator
	{
		private readonly Ship _ship;

		private readonly Dictionary<CustomShipIconRules, int> _iconWeights = new Dictionary<CustomShipIconRules, int>();

		private CustomShipIconRules? _icon;

		private bool _needsRefresh = true;

		/// <summary>
		/// Gets whether the indicator should be visible or not, or null to use the default behavior.
		/// </summary>
		bool? ISpecialShipIndicator.IsVisible
		{
			get
			{
				if (!_ship.IsWithinSightOfLocalPlayer)
				{
					return null;
				}
				return true;
			}
		}

		/// <summary>
		/// Gets whether the indicator should be shown when off-screen, or null to use the default behavior.
		/// </summary>
		bool? ISpecialShipIndicator.AllowOffScreen
		{
			get
			{
				if (!_ship.IsSignificant)
				{
					return false;
				}
				return null;
			}
		}

		/// <summary>
		/// Gets whether the default dot icon should be displayed, or null to use the default behavior.
		/// </summary>
		bool? ISpecialShipIndicator.ShowDefaultIcon => false;

		/// <summary>
		/// Gets whether the ship "ghost" should be displayed instead of the dot, or null to use the default behavior.
		/// </summary>
		bool? ISpecialShipIndicator.ShowGhost => false;

		/// <summary>
		/// Gets whether the DrawSpecialIndicator() method should be called.
		/// </summary>
		bool ISpecialShipIndicator.HasSpecialIndicator => true;

		/// <summary>
		/// Gets the value to use as the ship's radius for the purposes of calculating whether to display the indicator, or null to use its actual radius.
		/// </summary>
		float? ISpecialShipIndicator.ShipRadius
		{
			get
			{
				RefreshIcon();
				if (!_ship.IsSelected)
				{
					float? showAtZoom = _icon.ShowAtZoom;
					if (showAtZoom.HasValue)
					{
						float showAtZoom2 = showAtZoom.GetValueOrDefault();
						return showAtZoom2 * GameApp.Rules.Game.GameGui.ObjectIndicators.ShipSizeThresholdRange.Max;
					}
				}
				return null;
			}
		}

		/// <summary>
		/// Creates the CustomShipIconManager for the specified ship.
		/// </summary>
		public CustomShipIconManager(Ship ship)
		{
			_ship = ship;
		}

		/// <summary>
		/// Increases the weight of components using the specified icon by the specified amount.
		/// </summary>
		public void IncreaseIconWeight(CustomShipIconRules icon, int weight)
		{
			if (_iconWeights.Count == 0)
			{
				Ship ship = _ship;
				if (ship.SpecialShipIndicator == null)
				{
					ISpecialShipIndicator specialShipIndicator = (ship.SpecialShipIndicator = this);
				}
			}
			_iconWeights.AddCount(icon, weight);
			_needsRefresh = true;
		}

		/// <summary>
		/// Decreases the weight of components using the specified icon by the specified amount.
		/// </summary>
		public void DecreaseIconWeight(CustomShipIconRules icon, int weight)
		{
			int newWeight = _iconWeights.AddCount(icon, -weight);
			_needsRefresh = true;
			if (_iconWeights.Count == 0 && _ship.SpecialShipIndicator == this)
			{
				_ship.SpecialShipIndicator = null;
			}
		}

		/// <summary>
		/// Renders any special graphics needed for the indicator.
		/// </summary>
		void ISpecialShipIndicator.DrawSpecialIndicator(IntRect pixelRect, Rect uiScreenRect, Color colorScale, float fadeAlpha)
		{
			RefreshIcon();
			App.Graphics.SetToMaterial(_icon.Icon);
			Rect r = Rect.CenteredOn(uiScreenRect.Center, _icon.Icon.Size);
			Quad quad = new Quad(r, _icon.Icon);
			colorScale.A *= fadeAlpha;
			colorScale *= Color.Lerp(in Color.White, in _icon.PulseColor, Mathx.Wave(App.Clock.Time, _icon.PulseInterval));
			quad.MultiplyColor(colorScale);
			App.Graphics.Draw(in quad);
		}

		/// <summary>
		/// If necessary, refreshes which icon should be rendered.
		/// </summary>
		[MemberNotNull("_icon")]
		private void RefreshIcon()
		{
			if (!_needsRefresh && _icon != null)
			{
				return;
			}
			CustomShipIconRules bestIcon = _icon;
			int bestWeight = ((_icon != null) ? _iconWeights.GetCount(_icon) : int.MinValue);
			foreach (var (icon, weight) in _iconWeights)
			{
				if (weight > bestWeight)
				{
					bestIcon = icon;
					bestWeight = weight;
				}
			}
			_icon = bestIcon;
			_needsRefresh = false;
		}
	}

	private static readonly ConditionalWeakTable<Ship, CustomShipIconManager> s_managers = new ConditionalWeakTable<Ship, CustomShipIconManager>();

	/// <summary>
	/// Gets the rules for this CustomShipIcon component.
	/// </summary>
	public new CustomShipIconRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CustomShipIconRules>(base.Rules);
		}
	}

	/// <summary>
	/// Initializes a new OperationalPartComponent.
	/// </summary>
	public CustomShipIcon(CustomShipIconRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		GetManager().IncreaseIconWeight(Rules, Rules.Weight);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		GetManager().DecreaseIconWeight(Rules, Rules.Weight);
	}

	/// <summary>
	/// Returns the CustomShipIconManager for this CustomShipIcon's ship.
	/// </summary>
	private CustomShipIconManager GetManager()
	{
		if (!s_managers.TryGetValue(Ship, out CustomShipIconManager manager))
		{
			manager = new CustomShipIconManager(Ship);
			s_managers.Add(Ship, manager);
		}
		return manager;
	}
}
