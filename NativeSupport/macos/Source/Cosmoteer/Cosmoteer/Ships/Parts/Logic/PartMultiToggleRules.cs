using System;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part multi toggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MultiToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartMultiToggleRules : PartComponentRules, IBlueprintComponentToggle
{
	/// <summary>
	/// Stores the rules for a particular toggle reference in a MultiToggle.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ToggleRules
	{
		[Serialize]
		[PortableHash]
		public ComponentToggleReferenceRules Toggle;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool Invert;

		[ObjectTextConstructor]
		private ToggleRules(ObjectTextSerializer s, IOTNode node)
		{
			if (node is OTFieldNode f)
			{
				Toggle = s.Read<ComponentToggleReferenceRules>(f);
			}
			else
			{
				s.ReflectiveRead(node, this);
			}
		}
	}

	[Serialize(Optional = true)]
	[PortableHash]
	public ToggleRules[]? Toggles;

	[Serialize(Optional = true)]
	[PortableHash]
	public BuffMultiProxyRules? ViaBuffs;

	[Serialize]
	[PortableHash]
	public MultiToggleMode Mode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartMultiToggle(this);
	}

	/// <summary>
	/// Returns whether this toggle is currently on.
	/// </summary>
	public bool IsBlueprintToggleOn(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		if (partRules == null)
		{
			throw new ArgumentNullException("partRules");
		}
		if (getToggleMode == null)
		{
			throw new ArgumentNullException("getToggleMode");
		}
		bool on;
		switch (Mode)
		{
		case MultiToggleMode.All:
			on = Toggles?.All(_GetSubToggleState) ?? true;
			break;
		case MultiToggleMode.Any:
			on = Toggles?.Any(_GetSubToggleState) ?? false;
			break;
		case MultiToggleMode.One:
		{
			if (Toggles == null)
			{
				return false;
			}
			on = false;
			ToggleRules[] toggles2 = Toggles;
			foreach (ToggleRules toggle in toggles2)
			{
				if (_GetSubToggleState(toggle))
				{
					if (on)
					{
						on = false;
						break;
					}
					on = true;
				}
			}
			break;
		}
		case MultiToggleMode.None:
		{
			ToggleRules[]? toggles = Toggles;
			on = toggles == null || !toggles.Any(_GetSubToggleState);
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		return on != Invert;
		bool _GetSubToggleState(ToggleRules toggleRules)
		{
			if (!partRules.ComponentsByID.TryGetValue(toggleRules.Toggle.ID, out PartComponentRules toggleRules2))
			{
				throw new InvalidOperationException($"Part {partRules.ID} has no component {toggleRules.Toggle}");
			}
			if (!(toggleRules2 is IBlueprintComponentToggle bct))
			{
				throw new InvalidOperationException($"Component {toggleRules.Toggle} does not support sharing blueprint toggle state.");
			}
			return bct.IsBlueprintToggleOn(partRules, getToggleMode) != toggleRules.Invert;
		}
	}
}
