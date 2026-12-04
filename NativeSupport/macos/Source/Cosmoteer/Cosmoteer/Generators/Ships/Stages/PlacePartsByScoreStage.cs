using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// A stage that places multiple types of parts, each with a defined score, up to a maximum score.
/// May be extended to optimize the parts' locations.
/// </summary>
internal class PlacePartsByScoreStage : BasePlacePartsStage
{
	/// <summary>
	/// Associates a score and random weight for a particular part type.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	[ReflectiveEditing(Explicit = true)]
	public class ScoredPart
	{
		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		public ID<PartRules> Part;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(1.0, 10.0, HasSlider = true, SliderInterval = 1.0)]
		public int Score = 1;

		[Serialize(Optional = true)]
		[PortableHash]
		[Editable]
		[Ranged(0.0, 100.0, HasSlider = true, SliderInterval = 1.0)]
		public float Weight = 1f;

		[GenericConstructor]
		protected ScoredPart(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			if (Part == default(ID<PartRules>))
			{
				Part = SerialState.CurrentOperation.GetCustomObject<ShipGenerator>().ShipRules.Parts[0].ID;
			}
		}
	}

	/// <summary>
	/// The possible parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public ScoredPart[] Parts = Array.Empty<ScoredPart>();

	/// <summary>
	/// The minimum total score of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(0.0, 1000.0, HasSlider = true, SliderInterval = 1.0)]
	public int MinScore = 1;

	/// <summary>
	/// The maximum total score of parts to place.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	[Ranged(0.0, 1000.0, HasSlider = true, SliderInterval = 1.0)]
	public int MaxScore = 1;

	/// <summary>
	/// Creates a new PlacePartsByScoreStage.
	/// </summary>
	public PlacePartsByScoreStage()
	{
	}

	/// <summary>
	/// Reads a new PlacePartsByScoreStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PlacePartsByScoreStage(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		List<ScoredPart> availableParts = new List<ScoredPart>(Parts);
		int totalScore = rand.SafeRange(MinScore, MaxScore);
		while (totalScore > 0 && availableParts.Any((ScoredPart p) => p.Score <= totalScore))
		{
			ScoredPart sp = PickPart(totalScore, rand);
			(int, bool)[] allowedRotFlips = GetAllowedRotationFlipsInPreferenceOrder(currentShip, rand);
			LocationComparison comparison = GetLocationComparison(currentShip, rand);
			PartRules pr = currentShip.Rules.PartsByID[sp.Part];
			if (TryFindBestPartLocation(currentShip, pr, allowedRotFlips, comparison, rand, out var loc, out var rot, out var flipX))
			{
				OnPlacingPart(currentShip, pr, pr.GetRect(loc.Location, rot), rot, flipX);
				yield return AddPart(sp.Part, loc.Location, rot, flipX, noError: false, replaceExisting: true);
				OnPartPlaced(currentShip.BlueprintParts[loc.Location]);
				totalScore -= sp.Score;
			}
			else
			{
				availableParts.Remove(sp);
			}
		}
	}

	/// <summary>
	/// Called before a single part is placed.
	/// </summary>
	protected virtual void OnPlacingPart(Ship ship, PartRules part, IntRect loc, int rot, bool flipX)
	{
	}

	/// <summary>
	/// Called after a single part has been placed.
	/// </summary>
	protected virtual void OnPartPlaced(BlueprintPart part)
	{
	}

	/// <summary>
	/// Returns a random ScoredPart whose score is no greater than the specified remaining score.
	/// </summary>
	private ScoredPart PickPart(int remainingScore, Rand rand)
	{
		FloatRouletteWheel<ScoredPart> rw = new FloatRouletteWheel<ScoredPart>();
		foreach (ScoredPart sp in Parts.Where((ScoredPart p) => p.Score <= remainingScore))
		{
			rw.Add(sp, sp.Weight);
		}
		return rw.PickRandom(rand).Object;
	}

	/// <summary>
	/// Returns the allowed rotations for the added parts in preference order, or null if any rotation is allowed with no preference.
	/// The default if not overridden is to allow any rotation.
	/// </summary>
	protected virtual (int Rot, bool FlipX)[]? GetAllowedRotationFlipsInPreferenceOrder(Ship ship, Rand rand)
	{
		return null;
	}

	/// <summary>
	/// Returns a function that compares two possible part locations.
	/// The default if not overridden is to have no preference between locations.
	/// </summary>
	protected virtual LocationComparison GetLocationComparison(Ship ship, Rand rand)
	{
		return BasePlacePartsStage.DefaultComparison;
	}
}
