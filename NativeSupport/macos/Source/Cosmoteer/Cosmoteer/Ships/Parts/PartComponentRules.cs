using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores the rules for a sub-component of a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class PartComponentRules
{
	private delegate PartComponent? CreateComponentDelegate();

	private delegate BlueprintPartComponent? CreateBlueprintComponentDelegate();

	private delegate DestroyedPartComponent? CreateDestroyedComponentDelegate();

	private delegate void DrawBlueprintDelegate(in DrawBlueprintData data);

	public struct DrawBlueprintData
	{
		public required PartRules PartRules;

		public required Ship Ship;

		public required IntVector2 TopLeft;

		public required float Radians;

		public required int Rotation;

		public required bool FlipX;

		public required bool IsValid;

		public required bool IsAtCursor;

		public required Func<IntVector2, PartRectType, PartInfo?> GetPartAt;

		public required Func<ID<PartToggleGuiRules>, int?> GetToggleMode;
	}

	[PortableHash]
	public ID<PartComponentRules> ID = SerialState.CurrentOperation.GetCustomObject<ID<PartComponentRules>>();

	[Serialize(Optional = true)]
	public int? OnlyWithRotation;

	[Serialize(Optional = true)]
	public bool? OnlyWithFlip;

	[Serialize(Optional = true)]
	public bool IncludeWhenUnderConstruction;

	[Serialize(Optional = true)]
	public bool IncludeWhenNotUnderConstruction = true;

	public readonly PartRules PartRules = SerialState.CurrentOperation.GetCustomObject<PartRules>();

	public int ComponentIndex;

	/// <summary>
	/// Specifies the ordering of <see cref="M:Cosmoteer.Ships.Parts.PartComponentRules.DrawBlueprint(Cosmoteer.Ships.Parts.PartComponentRules.DrawBlueprintData@)" /> relative to other components on the part.
	/// Declaration order is used to break ties.
	/// </summary>
	[Serialize(Optional = true)]
	public virtual int BlueprintSortOrder { get; protected set; }

	/// <summary>
	/// Gets the ID used to serialize components of this type in saved games.
	/// </summary>
	public string SerialID
	{
		get
		{
			return field ?? throw new Exception("Attempted to use SerialID before it was set.");
		}
		private set;
	}

	/// <summary>
	/// Gets whether this PartComponentRules will create physical part components.
	/// If not overridden, this will be true if the CreateComponent() method is overridden.
	/// </summary>
	public virtual bool HasPhysicalComponent => new CreateComponentDelegate(CreateComponent).Method.DeclaringType != typeof(PartComponentRules);

	/// <summary>
	/// Gets whether this PartComponentRules will create blueprint part components.
	/// If not overridden, this will be true if the CreateBlueprintComponent() method is overridden.
	/// </summary>
	public virtual bool HasBlueprintComponent => new CreateBlueprintComponentDelegate(CreateBlueprintComponent).Method.DeclaringType != typeof(PartComponentRules);

	/// <summary>
	/// Gets whether this PartComponentRules will create destroyed part components.
	/// If not overridden, this will be true if the CreateDestroyedComponent() method is overridden.
	/// </summary>
	public virtual bool HasDestroyedComponent => new CreateDestroyedComponentDelegate(CreateDestroyedComponent).Method.DeclaringType != typeof(PartComponentRules);

	/// <summary>
	/// Gets whether this PartComponentRules is able to draw ad-hoc blueprints.
	/// If not overridden, this will be true if the DrawBlueprint() method is overridden.
	/// </summary>
	public virtual bool IsBlueprintDrawable => new DrawBlueprintDelegate(DrawBlueprint).Method.DeclaringType != typeof(PartComponentRules);

	/// <summary>
	/// Gets whether this component should be included in lightweight blueprint updates.
	/// </summary>
	public virtual bool IncludeInLightweightBlueprintUpdates => false;

	/// <summary>
	/// Gets whether parts with this component can be targeted by a CrewSource.
	/// </summary>
	public virtual bool CanBeCrewSourceTarget => false;

	/// <summary>
	/// Gets the resource types that parts with this component can supply.
	/// </summary>
	public virtual IEnumerable<ID<ResourceRules>> CanBeResourceSupplierForTypes => Enumerable.Empty<ID<ResourceRules>>();

	/// <summary>
	/// Gets the resource types that parts with this component can be targeted by matching suppliers.
	/// </summary>
	public virtual IEnumerable<ID<ResourceRules>> CanBeResourceSupplierTargetForTypes => Enumerable.Empty<ID<ResourceRules>>();

	/// <summary>
	/// Gets the ID used to identify components of this type.
	/// </summary>
	public string TypeID
	{
		get
		{
			Type type = GetType();
			return type.GetCustomAttribute<SerialDerivedTypeAttribute>(inherit: false)?.TypeName ?? type.Name;
		}
	}

	/// <summary>
	/// Sets the ID used to serialize this component's data in saved games, possibly with the specified prefix.
	/// </summary>
	public virtual void SetSerialID(string? prefix = null)
	{
		SerialID = prefix + ID;
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// </summary>
	public virtual PartComponent CreateComponent()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Creates a new blueprint component using these rules.
	/// </summary>
	public virtual BlueprintPartComponent CreateBlueprintComponent()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Creates a new destroyed component using these rules.
	/// </summary>
	public virtual DestroyedPartComponent CreateDestroyedComponent()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public virtual IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		return Enumerable.Empty<AtlasSprite>();
	}

	/// <summary>
	/// Returns only the indicator atlas sprites for this type of part component.
	/// </summary>
	public virtual IEnumerable<AtlasSprite> GetIndicatorAtlasSprites()
	{
		return Enumerable.Empty<AtlasSprite>();
	}

	/// <summary>
	/// Returns all of the blueprint atlas sprites for this type of part component.
	/// </summary>
	public virtual IEnumerable<AtlasSprite> GetBlueprintAtlasSprites()
	{
		return Enumerable.Empty<AtlasSprite>();
	}

	/// <summary>
	/// Returns the cumulative location of a part component of this type, taking into account those components
	/// that this component is directly or indirectly attached to.
	/// </summary>
	public virtual Vector2 GetTotalLocation(PartRules part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		return (Vector2)part.Size / 2f;
	}

	/// <summary>
	/// Returns the cumulative rotation of a part component of this type, taking into account those components
	/// that this component is directly or indirectly attached to.
	/// </summary>
	public virtual Direction GetTotalRotation(PartRules part)
	{
		return Direction.Zero;
	}

	/// <summary>
	/// Outputs the unconditional and conditional costs for resources stored by this component.
	/// </summary>
	public virtual void GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost? conditionalCost)
	{
		unconditionalCost = 0;
		conditionalCost = null;
	}

	/// <summary>
	/// Draws this component's blueprints at the specified location.
	/// </summary>
	public virtual void DrawBlueprint(in DrawBlueprintData data)
	{
	}
}
