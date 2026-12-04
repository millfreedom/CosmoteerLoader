using System;
using System.Reflection;
using Cosmoteer.Data;
using Halfling;
using Halfling.Collections;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Stores a scheme of ship paint colors and textures.
/// </summary>
internal class PaintScheme : IEquatable<PaintScheme>, IGenericSerializable
{
	public Color RoofBaseColor;

	public ID<RoofTexture>? RoofBaseTexture;

	public readonly Color[] RoofDecalColors = new Color[3];

	/// <summary>
	/// Initializes a new PaintScheme.
	/// </summary>
	public PaintScheme(Color roofBaseColor, ID<RoofTexture> roofBaseTexture, Color[] roofDecalColors)
	{
		RoofBaseColor = roofBaseColor;
		RoofBaseTexture = roofBaseTexture;
		for (int layer = 0; layer < Mathx.Min(RoofDecalColors.Length, roofDecalColors.Length); layer++)
		{
			RoofDecalColors[layer] = roofDecalColors[layer];
		}
	}

	/// <summary>
	/// Reads a PaintScheme from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected PaintScheme(GenericSerialReader reader)
	{
		RoofBaseColor = reader.ReadOptionalFromPath("RoofBaseColor", Color.White);
		RoofBaseTexture = reader.ReadOptionalFromPath<ID<RoofTexture>?>("RoofBaseTexture", null);
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			RoofDecalColors[layer] = reader.ReadOptionalFromPath($"RoofDecalColor{layer + 1}", Color.White);
		}
	}

	/// <summary>
	/// Returns whether this PaintScheme is equal to the specified other PaintScheme.
	/// </summary>
	public bool Equals(PaintScheme? other)
	{
		if ((object)other == null)
		{
			return false;
		}
		if ((object)other == this)
		{
			return true;
		}
		if (RoofBaseColor.Equals(in other.RoofBaseColor) && object.Equals(RoofBaseTexture, other.RoofBaseTexture))
		{
			return RoofDecalColors.SequenceEqual(other.RoofDecalColors);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this PaintScheme is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is PaintScheme ps)
		{
			return Equals(ps);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this PaintScheme.
	/// </summary>
	public override int GetHashCode()
	{
		HashCode hc = default;
		hc.Add(RoofBaseColor);
		hc.Add(RoofBaseTexture);
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			hc.Add(RoofDecalColors[layer]);
		}
		return hc.ToHashCode();
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("RoofBaseColor", RoofBaseColor);
		writer.WriteToPath("RoofBaseTexture", RoofBaseTexture, typeof(ID<RoofTexture>?));
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			writer.WriteToPath($"RoofDecalColor{layer + 1}", RoofDecalColors[layer]);
		}
	}

	/// <summary>
	/// Returns whether the specified PaintScheme objects are equal.
	/// </summary>
	public static bool operator ==(PaintScheme? ps1, PaintScheme? ps2)
	{
		return object.Equals(ps1, ps2);
	}

	/// <summary>
	/// Returns whether the specified PaintScheme objects are not equal.
	/// </summary>
	public static bool operator !=(PaintScheme? ps1, PaintScheme? ps2)
	{
		return !object.Equals(ps1, ps2);
	}
}
