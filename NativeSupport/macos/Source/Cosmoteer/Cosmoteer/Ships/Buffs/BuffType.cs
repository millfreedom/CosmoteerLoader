using Cosmoteer.Data;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Buffs;

/// <summary>
/// Stores information about a specific type of buff.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BuffType
{
	public readonly ID<BuffType> BuffID;

	[Serialize(Optional = true)]
	[PortableHash]
	public ValueCombineMode CombineMode;

	[Serialize(Optional = true)]
	[PortableHash]
	public float BaseValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinValue = float.NegativeInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxValue = float.PositiveInfinity;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Exponent = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Multiplier = 1f;

	[Serialize(Optional = true)]
	public ISprite? Icon;

	[Serialize(Optional = true)]
	public string? IconTextFormatKey;

	[Serialize(Optional = true)]
	public float IconTextMultiply = 1f;

	[Serialize(Optional = true)]
	public float IconTextAdd;

	[Serialize(Optional = true)]
	public int IconPriority;

	[Serialize(Optional = true)]
	public bool ShowIconTextForZeroValue = true;

	[Serialize(Optional = true)]
	public Color RectBorderColor;

	[Serialize(Optional = true)]
	public Color RectFillColor;

	[GenericConstructor]
	public BuffType(GenericSerialReader reader)
	{
		BuffID = (ID<BuffType>)SerialState.CurrentOperation.GetCustomObject("Key");
		reader.ReflectiveRead(this);
	}

	/// <summary>Returns a string that represents the current object.</summary>
	/// <returns>A string that represents the current object.</returns>
	public override string ToString()
	{
		return BuffID.ToString();
	}
}
