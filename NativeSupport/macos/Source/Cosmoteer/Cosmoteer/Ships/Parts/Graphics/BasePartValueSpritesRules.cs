using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Graphics.BasePartValueSprites" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Graphics.BasePartValueSprites" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BasePartValueSpritesRules : ChainablePartComponentRules
{
	/// <summary>
	/// Specifies how the value should be rounded when choosing a sprite.
	/// </summary>
	public enum RoundMode
	{
		Up,
		Down,
		Nearest
	}

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	[Serialize(Optional = true)]
	public Range<float> Range;

	[Serialize(Optional = true)]
	public float Modulus;

	[Serialize(Optional = true)]
	public RoundMode Round;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? AnimationToggle;

	[Serialize(Optional = true)]
	public ID<PartComponentRules>? AnimationSpeedFactor;

	[Serialize(Optional = true)]
	public Range<float> AnimationSpeedFactorRenormalize = new Range<float>(0f, 1f);

	[Serialize(AlternateAliases = new string[] { "ResourceLevels" })]
	public virtual AtlasSprite[] ValueLevels { get; set; }

	[Serialize(Optional = true, AlternateAliases = new string[] { "HasZeroResourceSprite" })]
	public virtual bool HasZeroValueSprite { get; set; }

	/// <summary>
	/// Returns the AtlasSprite appropriate for the specified value.
	/// </summary>
	public AtlasSprite? GetAtlasSprite(double value, double fallbackMaxValue)
	{
		if (ValueLevels.Length == 0)
		{
			return null;
		}
		if (Modulus != 0f)
		{
			value %= (double)Modulus;
			fallbackMaxValue %= (double)Modulus;
		}
		double resourceFraction = ((!Range.IsRanged && Range.Min == 0f) ? (value / fallbackMaxValue) : ((value - (double)Range.Min) / (double)(Range.Max - Range.Min)));
		int index = ((!HasZeroValueSprite) ? ((int)RoundValue(resourceFraction * (double)ValueLevels.Length) - 1) : ((int)RoundValue(resourceFraction * (double)(ValueLevels.Length - 1))));
		if (index < 0)
		{
			return null;
		}
		if (index >= ValueLevels.Length)
		{
			return ValueLevels[^1];
		}
		return ValueLevels[index];
	}

	/// <summary>
	/// Returns all the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (layerID == Layer)
		{
			AtlasSprite[] valueLevels = ValueLevels;
			for (int i = 0; i < valueLevels.Length; i++)
			{
				yield return valueLevels[i];
			}
		}
	}

	/// <summary>
	/// Rounds the specified value according to the current rounding mode.
	/// </summary>
	protected double RoundValue(double value)
	{
		return Round switch
		{
			RoundMode.Up => Mathx.Ceiling(value), 
			RoundMode.Down => Mathx.Floor(value), 
			RoundMode.Nearest => Mathx.Round(value), 
			_ => throw new Exception("Unknown rounding mode."), 
		};
	}
}
