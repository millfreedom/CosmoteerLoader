using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Rendering;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part toggled components component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ToggledComponents")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartToggledComponentsRules : PartComponentRules
{
	/// <summary>
	/// Specifies whether the sub-components will be included when rendering the ship's blueprints.
	/// </summary>
	public enum IncludeInBlueprintsMode
	{
		False = 0,
		True = 1,
		Dynamic = 2,
		@false = False,
		@true = True,
		dynamic = Dynamic
	}

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Toggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	[Serialize(Optional = true)]
	public IncludeInBlueprintsMode IncludeInBlueprints;

	[PortableHash]
	public readonly List<PartComponentRules> Components = new List<PartComponentRules>();

	/// <summary>
	/// Gets whether parts with this component can be targeted by a CrewSource.
	/// </summary>
	public override bool CanBeCrewSourceTarget => Components.Any((PartComponentRules c) => c.CanBeCrewSourceTarget);

	/// <summary>
	/// Gets the resource types that parts with this component can supply.
	/// </summary>
	public override IEnumerable<ID<ResourceRules>> CanBeResourceSupplierForTypes => Components.SelectMany((PartComponentRules c) => c.CanBeResourceSupplierForTypes);

	/// <summary>
	/// Gets the resource types that parts with this component can be targeted by matching suppliers.
	/// </summary>
	public override IEnumerable<ID<ResourceRules>> CanBeResourceSupplierTargetForTypes => Components.SelectMany((PartComponentRules c) => c.CanBeResourceSupplierTargetForTypes);

	/// <summary>
	/// Deserializes a PartToggledComponentsRules from the specified ObjectText node.
	/// </summary>
	[ObjectTextConstructor]
	private PartToggledComponentsRules(ObjectTextSerializer s, IOTNode node)
	{
		s.ReflectiveRead(node, this);
		using SerialState state = SerialState.BeginOperation();
		if (!(node.FindAtPath("Components", state.GetOTContext(), out OTContext componentsContext) is OTGroupNode componentsNode))
		{
			throw new DeserializeException($"Node at path {node.PathWithFile}/Components ({node.FilePos}) must be a group.");
		}
		foreach (var (componentNode, context) in componentsNode.GetChildrenWithContext(componentsContext))
		{
			if (!(componentNode is OTVoidNode))
			{
				state.SetOTContext(context);
				state.SetCustomObject(new ID<PartComponentRules>(componentNode.Name));
				PartComponentRules pcr = s.Read<PartComponentRules>(componentNode);
				if (!pcr.HasPhysicalComponent)
				{
					throw new DeserializeException("ToggledComponents is not compatible with components of type '" + pcr.GetType().Name + "'.");
				}
				Components.Add(pcr);
			}
		}
	}

	/// <summary>
	/// Sets the ID used to serialize this component's data in saved games, possibly with the specified prefix.
	/// </summary>
	public override void SetSerialID(string? prefix = null)
	{
		base.SetSerialID(prefix);
		foreach (PartComponentRules pcr in Components)
		{
			pcr.SetSerialID(SerialID + ".");
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartToggledComponents(this);
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		foreach (PartComponentRules pcr in Components)
		{
			foreach (AtlasSprite atlasSprite in pcr.GetAtlasSprites(layerID))
			{
				yield return atlasSprite;
			}
		}
	}

	public override IEnumerable<AtlasSprite> GetIndicatorAtlasSprites()
	{
		foreach (PartComponentRules pcr in Components)
		{
			foreach (AtlasSprite indicatorAtlasSprite in pcr.GetIndicatorAtlasSprites())
			{
				yield return indicatorAtlasSprite;
			}
		}
	}

	/// <summary>
	/// Returns whether the contained components should be considered to be "active" in blueprint mode.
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
		if (!partRules.ComponentsByID.TryGetValue(Toggle, out PartComponentRules toggleRules))
		{
			throw new InvalidOperationException($"Part {partRules.ID} has no component {Toggle}");
		}
		if (!(toggleRules is IBlueprintComponentToggle bct))
		{
			throw new InvalidOperationException($"Component {Toggle} does not support sharing blueprint toggle state.");
		}
		return bct.IsBlueprintToggleOn(partRules, getToggleMode) != Invert;
	}

	/// <summary>
	/// Outputs the unconditional and conditional costs for resources stored by this component.
	/// </summary>
	public override void GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost? conditionalCost)
	{
		unconditionalCost = 0;
		int subUnconditionalCost = 0;
		ConditionalResourceCost subConditionalCost = null;
		foreach (PartComponentRules pcr in Components)
		{
			pcr.GetStoredResourcesCosts(out int u, out ConditionalResourceCost c);
			subUnconditionalCost += u;
			subConditionalCost = (ConditionalResourceCost)Delegate.Combine(subConditionalCost, c);
		}
		if (subUnconditionalCost != 0 || subConditionalCost != null)
		{
			conditionalCost = delegate(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode, ref int cost)
			{
				if (IncludeInBlueprints == IncludeInBlueprintsMode.True || (IncludeInBlueprints == IncludeInBlueprintsMode.Dynamic && IsBlueprintToggleOn(partRules, getToggleMode)))
				{
					cost += subUnconditionalCost;
					subConditionalCost?.Invoke(partRules, getToggleMode, ref cost);
				}
			};
		}
		else
		{
			conditionalCost = null;
		}
	}

	/// <summary>
	/// Draws this component's blueprints at the specified location.
	/// </summary>
	public override void DrawBlueprint(in DrawBlueprintData data)
	{
		if (IncludeInBlueprints != IncludeInBlueprintsMode.True && (IncludeInBlueprints != IncludeInBlueprintsMode.Dynamic || !IsBlueprintToggleOn(data.PartRules, data.GetToggleMode)))
		{
			return;
		}
		foreach (PartComponentRules pcr in Components)
		{
			if (pcr.IsBlueprintDrawable)
			{
				pcr.DrawBlueprint(in data);
			}
		}
	}
}
