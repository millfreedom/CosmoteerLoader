using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Acts as a resource storage that converts from another storage on-demand as-needed, holding a small "overflow" reserve to prevent any net loss of resources.
/// </summary>
internal class InlineResourceConverter : BaseResourceStorage, IComponentTriggerProvider
{
	private IResourceStorage? _fromStorage;

	[Serialize(Optional = true)]
	private int _convertedOverflow;

	private bool _updatingResources;

	/// <summary>
	/// Gets the rules for this inline resource converter component.
	/// </summary>
	public new InlineResourceConverterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<InlineResourceConverterRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the amount of resources in this storage.
	/// </summary>
	public override int Resources
	{
		get
		{
			int convertable = (_fromStorage?.Resources ?? 0) / Rules.FromQuantity * Rules.ToQuantity;
			return convertable + _convertedOverflow;
		}
		set
		{
			AddResources(value - Resources);
		}
	}

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	public override int MaxResources
	{
		get
		{
			int maxConvertable = (_fromStorage?.MaxResources ?? 0) / Rules.FromQuantity * Rules.ToQuantity;
			return maxConvertable + Rules.ToQuantity - 1;
		}
	}

	/// <summary>
	/// Gets the amount of resources currently anticipated to be stored in the near future.
	/// </summary>
	public override int AnticipatedResources
	{
		get
		{
			int convertable = (_fromStorage?.AnticipatedResources ?? 0) / Rules.FromQuantity * Rules.ToQuantity;
			return convertable + _convertedOverflow;
		}
	}

	/// <summary>
	/// Gets the amount of resources that is currently ready to use.
	/// </summary>
	public override int ResourcesReadyToUse
	{
		get
		{
			int convertable = (_fromStorage?.ResourcesReadyToUse ?? 0) / Rules.FromQuantity * Rules.ToQuantity;
			return convertable + _convertedOverflow;
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when a resource unit is pulled from the "from" storage.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Invoked when the maximum amount of storable resources in this component has changed.
	/// </summary>
	public override event EventHandler<EventArgs>? MaxResourcesChanged;

	/// <summary>
	/// Initializes a new BaseResourceStorage.
	/// </summary>
	public InlineResourceConverter(InlineResourceConverterRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Adds the specified amount of resources to this resource storage.
	/// Specify a negative number to remove resources.
	/// </summary>
	public override void AddResources(int amount)
	{
		if (amount == 0)
		{
			return;
		}
		if (_fromStorage == null)
		{
			throw new InvalidOperationException("InlineResourceConverter isn't associated with a storage.");
		}
		_updatingResources = true;
		if (amount > 0)
		{
			int converted = Mathx.Min(_convertedOverflow + amount, MaxResources);
			int unconverted = converted * Rules.FromQuantity / Rules.ToQuantity;
			_convertedOverflow = converted % Rules.ToQuantity;
			_fromStorage.AddResources(unconverted);
		}
		else
		{
			amount = Mathx.Min(-amount, Resources);
			int neededConverted = Mathx.Max(amount - _convertedOverflow, 0);
			int neededUnconverted = (neededConverted + Rules.ToQuantity - 1) * Rules.FromQuantity / Rules.ToQuantity;
			if (neededConverted > 0)
			{
				_fromStorage.AddResources(-neededUnconverted);
				Triggered?.Invoke(this, neededConverted);
			}
			_convertedOverflow += neededUnconverted * Rules.ToQuantity / Rules.FromQuantity - amount;
		}
		_updatingResources = false;
		OnResourcesChanged();
	}

	/// <summary>
	/// Returns the amount of resources that are anticipated to be delivered by this source to the specified storage.
	/// </summary>
	public override int GetAnticipatedResourcesFor(IResourceStorage storage)
	{
		if (storage == null)
		{
			throw new ArgumentNullException("storage");
		}
		IReadOnlyList<IAnticipatedResourceSource> anticipatedSources = GetAnticipatedResourceSources();
		if (anticipatedSources == null || anticipatedSources.Count == 0)
		{
			return 0;
		}
		int totalAnticipated = _convertedOverflow;
		for (int i = 0; i < anticipatedSources.Count; i++)
		{
			totalAnticipated += anticipatedSources[i].GetAnticipatedResourcesFor(this);
		}
		return totalAnticipated / Rules.ToQuantity * Rules.FromQuantity;
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		using (gui.InlineLabelLayout($"<white>Converted Overflow:</white> {_convertedOverflow}/{Rules.ToQuantity - 1}", 70f))
		{
			int newOverflow = Mathx.Clamp(gui.Int32EditField(_convertedOverflow), 0, Rules.ToQuantity - 1);
			if (newOverflow != _convertedOverflow)
			{
				_convertedOverflow = newOverflow;
				OnResourcesChanged();
			}
		}
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_fromStorage, "FromStorage");
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		_convertedOverflow = Mathx.Clamp(_convertedOverflow, 0, Rules.ToQuantity - 1);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_fromStorage = part.GetComponent<IResourceStorage>(Rules.FromStorage);
		_fromStorage.AddAnticipatedResourceSource(this);
		_fromStorage.ResourcesChanged += OnFromStorageResourcesChanged;
		_fromStorage.MaxResourcesChanged += OnFromStorageMaxResourcesChanged;
		OnFromStorageResourcesChanged(null, null);
		OnFromStorageMaxResourcesChanged(null, null);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_fromStorage.ResourcesChanged -= OnFromStorageResourcesChanged;
		_fromStorage.MaxResourcesChanged -= OnFromStorageMaxResourcesChanged;
		_fromStorage.RemoveAnticipatedResourceSource(this);
		_fromStorage = null;
		_convertedOverflow = 0;
		OnFromStorageResourcesChanged(null, null);
		OnFromStorageMaxResourcesChanged(null, null);
	}

	/// <summary>
	/// Called when the linked storage's resource count is changed.
	/// </summary>
	private void OnFromStorageResourcesChanged(object? sender, EventArgs? e)
	{
		if (!_updatingResources)
		{
			OnResourcesChanged();
		}
	}

	/// <summary>
	/// Called when the linked storage's max resources is changed.
	/// </summary>
	private void OnFromStorageMaxResourcesChanged(object? sender, EventArgs? e)
	{
		MaxResourcesChanged?.Invoke(this, EventArgs.Empty);
	}
}
