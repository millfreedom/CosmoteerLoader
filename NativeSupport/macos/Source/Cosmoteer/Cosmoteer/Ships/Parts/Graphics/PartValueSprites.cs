using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part component that renders a sprite based on an <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentValue" />.
/// </summary>
internal class PartValueSprites : BasePartValueSprites
{
	private IComponentValueProvider? _valueProvider;

	public new PartValueSpritesRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartValueSpritesRules>(base.Rules);
		}
	}

	public PartValueSprites(PartValueSpritesRules rules)
		: base(rules)
	{
	}

	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoComponentValueProviderGui(gui, _valueProvider, "ValueFrom");
	}

	protected override void OnAddedToPart3(Part part)
	{
		_valueProvider = Rules.ValueFrom.Get(part);
	}

	protected override void OnRemovedFromPart3(Part part)
	{
		_valueProvider = null;
	}

	protected override void OnPartAttached2()
	{
		_valueProvider.ValueChanged += OnValueChanged;
	}

	protected override void OnPartDetaching2()
	{
		_valueProvider.ValueChanged -= OnValueChanged;
	}

	private void OnValueChanged(object? sender, EventArgs e)
	{
		UpdateSprite();
	}

	protected override float GetRawValue()
	{
		return _valueProvider.Value;
	}

	protected override float GetFallbackMaxValue()
	{
		return 1f;
	}
}
