using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Scene2D;

namespace Cosmoteer.Ships.Blueprints.Logic;

internal class BlueprintPartNetworkToggle : BaseBlueprintPartNetworkComponent, IPartNetworkToggle, IPartComponentToggle, IComponentToggleProvider, IPartNetworkSearchable<IPartNetworkToggle>, IPartNetworkFilterable
{
	private IBlueprintComponentToggle? _rulesToggleSource;

	private IComponentToggleProvider? _componentToggleSource;

	public new PartNetworkToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkToggleRules>(base.Rules);
		}
	}

	IEnumerable<ID<PartNetworkCategory>>? IPartNetworkFilterable.Categories => Rules.Categories;

	public bool IsToggleOn { get; private set; }

	public bool IsToggleOnAnticipated => _componentToggleSource?.IsToggleOnAnticipated ?? IsToggleOn;

	public event EventHandler<EventArgs>? ToggleChanged;

	public BlueprintPartNetworkToggle(PartNetworkToggleRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart(BlueprintPart part)
	{
		_GetToggleSource();
		void _GetToggleSource()
		{
			if (part.TryGetComponent<IComponentToggleProvider>(Rules.ToggleSource, out _componentToggleSource))
			{
				_componentToggleSource.ToggleChanged += OnSourceToggleChanged;
				SetToggleState(_componentToggleSource.IsToggleOn);
			}
			else
			{
				PartComponentRules toggleRules = Rules.PartRules.ComponentsByID[Rules.ToggleSource];
				if (!(toggleRules is IBlueprintComponentToggle blueprintToggle))
				{
					throw new InvalidOperationException($"Component {Rules.ToggleSource} does not support blueprint mode.");
				}
				_rulesToggleSource = blueprintToggle;
			}
		}
	}

	protected override void OnRemovedFromPart(BlueprintPart part)
	{
		if (_componentToggleSource != null)
		{
			_componentToggleSource.ToggleChanged -= OnSourceToggleChanged;
			_componentToggleSource = null;
		}
	}

	protected override void OnPartAttached2()
	{
		if (_rulesToggleSource != null)
		{
			Ship.Parts.RegisterUpdateCallback(1, OnUpdate);
			UpdateToggleFromRules();
		}
	}

	protected override void OnPartDetaching2()
	{
		if (_rulesToggleSource != null)
		{
			Ship.Parts.UnregisterUpdateCallback(1, OnUpdate);
		}
	}

	private void OnUpdate(SceneRoot root)
	{
		UpdateToggleFromRules();
	}

	private void UpdateToggleFromRules()
	{
		SetToggleState(_rulesToggleSource.IsBlueprintToggleOn(Part.Rules, GetToggleMode));
	}

	private void OnSourceToggleChanged(object? sender, EventArgs e)
	{
		SetToggleState(_componentToggleSource.IsToggleOn);
	}

	private void SetToggleState(bool isToggleOn)
	{
		if (isToggleOn != IsToggleOn)
		{
			IsToggleOn = isToggleOn;
			ToggleChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private int? GetToggleMode(ID<PartToggleGuiRules> id)
	{
		(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(Part), id);
		return Ship.Metadata.PartUIToggleStates.Get(key, blueprintMode: true) ?? Part.Rules.UIToggleComponentsByID[id].Default;
	}
}
