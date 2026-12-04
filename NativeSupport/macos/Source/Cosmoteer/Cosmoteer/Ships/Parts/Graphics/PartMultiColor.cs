using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that combines multiple other color components into a single color component.
/// </summary>
internal class PartMultiColor : PartComponent, IPartComponentColor
{
	private readonly IPartComponentColor?[]? _colors;

	private readonly BuffMultiProxyHandler<IPartComponentColor>? _viaBuffs;

	/// <summary>
	/// Gets the rules for this part multi color component.
	/// </summary>
	public new PartMultiColorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartMultiColorRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current color.
	/// </summary>
	public Color Color
	{
		get;
		private set
		{
			if (!value.Equals(in field))
			{
				field = value;
				ColorChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Invoked when the Color property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ColorChanged;

	/// <summary>
	/// Creates a new part multi color component.
	/// </summary>
	public PartMultiColor(PartMultiColorRules rules)
		: base(rules)
	{
		if (rules.Colors != null)
		{
			_colors = new IPartComponentColor[rules.Colors.Length];
		}
		if (rules.ViaBuffs != null)
		{
			_viaBuffs = new BuffMultiProxyHandler<IPartComponentColor>(rules.ViaBuffs, OnViaBuffValueAdded, OnViaBuffValueRemoved);
		}
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		if (_colors != null)
		{
			for (int i = 0; i < _colors.Length; i++)
			{
				PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_colors[i], $"#{i}");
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
	protected sealed override void OnAddedToPart(Part part)
	{
		if (Rules.Colors != null)
		{
			for (int i = 0; i < Rules.Colors.Length; i++)
			{
				ref IPartComponentColor color = ref _colors[i];
				color = part.GetComponent<IPartComponentColor>(Rules.Colors[i]);
				color.ColorChanged += OnColorChanged;
			}
			OnColorChanged(null, null);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		if (_colors != null)
		{
			for (int i = 0; i < _colors.Length; i++)
			{
				ref IPartComponentColor color = ref _colors[i];
				color.ColorChanged -= OnColorChanged;
				color = null;
			}
		}
	}

	/// <summary>
	/// Called when one of the source colors has changed.
	/// </summary>
	private void OnColorChanged(object? sender, EventArgs? e)
	{
		Unsafe.SkipInit<Color>(out var color);
		switch (Rules.RGBMode)
		{
		case MultiValueMode.Add:
			color.RGB = CombineRGB(Vector3.Zero, (Vector3 v1, Vector3 v2) => v1 + v2);
			break;
		case MultiValueMode.Multiply:
			color = CombineRGB(Vector3.One, (Vector3 v1, Vector3 v2) => v1 * v2);
			break;
		case MultiValueMode.Min:
			color = CombineRGB(new Vector3(float.PositiveInfinity), (Vector3 v1, Vector3 v2) => Vector3.Min(in v1, in v2));
			break;
		case MultiValueMode.Max:
			color = CombineRGB(new Vector3(float.NegativeInfinity), (Vector3 v1, Vector3 v2) => Vector3.Min(in v1, in v2));
			break;
		case MultiValueMode.Average:
			color.RGB = CombineRGB(Vector3.Zero, (Vector3 v1, Vector3 v2) => v1 + v2) / (_colors?.Length ?? 1);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		switch (Rules.AMode)
		{
		case MultiValueMode.Add:
			color.A = CombineAlpha(0f, (float v1, float v2) => v1 + v2);
			break;
		case MultiValueMode.Multiply:
			color.A = CombineAlpha(1f, (float v1, float v2) => v1 * v2);
			break;
		case MultiValueMode.Min:
			color.A = CombineAlpha(float.PositiveInfinity, Mathx.Min);
			break;
		case MultiValueMode.Max:
			color.A = CombineAlpha(float.NegativeInfinity, Mathx.Max);
			break;
		case MultiValueMode.Average:
			color.A = CombineAlpha(0f, (float v1, float v2) => v1 + v2) / (float)(_colors?.Length ?? 1);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		if (Rules.InvertRGB)
		{
			color.RGB = Color.White.RGB - color.RGB;
		}
		if (Rules.InvertA)
		{
			color.A = 1f - color.A;
		}
		Color = color;
	}

	/// <summary>
	/// Combines all of the RGB values using the specified initial value and combine function.
	/// </summary>
	private Vector3 CombineRGB(Vector3 initColor, Func<Vector3, Vector3, Vector3> combine)
	{
		Vector3 color = initColor;
		if (_colors != null)
		{
			for (int i = 0; i < _colors.Length; i++)
			{
				color = combine(color, _colors[i].Color.RGB);
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				color = combine(color, _viaBuffs.ProxiedComponents[j].Color.RGB);
			}
		}
		return color;
	}

	/// <summary>
	/// Combines all of the alpha values using the specified initial value and combine function.
	/// </summary>
	private float CombineAlpha(float initValue, Func<float, float, float> combine)
	{
		float value = initValue;
		if (_colors != null)
		{
			for (int i = 0; i < _colors.Length; i++)
			{
				value = combine(value, _colors[i].Color.A);
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				value = combine(value, _viaBuffs.ProxiedComponents[j].Color.A);
			}
		}
		return value;
	}

	/// <summary>
	/// Called when a value is added via the buff system.
	/// </summary>
	private void OnViaBuffValueAdded(IPartComponentColor value)
	{
		value.ColorChanged += OnColorChanged;
		OnColorChanged(null, null);
	}

	/// <summary>
	/// Called when a value is removed via the buff system.
	/// </summary>
	private void OnViaBuffValueRemoved(IPartComponentColor value)
	{
		value.ColorChanged -= OnColorChanged;
		OnColorChanged(null, null);
	}
}
