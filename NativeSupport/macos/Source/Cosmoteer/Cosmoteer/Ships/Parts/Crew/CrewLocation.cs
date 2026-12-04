using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Crew;

/// <summary>
/// A part sub-component whose own location and rotation determines where a single crew is rendered.
/// </summary>
internal class CrewLocation : ChainablePartComponent
{
	/// <summary>
	/// Gets the rules for this crew location component.
	/// </summary>
	public new CrewLocationRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CrewLocationRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new crew location component.
	/// </summary>
	public CrewLocation(CrewLocationRules rules)
		: base(rules)
	{
	}
}
