using System;
using System.Collections.Generic;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores an atlas sprite along with a situation code that determines in what cases the sprite can be blended with other sprites.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AmbiguousBlendSprite
{
	[Serialize]
	public string SituationCode;

	public readonly AtlasSprite[][] RandomDamageLevelSprites;

	[Serialize(Optional = true)]
	public float MinDamageFraction;

	[Serialize(Optional = true)]
	public float MaxDamageFraction = 1f;

	[Serialize(Optional = true)]
	public bool AllowRotation = true;

	/// <summary>
	/// Reads a AmbiguousBlendSprite from the specified reader.
	/// </summary>
	[GenericConstructor]
	public AmbiguousBlendSprite(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		AtlasSprite[] randomSprites;
		AtlasSprite[] dmgLvlSprites;
		if (reader.TryReadFromPath<AtlasSprite>("AtlasSprite", out var sprite))
		{
			RandomDamageLevelSprites = new AtlasSprite[1][] { new AtlasSprite[1] { sprite } };
		}
		else if (reader.TryReadFromPath<AtlasSprite[]>("RandomAtlasSprite", out randomSprites))
		{
			RandomDamageLevelSprites = new AtlasSprite[randomSprites.Length][];
			for (int i = 0; i < RandomDamageLevelSprites.Length; i++)
			{
				RandomDamageLevelSprites[i] = new AtlasSprite[1] { randomSprites[i] };
			}
		}
		else if (reader.TryReadFromPath<AtlasSprite[]>("DamageLevels", out dmgLvlSprites))
		{
			RandomDamageLevelSprites = new AtlasSprite[1][] { dmgLvlSprites };
		}
		else
		{
			if (!reader.TryReadFromPath<AtlasSprite[][]>("RandomDamageLevels", out var rndDmgLvlSprites))
			{
				throw new DeserializeException("Ambiguous blend sprite must define one of 'AtlasSprite', 'RandomAtlasSprite', 'DamageLevels', or 'RandomDamageLevels'.");
			}
			RandomDamageLevelSprites = rndDmgLvlSprites;
		}
	}

	/// <summary>
	/// Generates all the unambiguous sprites from this ambiguous sprite.
	/// </summary>
	/// <param name="unambiguousSprites">Unambiguous sprites will be added to this dictionary. The key is the unambiguous situation code.</param>
	public void CreateUnambiguousSprites(Dictionary<byte, UnambiguousBlendSprite> unambiguousSprites)
	{
		if (unambiguousSprites == null)
		{
			throw new ArgumentNullException("unambiguousSprites");
		}
		if (SituationCode.Length != 8)
		{
			throw new InvalidOperationException("The length of an AmbiguousBlendSprite's SituationCode must be 8.");
		}
		CreateUnambiguousSprites(0, 0, unambiguousSprites);
	}

	/// <summary>
	/// Given the specified unambiguous sprites, fills the specified dictionary with the resulting unambiguous sprites.
	/// </summary>
	public static void CreateUnambiguousSprites(IEnumerable<AmbiguousBlendSprite> ambiguousSprites, Dictionary<byte, UnambiguousBlendSprite> unambiguousSprites, bool allowUndefinedBlendSprites)
	{
		if (ambiguousSprites == null)
		{
			throw new ArgumentNullException("ambiguousSprites");
		}
		if (unambiguousSprites == null)
		{
			throw new ArgumentNullException("unambiguousSprites");
		}
		foreach (AmbiguousBlendSprite ambiguousSprite in ambiguousSprites)
		{
			ambiguousSprite.CreateUnambiguousSprites(unambiguousSprites);
		}
		for (int sitcode = 0; sitcode <= 255; sitcode++)
		{
			if (!unambiguousSprites.ContainsKey((byte)sitcode))
			{
				if (!allowUndefinedBlendSprites)
				{
					throw new InvalidOperationException("No unambiguous sprite was generated for situation code '" + Convert.ToString(sitcode, 2) + "'.");
				}
				unambiguousSprites.Add((byte)sitcode, UnambiguousBlendSprite.Empty);
			}
		}
	}

	/// <summary>
	/// Recursively generates all of the unambiguous sprites from the specified current situation, ambiguous situation code, and atlas sprite.
	/// </summary>
	/// <param name="curSituation">The current situation code already generated.</param>
	/// <param name="i">The current situation code index.</param>
	/// <param name="unambiguousSprites">Unambiguous sprites will be added to this dictionary. The key is the resulting unambiguous situation code.</param>
	private void CreateUnambiguousSprites(byte curSituation, int i, Dictionary<byte, UnambiguousBlendSprite> unambiguousSprites)
	{
		if (i >= SituationCode.Length)
		{
			CreateUnambiguousSpritesForRotations(curSituation, unambiguousSprites);
			return;
		}
		char cur = SituationCode[i];
		switch (cur)
		{
		case '0':
			CreateUnambiguousSprites((byte)(curSituation << 1), i + 1, unambiguousSprites);
			break;
		case '1':
			CreateUnambiguousSprites((byte)((curSituation << 1) | 1), i + 1, unambiguousSprites);
			break;
		case '*':
			CreateUnambiguousSprites((byte)(curSituation << 1), i + 1, unambiguousSprites);
			CreateUnambiguousSprites((byte)((curSituation << 1) | 1), i + 1, unambiguousSprites);
			break;
		default:
			throw new InvalidOperationException($"Character '{cur}' in situation code is not valid.");
		}
	}

	/// <summary>
	/// From the specified base situation and sprite, generates the four unambiguous rotation sprites and situations.
	/// </summary>
	/// <param name="unambiguousSprites">Unambiguous sprites will be added to this dictionary. The key is the resulting unambiguous situation code.</param>
	private void CreateUnambiguousSpritesForRotations(byte baseSituation, Dictionary<byte, UnambiguousBlendSprite> unambiguousSprites)
	{
		if (!unambiguousSprites.ContainsKey(baseSituation))
		{
			unambiguousSprites.Add(baseSituation, MakeUnambiguous(0));
		}
		if (AllowRotation)
		{
			byte newSit = (byte)(((baseSituation & 3) << 6) | ((baseSituation & 0xFC) >> 2));
			if (!unambiguousSprites.ContainsKey(newSit))
			{
				unambiguousSprites.Add(newSit, MakeUnambiguous(1));
			}
			newSit = (byte)(((baseSituation & 0xF) << 4) | ((baseSituation & 0xF0) >> 4));
			if (!unambiguousSprites.ContainsKey(newSit))
			{
				unambiguousSprites.Add(newSit, MakeUnambiguous(2));
			}
			newSit = (byte)(((baseSituation & 0x3F) << 2) | ((baseSituation & 0xC0) >> 6));
			if (!unambiguousSprites.ContainsKey(newSit))
			{
				unambiguousSprites.Add(newSit, MakeUnambiguous(3));
			}
		}
	}

	/// <summary>
	/// Creates an unambiguous version of this AmbiguousBlendSprite with the specified UV coordinate rotation.
	/// </summary>
	private UnambiguousBlendSprite MakeUnambiguous(int uvRot)
	{
		UnambiguousBlendSprite ret = new UnambiguousBlendSprite();
		ret.RandomDamageLevelSprites = new AtlasSprite[RandomDamageLevelSprites.Length][];
		for (int i = 0; i < RandomDamageLevelSprites.Length; i++)
		{
			ret.RandomDamageLevelSprites[i] = new AtlasSprite[RandomDamageLevelSprites[i].Length];
			for (int j = 0; j < RandomDamageLevelSprites[i].Length; j++)
			{
				ret.RandomDamageLevelSprites[i][j] = RandomDamageLevelSprites[i][j].MakeWithUVRotation(uvRot);
			}
		}
		ret.MinDamageFraction = MinDamageFraction;
		ret.MaxDamageFraction = MaxDamageFraction;
		return ret;
	}
}
