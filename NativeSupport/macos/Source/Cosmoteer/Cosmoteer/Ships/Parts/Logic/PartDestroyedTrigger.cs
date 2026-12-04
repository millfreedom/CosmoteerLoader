using System;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that triggers immediately before its part is destroyed. 
/// </summary>
internal class PartDestroyedTrigger : PartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	public new PartDestroyedTrigger Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartDestroyedTrigger>(base.Rules);
		}
	}

	public event EventHandler<TriggerEventArgs>? Triggered;

	public PartDestroyedTrigger(PartDestroyedTriggerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart(Part part)
	{
		part.Destroying += OnPartDestroying;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart(Part part)
	{
		part.Destroying -= OnPartDestroying;
	}

	/// <summary>
	/// Called when the attached part's health changes.
	/// </summary>
	private void OnPartDestroying(object? sender, EventArgs e)
	{
		Triggered?.Invoke(sender, TriggerEventArgs.Default);
	}
}
