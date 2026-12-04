using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Performance;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// The base class for decal-like texture layers.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal abstract class BaseDecalsTextureLayer<TDecal> : TextureLayer, IEditable
{
	/// <summary>
	/// Stores a probability along with its position on the color curve.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectiveEditing(Explicit = true)]
	public struct ProbabilityPoint(float probability, float pos) : IComparable<ProbabilityPoint>, IEditable
	{
		[Serialize]
		[Editable]
		public float Probability = probability;

		[Serialize]
		[Editable]
		public float Position = pos;

		public readonly int CompareTo(ProbabilityPoint other)
		{
			return Position.CompareTo(other.Position);
		}

		readonly EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
		{
			return EditorFormFactor.Inline;
		}

		readonly object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
		{
			return ef.OnEditorGui(gui, member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
		}
	}

	[Serialize(Optional = true)]
	[Editable]
	public uint Seed;

	[Serialize(Optional = true)]
	[Editable]
	public Vector2 MinScale { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public Vector2 MaxScale { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public Range<int> Count { get; set; }

	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable]
	public PerlinNoise2D PerlinNoise { get; } = new PerlinNoise2D
	{
		GridSize = new Vector2(4f, 4f)
	};

	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable]
	public PerlinNoiseEdgeEffects EdgeEffects { get; } = new PerlinNoiseEdgeEffects();

	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable]
	public List<ProbabilityPoint> Probabilities { get; } = new List<ProbabilityPoint>
	{
		new ProbabilityPoint(1f, -1f),
		new ProbabilityPoint(1f, 1f)
	};

	[Serialize(Optional = true)]
	[Editable]
	public bool WrapX { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public bool WrapY { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public bool ReadClippingMaskProbability { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public int Tries { get; set; } = 100;

	/// <summary>
	/// Applies this layer onto the existing contents of the specified TextureData.
	/// </summary>
	public override void ApplyTo(TextureData td, UnmanagedFast2DArray<byte> clippingMask, uint seed, CancellationToken cancellationToken, bool multiThreaded, IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		FastRand rand = new FastRand(seed ^ Seed);
		int count = ((Count.Min < Count.Max) ? rand.Int32(Count) : Count.Min);
		for (int i = 0; i < count; i++)
		{
			Vector2? loc = GetDecalLoc(rand, td.PixelSize, clippingMask, seed);
			if (loc.HasValue)
			{
				ApplyDecal(rand, td, clippingMask, loc.Value);
			}
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}
		}
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.ExpandableBelowOrPopout;
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		ef.OnEditorGui(gui, member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
		if (!App.Mouse.LeftButton && ((IQuickGui)gui).Phase == QuickGuiPhase.Output)
		{
			Probabilities.Sort();
		}
		return this;
	}

	/// <summary>
	/// Returns the location for a new decal.
	/// </summary>
	protected virtual Vector2? GetDecalLoc(Rand rand, IntVector2 textureSize, UnmanagedFast2DArray<byte> clippingMask, uint seed)
	{
		Vector2 loc = default;
		int tries = 0;
		do
		{
			if (tries >= Tries)
			{
				return null;
			}
			loc.X = rand.Single(0f, textureSize.X);
			loc.Y = rand.Single(0f, textureSize.Y);
			tries++;
		}
		while (!_IsValidLoc());
		return loc;
		bool _IsValidLoc()
		{
			if (loc.X >= (float)textureSize.X || loc.Y >= (float)textureSize.Y)
			{
				return false;
			}
			float p;
			if (ReadClippingMaskProbability)
			{
				p = (float)(int)clippingMask[(IntVector2)loc] / 255f;
				if (p <= 0f)
				{
					return false;
				}
			}
			else
			{
				p = 1f;
			}
			float xf = loc.X / (float)textureSize.X;
			float yf = loc.Y / (float)textureSize.Y;
			float value = PerlinNoise.GetValue(xf, yf, seed);
			EdgeEffects.ModifyValue(ref value, xf, yf);
			p *= GetRampProbability(value);
			if (!(p >= 1f))
			{
				return rand.Single() < p;
			}
			return true;
		}
	}

	/// <summary>
	/// Returns the ramp probability that corresponds to the specified perlin noise value.
	/// </summary>
	protected virtual float GetRampProbability(float value)
	{
		if (Probabilities.Count == 0)
		{
			return 1f;
		}
		if (value <= Probabilities[0].Position)
		{
			return Probabilities[0].Probability;
		}
		List<ProbabilityPoint> probabilities = Probabilities;
		if (value >= probabilities[probabilities.Count - 1].Position)
		{
			List<ProbabilityPoint> probabilities2 = Probabilities;
			return probabilities2[probabilities2.Count - 1].Probability;
		}
		for (int i = Probabilities.Count - 1; i >= 0; i--)
		{
			ProbabilityPoint pp = Probabilities[i];
			if (value >= pp.Position)
			{
				ProbabilityPoint nextPP = Probabilities[i + 1];
				float t = Mathx.InverseLerp(pp.Position, nextPP.Position, value);
				return Mathx.Lerp(pp.Probability, nextPP.Probability, t);
			}
		}
		throw new InvalidOperationException("Probabilities were out of order.");
	}

	/// <summary>
	/// Applies the specified decal to the specified location.
	/// </summary>
	protected virtual void ApplyDecal(Rand rand, TextureData td, UnmanagedFast2DArray<byte> clippingMask, Vector2 loc)
	{
		float scaleT = rand.Single();
		Vector2 scale = Vector2.Lerp(MinScale, MaxScale, scaleT);
		Vector2 decalSize = (Vector2)td.PixelSize * scale;
		loc.X -= decalSize.X / 2f;
		loc.Y -= decalSize.Y / 2f;
		TDecal decal = GetDecal(loc, scale, td, rand);
		for (int j = 0; (float)j < decalSize.Y; j++)
		{
			int finalY = (int)Mathx.Floor((float)j + loc.Y);
			if (WrapY)
			{
				finalY = Mathx.Wrap(finalY, td.PixelSize.Y);
			}
			else if (finalY < 0 || finalY >= td.PixelSize.Y)
			{
				continue;
			}
			float v = (float)j / decalSize.Y;
			for (int i = 0; (float)i < decalSize.X; i++)
			{
				int finalX = (int)Mathx.Floor((float)i + loc.X);
				if (WrapX)
				{
					finalX = Mathx.Wrap(finalX, td.PixelSize.X);
				}
				else if (finalX < 0 || finalX >= td.PixelSize.X)
				{
					continue;
				}
				float u = (float)i / decalSize.X;
				Color c = GetDecalColor(decal, u, v, td, finalX, finalY, rand);
				ApplyColor(c, td, clippingMask, finalX, finalY);
			}
		}
	}

	/// <summary>
	/// Randomly selects a decal to paint onto the texture.
	/// </summary>
	protected abstract TDecal GetDecal(Vector2 loc, Vector2 scale, TextureData td, Rand rand);

	/// <summary>
	/// Returns the pixel color for the specified decal at the specified location.
	/// </summary>
	protected abstract Color GetDecalColor(TDecal decal, float decalU, float decalV, TextureData td, int tdX, int tdY, Rand rand);
}
