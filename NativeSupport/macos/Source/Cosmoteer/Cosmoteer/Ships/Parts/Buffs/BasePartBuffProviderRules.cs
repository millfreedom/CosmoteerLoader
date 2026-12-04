using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Buffs;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// Stores rules common to all buff provider components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BasePartBuffProviderRules : OperationalPartComponentRules, IHighlightOverlayAreaProvider
{
	[PortableHash]
	public BuffType BuffType;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat BuffAmount = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? BuffMultiplier;

	/// <summary>
	/// The value reference for the buff value multiplier for the <see cref="T:Cosmoteer.Ships.Blueprints.Buffs.BlueprintPartBuffProvider" />.
	/// </summary>
	/// <remarks>Affects the value displayed on hover/selection in build mode.</remarks>
	[Serialize(Optional = true)]
	public ComponentValueReferenceRules? BlueprintBuffMultiplier;

	[Serialize(Optional = true)]
	public bool ShowBuffRange;

	[Serialize(Optional = true)]
	public bool BlueprintsOnly;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? BlueprintOverlayToggle;

	[Serialize(Optional = true)]
	public bool InvertBlueprintOverlayToggle;

	public BuffType? ChainsFromBuffType;

	/// <summary>
	/// Gets whether this component should be included in lightweight blueprint updates.
	/// </summary>
	public override bool IncludeInLightweightBlueprintUpdates => true;

	/// <summary>
	/// Gets whether this PartComponentRules will create physical part components.
	/// If not overridden, this will be true if the CreateComponent() method is overridden.
	/// </summary>
	public override bool HasPhysicalComponent => !BlueprintsOnly;

	ID<PartHighlightGuiRules>? IHighlightOverlayAreaProvider.HighlightID => new ID<PartHighlightGuiRules>(BuffType.BuffID.ToString());

	/// <summary>
	/// Reads a new BasePartBuffProviderRules from the specified GenericSerialReader.
	/// </summary>
	protected BasePartBuffProviderRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		ID<BuffType> buffTypeID = reader.ReadFromPath<ID<BuffType>>("BuffType");
		BuffType = GameApp.Rules.Buffs[buffTypeID];
		if (reader.TryReadFromPath<ID<BuffType>>("ChainsFromBuffType", out var chainsFromBuffTypeID))
		{
			ChainsFromBuffType = GameApp.Rules.Buffs[chainsFromBuffTypeID];
			PartRules pr = SerialState.CurrentOperation.GetCustomObject<PartRules>();
			if (pr.ReceivableBuffIDs == null || !pr.ReceivableBuffIDs.Contains(chainsFromBuffTypeID))
			{
				throw new SerializationException($"ChainsFromBuffType is set to {chainsFromBuffTypeID} which is not included in the part's ReceivableBuffs list.");
			}
		}
	}

	public IEnumerable<(IntVector2 Cell, float Intensity)> GetHighlightCells(PartInfo partInfo)
	{
		if (!ShowBuffRange)
		{
			yield break;
		}
		foreach (IntVector2 cell in GetExactArea(partInfo))
		{
			yield return (Cell: cell, Intensity: 1f);
		}
	}

	static BasePartBuffProviderRules()
	{
		BlueprintOverlayManager.RegisterOverlay(1000, () => new BuffProviderBlueprintOverlayRenderer());
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartBuffProvider(this);
	}

	/// <summary>
	/// Creates a new blueprint component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartBuffProvider(this);
	}

	public static bool ShouldDrawProviderOverlay(BlueprintPartBuffProvider provider, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		ID<PartComponentRules>? blueprintOverlayToggle = provider.Rules.BlueprintOverlayToggle;
		if (blueprintOverlayToggle.HasValue)
		{
			ID<PartComponentRules> toggleID = blueprintOverlayToggle.GetValueOrDefault();
			if (provider.Part?.Ship == null)
			{
				return false;
			}
			BlueprintPart part = provider.Part;
			if (part != null && part.TryGetComponent<IComponentToggleProvider>(toggleID, out IComponentToggleProvider toggle))
			{
				return toggle.IsToggleOn != provider.Rules.InvertBlueprintOverlayToggle;
			}
			return provider.Rules.GetBlueprintOverlayToggle().IsBlueprintToggleOn(provider.Part.Rules, getToggleMode) != provider.Rules.InvertBlueprintOverlayToggle;
		}
		return true;
	}

	public IBlueprintComponentToggle? GetBlueprintOverlayToggle()
	{
		ID<PartComponentRules>? blueprintOverlayToggle = BlueprintOverlayToggle;
		if (!blueprintOverlayToggle.HasValue)
		{
			return null;
		}
		PartComponentRules toggleRules = PartRules.ComponentsByID[BlueprintOverlayToggle.Value];
		if (!(toggleRules is IBlueprintComponentToggle blueprintToggle))
		{
			throw new InvalidOperationException($"Component {BlueprintOverlayToggle.Value} does not support blueprint mode.");
		}
		return blueprintToggle;
	}

	/// <summary>
	/// Returns the approximate ship-relative area in which the buff can have an effect, or null if it can affect the whole ship.
	/// This value is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public abstract IntRect? GetApproximateArea(PartInfo provider);

	/// <summary>
	/// Fills the specified collection with all of the cells in the specified provider's buff area.
	/// </summary>
	public abstract IEnumerable<IntVector2> GetExactArea(PartInfo provider);

	/// <summary>
	/// Returns whether the buff provider can buff the specified cell.
	/// </summary>
	public abstract bool CanBuffCell(PartInfo provider, IntVector2 cell);

	/// <summary>
	/// Returns whether this buff provider can buff the specified part.
	/// This is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public abstract bool ShouldBuff(PartInfo provider, PartInfo receiver);

	/// <summary>
	/// Returns the factor of the buff for the specified receiver.
	/// This value is assumed to not change for as long as the buff provider is added to the BuffManager.
	/// </summary>
	public virtual float GetBuffValueFactor(PartInfo provider, PartInfo receiver)
	{
		return 1f;
	}
}
