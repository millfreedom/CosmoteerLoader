using System;
using System.Collections.Generic;
using System.Numerics;
using Halfling;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Rendering;

internal class AmbiguousToggledBlendSprites
{
	[Serialize]
	public string SituationCode;

	[Serialize]
	public AtlasSprite[] DamageLevelSprites;

	[Serialize(Optional = true)]
	public float MinDamageFraction;

	[Serialize(Optional = true)]
	public float MaxDamageFraction = 1f;

	[Serialize(Optional = true)]
	public bool AllowRotation = true;

	public void CreateUnambiguousSprites(Dictionary<uint, UnambiguousToggledBlendSprites> unambiguousSprites)
	{
		using TempStack<(uint, int)> pending = TempStack<(uint, int)>.Alloc();
		pending.Push((0u, 0));
		(uint, int) current;
		while (pending.TryPop(out current))
		{
			if (current.Item2 >= SituationCode.Length)
			{
				CreateUnambiguousSpritesForRotations(current.Item1, unambiguousSprites);
				continue;
			}
			current.Item1 = BitOperations.RotateLeft(current.Item1, 1);
			char token = SituationCode[current.Item2];
			switch (token)
			{
			case '0':
				pending.Push((current.Item1, current.Item2 + 1));
				break;
			case '1':
				pending.Push((current.Item1 | 1, current.Item2 + 1));
				break;
			case '*':
				pending.Push((current.Item1, current.Item2 + 1));
				pending.Push((current.Item1 | 1, current.Item2 + 1));
				break;
			default:
				throw new InvalidOperationException($"Character '{token}' in situation code is not valid.");
			}
		}
	}

	public static void CreateUnambiguousSprites(int situationCodeLength, IEnumerable<AmbiguousToggledBlendSprites> ambiguousSprites, Dictionary<uint, UnambiguousToggledBlendSprites> unambiguousSprites, bool allowUndefinedBlendSprites)
	{
		foreach (AmbiguousToggledBlendSprites sprite in ambiguousSprites)
		{
			sprite.CreateUnambiguousSprites(unambiguousSprites);
		}
		uint expectedCodes = (uint)Mathx.Pow(2f, situationCodeLength);
		if (unambiguousSprites.Count != expectedCodes)
		{
			throw new InvalidOperationException($"Expected '{expectedCodes}' generated unambiguous sprites but got '{unambiguousSprites.Count}'.");
		}
	}

	private void CreateUnambiguousSpritesForRotations(uint situationCode, Dictionary<uint, UnambiguousToggledBlendSprites> unambiguousSprites)
	{
		if (!unambiguousSprites.ContainsKey(situationCode))
		{
			unambiguousSprites.Add(situationCode, MakeUnambiguous(0));
		}
		if (!AllowRotation)
		{
			return;
		}
		for (int i = 1; i < SituationCode.Length; i++)
		{
			uint rotatedCode = Mathx.BitShiftWrapped(situationCode, i, SituationCode.Length);
			if (!unambiguousSprites.ContainsKey(rotatedCode))
			{
				unambiguousSprites.Add(rotatedCode, MakeUnambiguous(i));
			}
		}
	}

	private UnambiguousToggledBlendSprites MakeUnambiguous(int uvRot)
	{
		UnambiguousToggledBlendSprites ret = new UnambiguousToggledBlendSprites();
		ret.DamageLevelSprites = new AtlasSprite[DamageLevelSprites.Length];
		for (int i = 0; i < DamageLevelSprites.Length; i++)
		{
			ret.DamageLevelSprites[i] = DamageLevelSprites[i].MakeWithUVRotation(uvRot);
		}
		ret.MinDamageFraction = MinDamageFraction;
		ret.MaxDamageFraction = MaxDamageFraction;
		return ret;
	}
}
