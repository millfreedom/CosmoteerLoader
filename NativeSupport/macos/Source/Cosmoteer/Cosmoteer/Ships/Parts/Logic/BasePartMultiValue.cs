using System;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Base class for part components that combine multiple value components into one.
/// </summary>
internal abstract class BasePartMultiValue : PartComponent
{
	protected readonly IPartComponentValue?[]? _values;

	protected readonly BuffMultiProxyHandler<IPartComponentValue>? _viaBuffs;

	public new BasePartMultiValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BasePartMultiValueRules>(base.Rules);
		}
	}

	protected BasePartMultiValue(BasePartMultiValueRules rules)
		: base(rules)
	{
		if (rules.Values != null)
		{
			_values = new IPartComponentValue[rules.Values.Length];
		}
		if (rules.ViaBuffs != null)
		{
			_viaBuffs = new BuffMultiProxyHandler<IPartComponentValue>(rules.ViaBuffs, OnViaBuffValueAdded, OnViaBuffValueRemoved);
		}
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		if (_values != null)
		{
			for (int i = 0; i < _values.Length; i++)
			{
				PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_values[i], $"#{i}");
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

	protected sealed override void OnAddedToPart(Part part)
	{
		if (Rules.Values != null)
		{
			for (int i = 0; i < Rules.Values.Length; i++)
			{
				ref IPartComponentValue value = ref _values[i];
				value = part.GetComponent<IPartComponentValue>(Rules.Values[i]);
				OnValueAdded(value);
			}
			OnValuesUpdated();
		}
	}

	protected sealed override void OnRemovedFromPart(Part part)
	{
		if (_values != null)
		{
			for (int i = 0; i < _values.Length; i++)
			{
				ref IPartComponentValue value = ref _values[i];
				OnValueRemoved(value);
				value = null;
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

	protected float CalculateValue()
	{
		float value = Rules.Mode switch
		{
			MultiValueMode.Add => CombineValues(0f, (float v1, float v2) => v1 + v2), 
			MultiValueMode.Multiply => CombineValues(1f, (float v1, float v2) => v1 * v2), 
			MultiValueMode.Min => CombineValues(float.PositiveInfinity, Mathx.Min), 
			MultiValueMode.Max => CombineValues(float.NegativeInfinity, Mathx.Max), 
			MultiValueMode.Average => CombineValues(0f, (float v1, float v2) => v1 + v2) / (float)(_values?.Length ?? 1), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		if (Rules.Abs)
		{
			value = Mathx.Abs(value);
		}
		if (Rules.Invert)
		{
			value = 1f - value;
		}
		if (Rules.OneOver)
		{
			value = 1f / value;
		}
		if (Rules.Negate)
		{
			value = 0f - value;
		}
		return value;
	}

	/// <summary>
	/// Combines all the values using the specified initial value and combine function.
	/// </summary>
	private float CombineValues(float initValue, Func<float, float, float> combine)
	{
		float value = initValue;
		if (_values != null)
		{
			for (int i = 0; i < _values.Length; i++)
			{
				value = combine(value, RoundValue(_values[i].Value));
			}
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				value = combine(value, RoundValue(_viaBuffs.ProxiedComponents[j].Value));
			}
		}
		return value;
	}

	protected float RoundValue(float value)
	{
		MidpointRounding? individualRounding = Rules.IndividualRounding;
		if (individualRounding.HasValue)
		{
			MidpointRounding mode = individualRounding.GetValueOrDefault();
			return Mathx.Round(value, mode);
		}
		return value;
	}

	protected abstract void OnValueAdded(IPartComponentValue value);

	protected abstract void OnValueRemoved(IPartComponentValue value);

	/// <summary>
	/// Called when a value is added via the buff system.
	/// </summary>
	protected virtual void OnViaBuffValueAdded(IPartComponentValue value)
	{
		OnValuesUpdated();
	}

	/// <summary>
	/// Called when a value is removed via the buff system.
	/// </summary>
	protected virtual void OnViaBuffValueRemoved(IPartComponentValue value)
	{
		OnValuesUpdated();
	}

	protected abstract void OnValuesUpdated();
}
