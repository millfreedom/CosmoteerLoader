using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Ships.Stages;

/// <summary>
/// Converts one type of part to another.
/// </summary>
internal class ConvertTypeStage : GeneratorStage
{
	public record struct PartConversion(ID<PartRules> From, ID<PartRules> To);

	/// <summary>
	/// The mapping from original part type to converted part type.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public PartConversion[] Conversions;

	/// <summary>
	/// The chance that the conversion will happen at the center of the ship.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float ChanceAtCenter = 1f;

	/// <summary>
	/// The chance that the conversion will happen at the edge of the ship.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float ChanceAtEdge = 1f;

	/// <summary>
	/// The exponent applied to the chance after the base value is calculated from the part's distance to the center.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float ChanceExponent = 1f;

	/// <summary>
	/// Creates a new ConvertTypeStage.
	/// </summary>
	public ConvertTypeStage()
	{
		Conversions = Array.Empty<PartConversion>();
	}

	/// <summary>
	/// Reads a new ConvertTypeStage from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ConvertTypeStage(GenericSerialReader reader)
		: base(reader)
	{
		if (Conversions == null)
		{
			Conversions = Array.Empty<PartConversion>();
		}
	}

	/// <summary>
	/// Given the specified current ship, returns a list of commands to execute on the ship.
	/// </summary>
	public override IEnumerable<GeneratorCommand> Generate(Ship currentShip, Rand rand)
	{
		TempDictionary<ID<PartRules>, ID<PartRules>> conversionMap = TempDictionary<ID<PartRules>, ID<PartRules>>.Alloc();
		try
		{
			PartConversion[] conversions = Conversions;
			for (int i = 0; i < conversions.Length; i++)
			{
				PartConversion pc = conversions[i];
				conversionMap.Add(pc.From, pc.To);
			}
			List<BlueprintPart> existingParts = new List<BlueprintPart>(currentShip.BlueprintParts.Where((BlueprintPart p) => conversionMap.ContainsKey(p.Rules.ID)));
			float shipRadius = currentShip.BlueprintParts.BoundingRadius;
			Vector2 shipCenter = currentShip.BlueprintParts.LocalCenter;
			for (int i2 = 0; i2 < existingParts.Count; i2++)
			{
				BlueprintPart part = existingParts[i2];
				float d = part.LocalCenter.DistanceTo(in shipCenter);
				float t = Mathx.InverseLerp(0f, shipRadius, d);
				float chance = Mathx.Pow(Mathx.Lerp(ChanceAtCenter, ChanceAtEdge, t), ChanceExponent);
				if (chance > 0f && rand.Single() <= chance)
				{
					ID<PartRules> newID = conversionMap[part.Rules.ID];
					yield return AddPart(newID, part.Location, part.Rotation, part.FlipX, noError: false, replaceExisting: true, autoDoors: false);
				}
			}
		}
		finally
		{
			if (conversionMap != null)
			{
				((IDisposable)conversionMap).Dispose();
			}
		}
	}
}
