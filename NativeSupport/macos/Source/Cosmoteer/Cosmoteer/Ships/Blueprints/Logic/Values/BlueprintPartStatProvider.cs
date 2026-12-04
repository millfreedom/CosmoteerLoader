using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Scene2D;

namespace Cosmoteer.Ships.Blueprints.Logic.Values;

/// <summary>
/// <see cref="T:Cosmoteer.Ships.Blueprints.BlueprintPartComponent" /> variant of <see cref="T:Cosmoteer.Ships.Parts.Logic.PartStatProvider" />.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartStatProvider" />)
/// </summary>
internal class BlueprintPartStatProvider : BlueprintPartComponent
{
	private IPartComponentValue? _valueSource;

	private IBlueprintComponentToggle? _operationalToggle;

	public new PartStatProviderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartStatProviderRules>(base.Rules);
		}
	}

	public bool IsActive { get; private set; }

	public float Value { get; private set; }

	public event EventHandler<EventArgs>? StatValueChanged;

	public BlueprintPartStatProvider(PartStatProviderRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		_valueSource = part.GetComponent<IPartComponentValue>(Rules.ValueFrom);
		_valueSource.ValueChanged += OnValueChanged;
		Value = _valueSource.Value;
		_operationalToggle = _GetOperationalToggle();
		IBlueprintComponentToggle? _GetOperationalToggle()
		{
			if (!Rules.OperationalToggle.HasValue)
			{
				return null;
			}
			PartComponentRules toggleRules = part.Rules.ComponentsByID[Rules.OperationalToggle.Value];
			if (!(toggleRules is IBlueprintComponentToggle blueprintToggle))
			{
				throw new InvalidOperationException($"Component {Rules.OperationalToggle.Value} does not support blueprint mode.");
			}
			return blueprintToggle;
		}
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		if (_valueSource != null)
		{
			_valueSource.ValueChanged -= OnValueChanged;
		}
		_valueSource = null;
		_operationalToggle = null;
	}

	protected override void OnPartAttached()
	{
		Ship.Parts.RegisterUpdateCallback(1, OnUpdate);
	}

	protected override void OnPartDetaching()
	{
		Ship.Parts.UnregisterUpdateCallback(1, OnUpdate);
		if (IsActive)
		{
			IsActive = false;
			StatValueChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private void OnUpdate(SceneRoot root)
	{
		UpdateOperational();
	}

	private void UpdateOperational()
	{
		bool newState = _operationalToggle == null || _operationalToggle.IsBlueprintToggleOn(Part.Rules, GetToggleMode);
		if (newState != IsActive)
		{
			IsActive = newState;
			StatValueChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private void OnValueChanged(object? sender, EventArgs e)
	{
		Value = _valueSource.Value;
		if (IsActive)
		{
			StatValueChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private int? GetToggleMode(ID<PartToggleGuiRules> id)
	{
		(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(Part), id);
		return Ship.Metadata.PartUIToggleStates.Get(key, blueprintMode: true) ?? Part.Rules.UIToggleComponentsByID[id].Default;
	}
}
