using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Gui.Quick;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that renders a particular sprite depending on the amount of resources carried by the part.
/// </summary>
internal class PartResourceSprites : BasePartValueSprites
{
	private IResourceStorage? _resourceStorage;

	/// <summary>
	/// Gets the rules for this part resource sprites.
	/// </summary>
	public new PartResourceSpritesRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartResourceSpritesRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part resource sprites component.
	/// </summary>
	public PartResourceSprites(PartResourceSpritesRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_resourceStorage, "ResourceStorage");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart3(Part part)
	{
		_resourceStorage = part.GetComponent<IResourceStorage>(Rules.ResourceStorage);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart3(Part part)
	{
		_resourceStorage = null;
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached2()
	{
		_resourceStorage.ResourcesChanged += OnResourceChanged;
		_resourceStorage.MaxResourcesChanged += OnResourceChanged;
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected override void OnPartDetaching2()
	{
		_resourceStorage.ResourcesChanged -= OnResourceChanged;
		_resourceStorage.MaxResourcesChanged -= OnResourceChanged;
	}

	/// <summary>
	/// Called when the amount of resources carried by this part has changed.
	/// </summary>
	private void OnResourceChanged(object? sender, EventArgs e)
	{
		UpdateSprite();
	}

	protected override float GetRawValue()
	{
		return _resourceStorage.Resources;
	}

	protected override float GetFallbackMaxValue()
	{
		return _resourceStorage.MaxResources;
	}
}
