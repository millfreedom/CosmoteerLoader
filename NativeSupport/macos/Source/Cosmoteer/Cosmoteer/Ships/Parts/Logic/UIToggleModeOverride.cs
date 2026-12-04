using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.UI;
using Halfling.Gui.Quick;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that temporarily overrides the mode of a <see cref="T:Cosmoteer.Ships.Parts.UI.PartUIToggle" /> on a trigger
/// and resets the toggle to its original state on another trigger.
/// </summary>
internal class UIToggleModeOverride : PartComponent
{
	private IComponentTriggerProvider? _overrideTrigger;

	private IComponentTriggerProvider? _resetTrigger;

	private PartUIToggle? _uiToggle;

	[Serialize(Optional = true)]
	private int? _lastMode;

	public new UIToggleModeOverrideRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<UIToggleModeOverrideRules>(base.Rules);
		}
	}

	public override bool HasSaveState => true;

	public UIToggleModeOverride(UIToggleModeOverrideRules rules)
		: base(rules)
	{
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		gui.Label("<white>Overriding Mode:</white> " + (_lastMode?.ToString() ?? "None"));
	}

	protected override void OnAddedToPart(Part part)
	{
		_overrideTrigger = Rules.OverrideTrigger.Get(part);
		_resetTrigger = Rules.ResetTrigger.Get(part);
		_uiToggle = part.GetComponent<PartUIToggle>(Rules.TargetUIToggle);
		_overrideTrigger.Triggered += OnOverrideTriggered;
		_resetTrigger.Triggered += OnResetTriggered;
	}

	protected override void OnRemovedFromPart(Part part)
	{
		_overrideTrigger.Triggered -= OnOverrideTriggered;
		_resetTrigger.Triggered -= OnResetTriggered;
		_overrideTrigger = null;
		_resetTrigger = null;
		if (_lastMode.HasValue)
		{
			_lastMode = null;
			_uiToggle.ModeChanged -= OnUIToggleModeChanged;
			_uiToggle = null;
		}
	}

	private void OnOverrideTriggered(object? sender, TriggerEventArgs e)
	{
		if (!_lastMode.HasValue && _uiToggle.Mode != Rules.TargetMode)
		{
			_lastMode = _uiToggle.Mode;
			_uiToggle.Mode = Rules.TargetMode;
			if (_uiToggle.Mode != Rules.TargetMode)
			{
				_lastMode = null;
			}
			else
			{
				_uiToggle.ModeChanged += OnUIToggleModeChanged;
			}
		}
	}

	private void OnResetTriggered(object? sender, TriggerEventArgs e)
	{
		if (_lastMode.HasValue)
		{
			_uiToggle.ModeChanged -= OnUIToggleModeChanged;
			_uiToggle.Mode = _lastMode.Value;
			_lastMode = null;
		}
	}

	private void OnUIToggleModeChanged(object? sender, EventArgs e)
	{
		_lastMode = null;
		_uiToggle.ModeChanged -= OnUIToggleModeChanged;
	}
}
