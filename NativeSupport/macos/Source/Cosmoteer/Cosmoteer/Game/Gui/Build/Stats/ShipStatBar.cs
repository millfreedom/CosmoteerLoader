using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Blueprints;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Masking;
using Halfling.Gui.Components.Toggles;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// A graphical bar that displays a particular ship stat compared to its recommended minimum and ideal values.
/// </summary>
internal class ShipStatBar : LayoutBox, IShipStatWidget
{
	[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
	private class Marker(StatBarMarkerRules rules, WidgetSingleChild<StaticWidget>? container)
	{
		public required StatBarMarkerRules Rules = rules;

		public required WidgetSingleChild<StaticWidget>? Container = container;

		public float LastValue;

		public StaticWidget? Widget => Container?.Child;

		public bool IsActive
		{
			get;
			set
			{
				StaticWidget widget = Widget;
				if (widget != null)
				{
					widget.SelfActive = value;
				}
				field = value;
			}
		}

		public void Update(float value, float fullValue, bool setActive = true)
		{
			LastValue = value;
			StaticWidget widget = Widget;
			if (widget != null)
			{
				widget.AnchorRect = new Rect(Mathx.Clamp01(LastValue / fullValue), 0f, 0f, 1f);
			}
			IsActive = true;
		}
	}

	private readonly ProgressBar _bar;

	private readonly StaticWidget _ideal;

	private List<Marker>? _additionalMarkers;

	private readonly Label _count;

	private readonly SimpleToggle _activeToggle = new SimpleToggle(isOn: true);

	public StatBarRules? Rules { get; }

	public KeyString NameKey { get; set; }

	public ID<PartStatRules>? IdealStat { get; set; }

	public ID<PartStatRules>? ProvidedStat { get; set; }

	public ID<PartStatRules>? MinimumStat { get; set; }

	/// <summary>
	/// Gets or sets whether the ideal value should be displayed.
	/// </summary>
	public bool ShowIdeal
	{
		get
		{
			return _ideal.SelfActive;
		}
		set
		{
			_ideal.SelfActive = value;
		}
	}

	/// <summary>
	/// Gets or sets whether provided values should be rounded up to integer.
	/// </summary>
	public bool RoundToInts { get; set; }

	/// <summary>
	/// Gets or sets the amount by which the ideal value will be factored to determine how much extra space past the ideal line should be shown.
	/// </summary>
	public float IdealExtraSpaceFactor { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the formatter used to format the provided value string.
	/// </summary>
	public Func<float, string>? ProvidedValueFormatter { get; set; }

	/// <summary>
	/// Gets or sets the number of blocks shown for every stat value point.
	/// </summary>
	public float BlocksPerValue { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the custom text key to use for the value text, or null to use the default formatting.
	/// </summary>
	public string? CustomValueTextKey { get; set; }

	/// <summary>
	/// Gets or sets the custom text key to use for the tooltip text, or null to use the default text.
	/// </summary>
	public string? CustomTooltipTextKey { get; set; }

	/// <summary>
	/// Gets or sets the custom stat block color lerp to use, or null to use the default color lerp.
	/// </summary>
	public Range<Color> StatBlockColorLerp { get; set; }

	/// <summary>
	/// Gets or sets whether the bar colors should be inverted.
	/// </summary>
	public bool InvertColors { get; set; }

	/// <summary>
	/// Gets or sets whether the bar itself should be inverted.
	/// </summary>
	public bool InvertBar { get; set; }

	/// <summary>
	/// Gets or sets whether the bar color should fade out when going past the ideal line.
	/// </summary>
	public bool FadePastIdeal { get; set; } = true;

	Widget IShipStatWidget.StatWidget => this;

	public ShipStatBar(StatBarRules rules, IStatBarDefaults? defaults, IToggle? requiredToggle)
		: this(rules.NameKey, rules.Icon, GetStatBlockSprite(rules, defaults), GetStatBlockColorLerp(rules, defaults), rules.CustomValueLabel ?? defaults?.ValueLabel ?? WidgetRules.Instance.Label)
	{
		Rules = rules;
		ProvidedStat = Rules.ProvidedStat;
		IdealStat = Rules.RecommendedStat;
		SetAdditionalMarkers(Rules.AdditionalStatMarkers);
		IdealExtraSpaceFactor = Rules.IdealExtraSpaceFactor;
		RoundToInts = Rules.RoundUp;
		BlocksPerValue = Rules.BlocksPerValue;
		if (Rules.NumberFormat != null)
		{
			ProvidedValueFormatter = (float val) => val.ToString(Rules.NumberFormat);
		}
		CustomValueTextKey = Rules.CustomValueTextKey;
		CustomTooltipTextKey = Rules.CustomTooltipTextKey;
		IToggle toggle;
		if (requiredToggle == null)
		{
			IToggle activeToggle = _activeToggle;
			toggle = activeToggle;
		}
		else
		{
			IToggle activeToggle = new AndToggle(_activeToggle, requiredToggle);
			toggle = activeToggle;
		}
		IToggle selfToggle = toggle;
		ComponentToggles[this] = selfToggle;
	}

	private static ISprite GetStatBlockSprite(StatBarRules rules, IStatBarDefaults? defaults)
	{
		return rules.SegmentSprite ?? defaults?.SegmentSprite ?? throw new InvalidOperationException("A SegmentSprite is required.");
	}

	private static Range<Color> GetStatBlockColorLerp(StatBarRules rules, IStatBarDefaults? defaults)
	{
		Range<Color>? colorLerp = rules.ColorLerp;
		if (!colorLerp.HasValue)
		{
			if (defaults == null)
			{
				throw new InvalidOperationException("A ColorLerp is required.");
			}
			return defaults.ColorLerp;
		}
		return colorLerp.GetValueOrDefault();
	}

	/// <summary>
	/// Creates a new ShipStatBar.
	/// </summary>
	public ShipStatBar(KeyString nameKey, ISprite statIcon, ISprite statBlockSprite, Range<Color> statBlockColorLerp, Label valueLabel)
	{
		NameKey = nameKey;
		StatBlockColorLerp = statBlockColorLerp;
		NineSlice.Flags = NineSliceFlags.None;
		Height = 32f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		DockedChildren.ClipChildren = false;
		_bar = new ProgressBar(WidgetRules.Instance.StatBar);
		_bar.DockMode = DockMode.Right;
		_bar.Width = 150f;
		_bar.ProgressNineSlice.CenterSprite.CopyFrom(statBlockSprite);
		_bar.ProgressSpriteUVs.UMode = SpriteUVMode.Repeat;
		_bar.ProgressSpriteUVs.Enabled = true;
		DockedChildren.Add(_bar);
		NineSlicedMask mask = new NineSlicedMask(_bar.NineSlice);
		mask.CopySettingsFrom(WidgetRules.Instance.MaskedSimpleBox.ChildMask);
		_bar.AddMask(mask, _bar.ProgressNineSlice);
		_ideal = new StaticWidget(WidgetRules.Instance.IdealStatBar);
		_bar.Components.Add(new WidgetSingleChild<StaticWidget>(_bar.NineSlice, _ideal));
		Image img = new Image(statIcon)
		{
			Width = 32f,
			DockMode = DockMode.Right
		};
		DockedChildren.Add(img);
		_count = new Label(valueLabel);
		_count.DockMode = DockMode.Right;
		_count.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		DockedChildren.Add(_count);
	}

	public void SetAdditionalMarkers(IEnumerable<StatBarMarkerRules>? markerRules)
	{
		_ClearMarkers();
		if (markerRules == null)
		{
			return;
		}
		if (_additionalMarkers == null)
		{
			_additionalMarkers = new List<Marker>();
		}
		foreach (StatBarMarkerRules rules in markerRules)
		{
			WidgetSingleChild<StaticWidget> container = null;
			if (!rules.ShowOnTooltipOnly)
			{
				StaticWidget widget = new StaticWidget(WidgetRules.Instance.IdealStatBar);
				widget.NineSlice.CenterSprite.VertexColor = rules.StatColor;
				container = new WidgetSingleChild<StaticWidget>(_bar.NineSlice, widget);
				_bar.Components.Add(container);
			}
			_additionalMarkers.Add(new Marker(rules, container));
		}
		void _ClearMarkers()
		{
			if (_additionalMarkers != null)
			{
				foreach (Marker marker in _additionalMarkers)
				{
					if (marker.Container != null)
					{
						_bar.Components.Remove(marker.Container);
					}
				}
				_additionalMarkers.Clear();
			}
		}
	}

	public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
	{
		float addProvided = 0f;
		float addCapacity = 0f;
		StatBarRules? rules = Rules;
		if (rules != null && rules.AddCrewToProvidedStat)
		{
			addProvided = partsManager.Ship.Crew.Assigned.Count + data.CrewCountDelta;
			addCapacity = partsManager.TotalCrewCapacity;
		}
		bool relevant = Update(partsManager, addProvided, addCapacity, autoHide);
		_activeToggle.IsOn = !autoHide | relevant;
		return relevant;
	}

	/// <summary>
	/// Updates the stats displayed by this ShipStatBar and returns whether the updated values were non-zero.
	/// </summary>
	public bool Update(BlueprintPartsManager partsManager, float addProvided, float addCapacity, bool abortOnZeroValue = false)
	{
		float baseProvided = _GetStatTotal(ProvidedStat);
		float minimum = (RoundToInts ? ((float)Mathx.Ceiling(Mathx.Max((double)_GetStatTotal(MinimumStat) - 0.001, 0.0))) : _GetStatTotal(MinimumStat));
		float totalIdeal = (RoundToInts ? ((float)Mathx.Ceiling(Mathx.Max((double)_GetStatTotal(IdealStat) - 0.001, 0.0))) : _GetStatTotal(IdealStat));
		float totalProvided = (RoundToInts ? ((float)(int)(baseProvided + addProvided)) : (baseProvided + addProvided));
		float totalCapacity = baseProvided + addCapacity;
		if (abortOnZeroValue && !_IsNonZero())
		{
			return false;
		}
		Update(minimum, totalProvided, totalIdeal, totalCapacity, partsManager);
		return _IsNonZero();
		float _GetStatTotal(ID<PartStatRules>? stat)
		{
			if (!stat.HasValue)
			{
				return 0f;
			}
			return partsManager.GetStatTotal(stat.Value);
		}
		bool _IsNonZero()
		{
			if (totalIdeal.Equals(0f))
			{
				return !totalProvided.Equals(0f);
			}
			return true;
		}
	}

	/// <summary>
	/// <inheritdoc cref="M:Cosmoteer.Game.Gui.Build.Stats.ShipStatBar.Update(Cosmoteer.Ships.Blueprints.BlueprintPartsManager,System.Single,System.Single,System.Boolean)" />
	/// Uses the provided values, and optionally a <see cref="T:Cosmoteer.Ships.Blueprints.BlueprintPartsManager" /> for updating the additional markers.
	/// If <paramref name="additionalValueSource" /> is null, additional markers will be hidden.
	/// </summary>
	public void Update(float minimum, float provided, float ideal, float capacity, BlueprintPartsManager? additionalValueSource, bool showAsInvalid = false)
	{
		_bar.Value = (InvertBar ? Mathx.Abs(ideal - provided) : provided);
		_bar.FullValue = Mathx.Max(provided, ideal * IdealExtraSpaceFactor);
		float t = Mathx.InverseLerp(minimum, ideal, minimum.Equals(ideal) ? Mathx.BitDecrement(provided) : provided);
		if (InvertColors)
		{
			t = 1f - t;
		}
		GuiSprite centerSprite = _bar.ProgressNineSlice.CenterSprite;
		Range<Color> statBlockColorLerp = StatBlockColorLerp;
		ref Color min = ref statBlockColorLerp.Min;
		Range<Color> statBlockColorLerp2 = StatBlockColorLerp;
		centerSprite.VertexColor = Color.LerpHSVA(in min, in statBlockColorLerp2.Max, t);
		if (FadePastIdeal)
		{
			_bar.ProgressNineSlice.CenterSprite.GetShaderConstants()[ShaderConstantIDs.LerpFrom, ShaderConstantType.Float] = ideal * BlocksPerValue;
			_bar.ProgressNineSlice.CenterSprite.GetShaderConstants()[ShaderConstantIDs.LerpTo, ShaderConstantType.Float] = provided * BlocksPerValue;
		}
		else
		{
			_bar.ProgressNineSlice.CenterSprite.GetShaderConstants()[ShaderConstantIDs.LerpFrom, ShaderConstantType.Float] = float.PositiveInfinity;
			_bar.ProgressNineSlice.CenterSprite.GetShaderConstants()[ShaderConstantIDs.LerpTo, ShaderConstantType.Float] = float.PositiveInfinity;
		}
		_bar.ProgressSpriteUVs.RepeatWidth = _bar.Fill.RectProvider.ScreenRect.Width / _bar.FullValue / BlocksPerValue;
		_ideal.AnchorRect = new Rect(ideal / _bar.FullValue, 0f, 0f, 1f);
		_UpdateMarkers();
		if (CustomValueTextKey != null)
		{
			_count.Text = Strings.FormatText(CustomValueTextKey, provided, ideal, minimum, capacity);
		}
		else
		{
			_count.Text = ProvidedValueFormatter?.Invoke(provided) ?? provided.ToString();
		}
		if (showAsInvalid)
		{
			_count.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		}
		else
		{
			_count.TextRenderer.Color = Label.Default.TextRenderer.Color;
		}
		_UpdateTooltip();
		void _BuildAdditionalValuesString(StringBuilder builder)
		{
			if (_additionalMarkers == null)
			{
				return;
			}
			foreach (Marker marker in _additionalMarkers)
			{
				if (marker.IsActive)
				{
					builder.AppendLine();
					builder.Append(marker.Rules.StatColor.FormatWithXml(Strings.FormatText(marker.Rules.TooltipKey, ProvidedValueFormatter?.Invoke(marker.LastValue) ?? marker.LastValue.ToString())));
				}
			}
		}
		void _UpdateMarkers()
		{
			if (_additionalMarkers == null)
			{
				return;
			}
			if (additionalValueSource == null)
			{
				foreach (Marker marker in _additionalMarkers)
				{
					marker.IsActive = false;
				}
				return;
			}
			foreach (Marker marker2 in _additionalMarkers)
			{
				marker2.Update(additionalValueSource.GetStatTotal(marker2.Rules.Stat), _bar.FullValue);
			}
		}
		void _UpdateTooltip()
		{
			StringBuilder additionalValues = new StringBuilder();
			_BuildAdditionalValuesString(additionalValues);
			if (CustomTooltipTextKey != null)
			{
				ToolTips.Text = Strings.FormatText(CustomTooltipTextKey, provided, ideal, minimum, capacity) + additionalValues;
			}
			else if (ShowIdeal)
			{
				ToolTips.Text = Strings.FormatText("BuildBox/StatBarTipIdealFmt", NameKey.Text, ProvidedValueFormatter?.Invoke(ideal) ?? ideal.ToString()) + additionalValues;
			}
			else
			{
				ToolTips.Text = Strings.FormatText("BuildBox/StatBarTipFmt", NameKey.Text) + additionalValues;
			}
		}
	}

	/// <summary>
	/// Flashes this stat bar.
	/// </summary>
	public async void Flash(Color flashColor, int flashCount, Time flashInterval)
	{
		for (int i = 0; i < flashCount; i++)
		{
			_count.TextRenderer.Color = flashColor;
			await App.Clock.UntilElapsed(flashInterval);
			_count.TextRenderer.Color = WidgetRules.Instance.Label.TextRenderer.Color;
			await App.Clock.UntilElapsed(flashInterval);
		}
	}
}
