using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Graphics;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part component that provides a <see cref="P:Cosmoteer.Ships.Parts.Graphics.PartValueColor.Color" /> whose individual components are sourced from <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentValue" />s.
/// </summary>
internal class PartValueColor : PartComponent, IPartComponentColor
{
	private IComponentValueProvider? _redValue;

	private IComponentValueProvider? _greenValue;

	private IComponentValueProvider? _blueValue;

	private IComponentValueProvider? _alphaValue;

	private Color _cachedColor;

	private bool _needsRefresh;

	public new PartValueColorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueColorRules>(base.Rules);
		}
	}

	public Color Color
	{
		get
		{
			if (_needsRefresh)
			{
				UpdateColor();
			}
			return _cachedColor;
		}
	}

	public event EventHandler<EventArgs>? ColorChanged;

	public PartValueColor(PartValueColorRules rules)
		: base(rules)
	{
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoComponentValueProviderGui(gui, _redValue, "RedFrom");
		PartDebugger.DoComponentValueProviderGui(gui, _greenValue, "GreenFrom");
		PartDebugger.DoComponentValueProviderGui(gui, _blueValue, "BlueFrom");
		PartDebugger.DoComponentValueProviderGui(gui, _alphaValue, "AlphaFrom");
	}

	protected override void OnAddedToPart(Part part)
	{
		_Initialize(ref _redValue, Rules.RedFrom);
		_Initialize(ref _greenValue, Rules.GreenFrom);
		_Initialize(ref _blueValue, Rules.BlueFrom);
		_Initialize(ref _alphaValue, Rules.AlphaFrom);
		_needsRefresh = true;
		void _Initialize(ref IComponentValueProvider? value, ComponentValueReferenceRules? rules)
		{
			value = rules?.Get(part);
			if (value != null)
			{
				value.ValueChanged += OnValueChanged;
			}
		}
	}

	protected override void OnRemovedFromPart(Part part)
	{
		_Deinitialize(ref _redValue);
		_Deinitialize(ref _greenValue);
		_Deinitialize(ref _blueValue);
		_Deinitialize(ref _alphaValue);
		void _Deinitialize(ref IComponentValueProvider? value)
		{
			if (value != null)
			{
				value.ValueChanged -= OnValueChanged;
			}
			value = null;
		}
	}

	private void OnValueChanged(object? sender, EventArgs e)
	{
		_needsRefresh = true;
		ColorChanged?.Invoke(this, e);
	}

	private void UpdateColor()
	{
		_cachedColor = new Color
		{
			R = (_redValue?.Value ?? Rules.Default.R),
			G = (_greenValue?.Value ?? Rules.Default.G),
			B = (_blueValue?.Value ?? Rules.Default.B),
			A = (_alphaValue?.Value ?? Rules.Default.A)
		};
		_needsRefresh = false;
	}
}
