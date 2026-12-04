using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Places a single kind of part in proximity to other kinds of parts.
/// </summary>
internal class PlacePartInProximityStage : PlacePartStage
{
	/// <summary>
	/// Associates an existing type of part that the new part wants to be near with a weight of how important it is to be near that part.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[ReflectiveEditing(Explicit = true)]
	public class ProximatePart
	{
		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		public ID<PartRules> Part;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		public float Weight = 1f;

		[GenericConstructor]
		protected ProximatePart(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			if (Part == default(ID<PartRules>))
			{
				Part = SerialState.CurrentOperation.GetCustomObject<ShipGenerator>().ShipRules.Parts[0].ID;
			}
		}
	}

	/// <summary>
	/// The maximum distance from a potential new part location that an existing part
	/// can be and still count as being "near" the potential location.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int SearchRange = 15;

	/// <summary>
	/// The parts near which the new parts should be placed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ProximatePart[] PlaceNear = Array.Empty<ProximatePart>();

	/// <summary>
	/// Avoids putting additional parts near parts of these types.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ID<PartRules>[] Avoid = Array.Empty<ID<PartRules>>();

	private readonly ThreadLocal<Dictionary<BlueprintPart, float>> _usedParts = new ThreadLocal<Dictionary<BlueprintPart, float>>(() => new Dictionary<BlueprintPart, float>());

	private readonly ThreadLocal<Dictionary<IntRect, float>> _cachedNetWeights = new ThreadLocal<Dictionary<IntRect, float>>(() => new Dictionary<IntRect, float>());

	/// <summary>
	/// Creates a new PlacePartInProximityStage.
	/// </summary>
	public PlacePartInProximityStage()
	{
	}

	/// <summary>
	/// Reads a new PlacePartInProximityStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlacePartInProximityStage(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		if (Avoid.Length != 0)
		{
			foreach (BlueprintPart part in currentShip.BlueprintParts.Where((BlueprintPart p) => Avoid.Contains(p.Rules.ID)))
			{
				MarkPartsAsUsed(GetProximateParts(currentShip, part.PhysicalRect));
			}
		}
		foreach (GeneratorCommand item in base.Generate(currentShip, rand))
		{
			yield return item;
		}
		_usedParts.Value.Clear();
		_cachedNetWeights.Value.Clear();
	}

	/// <summary>
	/// Called before a single part is placed.
	/// </summary>
	protected override void OnPlacingPart(Ship ship, PartRules part, IntRect loc, int rot, bool flipX)
	{
		IntRect physicalRect = part.GetPhysicalRect(loc.Location, rot, flipX);
		MarkPartsAsUsed(GetProximateParts(ship, physicalRect));
		_cachedNetWeights.Value.Clear();
	}

	/// <summary>
	/// Returns a function that compares two possible part locations.
	/// The default if not overridden is to have no preference between locations.
	/// </summary>
	protected override LocationComparison GetLocationComparison(Ship ship, Rand rand)
	{
		return CompareForProximity;
	}

	/// <summary>
	/// Returns less-than 0 if location b should be preferred over location a,
	/// or greater-than 0 if location a should be preferred over location b.
	/// </summary>
	private int CompareForProximity(Ship ship, IntRect aLoc, int aRot, bool aFlipX, IntRect bLoc, int bRot, bool bFlipX)
	{
		float aWeight = GetCachedNetWeight(ship, aLoc);
		float bWeight = GetCachedNetWeight(ship, bLoc);
		return aWeight.CompareTo(bWeight);
	}

	/// <summary>
	/// Returns the net weight for the specified location, or returns a cached computation if available.
	/// </summary>
	private float GetCachedNetWeight(Ship ship, IntRect loc)
	{
		if (_cachedNetWeights.Value.TryGetValue(loc, out var cachedWeight))
		{
			return cachedWeight;
		}
		float weight = GetNetWeight(GetProximateParts(ship, loc));
		_cachedNetWeights.Value.Add(loc, weight);
		return weight;
	}

	/// <summary>
	/// Returns the sum total weight of all the specified proximate parts, minus the weights of any already-used parts.
	/// </summary>
	private float GetNetWeight(Dictionary<BlueprintPart, float> proximateParts)
	{
		float total = 0f;
		foreach (var (part, weight) in proximateParts)
		{
			_usedParts.Value.TryGetValue(part, out var usedWeight);
			total += Mathx.Max(0f, weight - usedWeight) * GetPartWeight(part);
		}
		return total;
	}

	/// <summary>
	/// Marks a fraction of each of the specified parts as used.
	/// </summary>
	private void MarkPartsAsUsed(Dictionary<BlueprintPart, float> proximateParts)
	{
		foreach (var (part, weight) in proximateParts)
		{
			if (_usedParts.Value.TryGetValue(part, out var usedWeight))
			{
				_usedParts.Value[part] = Mathx.Min(1f, weight + usedWeight);
			}
			else
			{
				_usedParts.Value.Add(part, weight);
			}
		}
	}

	/// <summary>
	/// Returns pairs of qualifying parts and weights in proximity to the specified search origin.
	/// </summary>
	private Dictionary<BlueprintPart, float> GetProximateParts(Ship ship, IntRect searchOrigin)
	{
		Dictionary<BlueprintPart, float> ret = new Dictionary<BlueprintPart, float>();
		if (searchOrigin.Any((IntVector2 c) => !ship.Parts.HasPartAt(c, PartRectType.Physical)))
		{
			return ret;
		}
		foreach (var item in ship.Paths.BreadthFirstPassabilitySearch(searchOrigin, SearchRange))
		{
			IntVector2 cell = item.Cell;
			int dist = item.Distance;
			BlueprintPart part = ship.BlueprintParts[cell, PartRectType.Physical];
			if (!(GetPartWeight(part) <= 0f))
			{
				float weight = 1f - (float)dist / (float)SearchRange;
				if (!ret.TryGetValue(part, out var existingWeight) || weight > existingWeight)
				{
					ret[part] = weight;
				}
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns the weight of the specified part according to the user-defined rules.
	/// </summary>
	private float GetPartWeight(BlueprintPart part)
	{
		ProximatePart[] placeNear = PlaceNear;
		foreach (ProximatePart pp in placeNear)
		{
			if (part.Rules.MatchesID(pp.Part))
			{
				return pp.Weight;
			}
		}
		return 0f;
	}
}
