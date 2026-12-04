using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// A part sub-component that adds or subtracts from a resource storage when a trigger happens.
/// </summary>
internal class ResourceChange : PartComponent
{
	private IResourceStorage? _resourceStorage;

	private IComponentTriggerProvider? _trigger;

	/// <summary>
	/// Gets the rules for this resource change component.
	/// </summary>
	public new ResourceChangeRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ResourceChangeRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new ResourceChange component.
	/// </summary>
	public ResourceChange(ResourceChangeRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		_resourceStorage = part.GetComponent<IResourceStorage>(Rules.ResourceStorage);
		_trigger = Rules.Trigger.Get(part);
		_trigger.Triggered += OnTriggered;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		_resourceStorage = null;
		_trigger.Triggered -= OnTriggered;
		_trigger = null;
	}

	/// <summary>
	/// Called when the trigger is triggered.
	/// </summary>
	private void OnTriggered(object? sender, TriggerEventArgs e)
	{
		_resourceStorage.AddResources(Rules.Amount.GetValue(Part, e.Value));
	}
}
