using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// A part sub-component that causes a progress bar to be displayed below the part's health bar.
/// </summary>
internal class PartProgressBar : BasePartProgressBar, IPartComponentValue, IComponentValueProvider
{
	private static readonly ConditionalWeakTable<Part, List<PartProgressBar>> s_partProgressBars = new ConditionalWeakTable<Part, List<PartProgressBar>>();

	private IPartComponentValue? _showProgressFor;

	private EventHandler<EventArgs>? _valueChangedEvent;

	/// <summary>
	/// Gets the rules for this part progress bar component.
	/// </summary>
	public new PartProgressBarRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartProgressBarRules>(base.Rules);
		}
	}

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged
	{
		add
		{
			if (value != null)
			{
				if (_showProgressFor != null && _valueChangedEvent == null)
				{
					_showProgressFor.ValueChanged += OnValueChanged;
				}
				_valueChangedEvent = (EventHandler<EventArgs>)Delegate.Combine(_valueChangedEvent, value);
			}
		}
		remove
		{
			if (value != null)
			{
				_valueChangedEvent = (EventHandler<EventArgs>)Delegate.Remove(_valueChangedEvent, value);
				if (_showProgressFor != null && _valueChangedEvent == null)
				{
					_showProgressFor.ValueChanged -= OnValueChanged;
				}
			}
		}
	}

	/// <summary>
	/// Creates a new PartProgressBar component.
	/// </summary>
	public PartProgressBar(PartProgressBarRules rules)
		: base(rules)
	{
	}

	public override void DrawUIStatusBar(Rect uiRect)
	{
		float padding = 1f * GuiRoot.GlobalUIScale;
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw<Quad>(new Quad(uiRect, Color.Black));
		float value = Value;
		Color color = ((value >= 1f) ? Rules.FullColor : Color.LerpHSVA(in Rules.LowColor, in Rules.HighColor, value));
		Rect innerRect = uiRect.Inflate(0f - padding, 0f - padding);
		innerRect.Width *= value;
		App.Graphics.Draw<Quad>(new Quad(innerRect, color));
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		_showProgressFor = part.GetComponent<IPartComponentValue>(Rules.ShowProgressFor);
		if (_valueChangedEvent != null)
		{
			_showProgressFor.ValueChanged += OnValueChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		if (_valueChangedEvent != null)
		{
			_showProgressFor.ValueChanged -= OnValueChanged;
		}
		_showProgressFor = null;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational2()
	{
		List<PartProgressBar> list = s_partProgressBars.GetValue(Part, (Part _) => new List<PartProgressBar>());
		list.Add(this);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational2()
	{
		if (!s_partProgressBars.TryGetValue(Part, out List<PartProgressBar> list) || !list.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with the part.");
		}
	}

	/// <summary>
	/// Tracks when we are being used for our onvalue, so we can subscribe to the our parts on value
	/// </summary>
	private void OnValueChanged(object? sender, EventArgs e)
	{
		_valueChangedEvent?.Invoke(sender, e);
	}
}
