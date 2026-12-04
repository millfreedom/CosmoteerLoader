using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Regulates an output value based on the length of a beam.
/// </summary>
internal class BeamRegulator : PartComponent, IPartComponentValue, IComponentValueProvider
{
	private IBeamEmitter? _emitter;

	private Weapon? _autoClearTargetOf;

	private bool _hadContact;

	/// <summary>
	/// Gets the rules for this BeamRegulator component.
	/// </summary>
	public new BeamRegulatorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BeamRegulatorRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
	public float Value
	{
		get
		{
			if (_emitter == null)
			{
				return 0f;
			}
			float length = _emitter.Length;
			if (length <= 0f)
			{
				return 0f;
			}
			if (Rules.RelativeToInitHitLength)
			{
				if (!_emitter.IsHitting)
				{
					return 0f;
				}
				float initHitLen = _emitter.InitialHitLength;
				if (initHitLen <= 0f)
				{
					return 0f;
				}
				length -= initHitLen;
			}
			float t = Mathx.InverseLerp(Rules.BeamLengthRange.Min.GetValue(Part, 1f), Rules.BeamLengthRange.Max.GetValue(Part, 1f), length);
			return Mathx.Lerp(Rules.OutputValueRange.Min.GetValue(Part, 1f), Rules.OutputValueRange.Max.GetValue(Part, 1f), t);
		}
	}

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged;

	/// <summary>
	/// Creates a new BeamRegulator component.
	/// </summary>
	public BeamRegulator(BeamRegulatorRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		_emitter = part.GetComponent<IBeamEmitter>(Rules.Emitter);
		_emitter.ValueChanged += OnEmitterValueChanged;
		if (Rules.AutoClearTargetOf.HasValue)
		{
			_autoClearTargetOf = part.GetComponent<Weapon>(Rules.AutoClearTargetOf.Value);
			_hadContact = _emitter.InitialHitLength > 0f;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		_emitter.ValueChanged -= OnEmitterValueChanged;
		_emitter = null;
		_autoClearTargetOf = null;
		_hadContact = false;
	}

	/// <summary>
	/// Called when the emitter's value has changed. Since that changes whenever the emitter's distance changes,
	/// we can rely on it to notify when our own value changes.
	/// </summary>
	private void OnEmitterValueChanged(object? sender, EventArgs e)
	{
		ValueChanged?.Invoke(this, EventArgs.Empty);
		if (_autoClearTargetOf != null)
		{
			bool hasContact = _emitter.InitialHitLength > 0f;
			if (!hasContact && _hadContact)
			{
				_autoClearTargetOf.ExplicitTargets.ClearConfirmed();
			}
			_hadContact = hasContact;
		}
	}
}
