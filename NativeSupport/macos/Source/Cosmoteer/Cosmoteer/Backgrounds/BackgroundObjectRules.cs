using System;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// Stores rules for a particular object in a background region.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal class BackgroundObjectRules
{
	[Serialize(Optional = true)]
	[Editable]
	public string? Name;

	[Serialize]
	[Editable]
	public Range<int> Count;

	[Serialize]
	public AbsolutePath[] TextureFiles;

	[Serialize(Optional = true)]
	[Editable]
	public Range<Vector2> Size = Vector2.One;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Scale = 1f;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Z = 0f;

	[Serialize(Optional = true)]
	[Editable]
	public Arc Rot = Arc.Zero;

	[Serialize(Optional = true)]
	[Editable]
	public Range<Angle> RotSpeed = Angle.Zero;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> ColorHue = 0f;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> ColorSat = 0f;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> ColorVal = 1f;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> ColorAlpha = 1f;

	[Serialize(Optional = true)]
	[Editable]
	public Range<Time> TwinkleInterval = new Time(1.0);

	[Serialize(Optional = true)]
	[Editable]
	public Range<Color> TwinkleAddColor = Color.Zero;

	[Serialize(Optional = true)]
	[Editable]
	public PerlinNoise2D? PerlinProbability;

	[Serialize(Optional = true)]
	[Editable]
	public float PerlinRandExponent = 1f;

	public Rect[] UVRects;

	public float MaxSize { get; }

	/// <summary>
	/// Reads a BackgroundObjectRules from a GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private BackgroundObjectRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		BackgroundStyleRules style = SerialState.CurrentOperation.GetCustomObject<BackgroundStyleRules>();
		MaxSize = Mathx.Max(Size.Max.X, Size.Max.Y) * Scale.Max;
		MaxSize *= Mathx.Lerp(1f, style.FarPlaneDistance / style.NearPlaneDistance, Z.Min);
		MaxSize *= 1.45f;
	}

	/// <summary>
	/// Returns a suitable location for this object within the specified rect.
	/// </summary>
	public Vector2 PickLocation(Rand rand, Rect rect, uint perlinSeed)
	{
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		if (PerlinProbability == null)
		{
			return rand.PointInside(rect);
		}
		Vector2 loc;
		do
		{
			loc = rand.PointInside(rect);
		}
		while (GetPerlinRandNumber(rand) > PerlinProbability.GetValue(loc, perlinSeed));
		return loc;
	}

	/// <summary>
	/// Returns the string representation of this BackgroundObjectRules.
	/// </summary>
	public override string ToString()
	{
		return Name ?? "";
	}

	/// <summary>
	/// Returns a random number used to compared against the perlin noise value at a particular location.
	/// </summary>
	private float GetPerlinRandNumber(Rand rand)
	{
		float r = Mathx.Pow(rand.Single(), PerlinRandExponent);
		return r * 2f - 1f;
	}
}
