using System;
using Cosmoteer.Data;
using Cosmoteer.Scripting;
using Cosmoteer.Ships.Buffs;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Exposes readonly part data to game scripts.
/// </summary>
[ScriptAccessible]
public class PartScriptAccess
{
	private readonly Part _part;

	public string ID => _part.Rules.ID.ToString();

	public int Cost => _part.Rules.Cost;

	public float Density => _part.Rules.Density;

	public int MaxHealth => _part.Rules.MaxHealth;

	public float InitialPenetrationResistance => _part.GetInitialPenetrationResistance(null);

	public float ContinuingPenetrationResistance => _part.GetContinuingPenetrationResistance();

	public int CrewCapacity => _part.Rules.CrewCapacity;

	public bool IsExternal => _part.Rules.IsExternal;

	public bool IsWalled => _part.Rules.IsWalled;

	public float AIValue => _part.Rules.AIValueFactor * (float)_part.Rules.Cost;

	public ShipScriptAccess? Ship => _part.Ship?.ScriptAccess;

	public IntVector2 Location => _part.Location;

	public int Rotation => _part.Rotation;

	public Direction WorldRightDirection => _part.Ship.DetTransformRotationToWorld(_part.Direction);

	public Direction WorldLeftDirection => _part.Ship.DetTransformRotationToWorld(_part.Direction + Angle.OneEighty);

	public Direction WorldUpDirection => _part.Ship.DetTransformRotationToWorld(_part.Direction - Angle.Ninety);

	public Direction WorldDownDirection => _part.Ship.DetTransformRotationToWorld(_part.Direction + Angle.Ninety);

	public IntVector2 Size => _part.Size;

	public IntVector2 PhysicalSize => _part.PhysicalSize;

	public float Mass => _part.Mass;

	public IntRect Rect => _part.Rect;

	public IntRect PhysicalRect => _part.PhysicalRect;

	public Vector2 LocalCenter => _part.LocalPhysicalCenter;

	public Vector2 WorldCenter => _part.WorldPhysicalCenter;

	public int Health => _part.Health;

	public float DamageFraction => _part.DamageFraction;

	public int CreditCostToRepair => _part.CreditCostToRepair;

	/// <summary>
	/// Creates a new PartScriptAccess for the specified ship.
	/// </summary>
	internal PartScriptAccess(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		_part = part;
	}

	public bool IsInCategory(string category)
	{
		foreach (ID<PartCategory> typeCategory in _part.Rules.TypeCategories)
		{
			if (typeCategory.ToString() == category)
			{
				return true;
			}
		}
		return false;
	}

	public bool CanReceiveBuff(string buff)
	{
		if (_part.Rules.ReceivableBuffIDs != null)
		{
			ID<BuffType> buffID = new ID<BuffType>(buff);
			foreach (ID<BuffType> receivableBuff in _part.Rules.ReceivableBuffIDs)
			{
				if (receivableBuff == buffID)
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool IsBuffed(string buff)
	{
		ID<BuffType> buffID = new ID<BuffType>(buff);
		BuffType buffType = GameApp.Rules.Buffs[buffID];
		return _part.Buffs?.ContainsKey(buffType) ?? false;
	}

	public float? GetBuffValue(string buff)
	{
		ID<BuffType> buffID = new ID<BuffType>(buff);
		if (_part.Buffs != null && _part.Buffs.TryGetValue(GameApp.Rules.Buffs[buffID], out var value))
		{
			return value;
		}
		return null;
	}
}
