using System;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Random;

namespace Cosmoteer.Backgrounds;

/// <summary>
/// A single rectangular background region.
/// </summary>
internal class BackgroundRegion
{
	/// <summary>s
	/// Gets the quads for this BackgroundRegion.
	/// </summary>
	public BGQuad[] Quads { get; }

	/// <summary>
	/// Creates a new BackgroundRegion.
	/// </summary>
	public BackgroundRegion(BackgroundObjectRules rules, Rect rect, Rand rand, uint perlinSeed)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		int count = rand.Int32(rules.Count);
		Quads = new BGQuad[count];
		for (int i = 0; i < count; i++)
		{
			Vector2 loc = rules.PickLocation(rand, rect, perlinSeed);
			Vector2 size = rand.Vector2(rules.Size);
			float scale = rand.Single(rules.Scale);
			Rect r = Rect.CenteredOn(in loc, size * scale);
			Color c = Color.FromHSVA(Mathx.Wrap(rand.Single(rules.ColorHue), 0f, 360f), rand.Single(rules.ColorSat), rand.Single(rules.ColorVal), rand.Single(rules.ColorAlpha));
			BGQuad quad = default;
			quad.SetPosition(r, rand.Direction(rules.Rot));
			quad.SetUVs(rand.SelectElement(rules.UVRects));
			quad.SetZ(rand.Single(rules.Z));
			quad.SetRotSpeed(rand.Angle(rules.RotSpeed));
			quad.SetColor(c);
			float twinkleInterval = rand.Time(rules.TwinkleInterval);
			float twinkleOffset = rand.Single(0f, twinkleInterval);
			Color twinkleAddColor = rand.Color(rules.TwinkleAddColor);
			quad.SetTwinkle(twinkleInterval, twinkleOffset, twinkleAddColor);
			Quads[i] = quad;
		}
	}
}
