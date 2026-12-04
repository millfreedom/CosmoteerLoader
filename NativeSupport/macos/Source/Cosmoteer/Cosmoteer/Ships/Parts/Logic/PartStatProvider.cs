using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that provides a variable part stat value.
/// </summary>
internal class PartStatProvider : OperationalPartComponent
{
	private IPartComponentValue? _valueSource;

	public new PartStatProviderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartStatProviderRules>(base.Rules);
		}
	}

	public float Value { get; private set; }

	public event EventHandler<EventArgs>? StatValueChanged;

	public PartStatProvider(PartStatProviderRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart2(Part part)
	{
		_valueSource = part.GetComponent<IPartComponentValue>(Rules.ValueFrom);
		_valueSource.ValueChanged += OnValueChanged;
		Value = _valueSource.Value;
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_valueSource.ValueChanged -= OnValueChanged;
		_valueSource = null;
		Value = 0f;
	}

	protected override void OnOperational()
	{
		StatValueChanged?.Invoke(this, EventArgs.Empty);
	}

	protected override void OnNonOperational()
	{
		StatValueChanged?.Invoke(this, EventArgs.Empty);
	}

	private void OnValueChanged(object? sender, EventArgs e)
	{
		Value = _valueSource.Value;
		if (IsOperational)
		{
			StatValueChanged?.Invoke(this, EventArgs.Empty);
		}
	}
}
