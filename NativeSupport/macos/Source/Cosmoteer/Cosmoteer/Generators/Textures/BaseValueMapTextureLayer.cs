using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// The base class for texture generator layers that map a value to a color.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
internal abstract class BaseValueMapTextureLayer<TCustomData> : TextureLayer, IEditable
{
	/// <summary>
	/// Stores a color along with its position on the color curve.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectiveEditing(Explicit = true)]
	public struct ColorPoint(Color color, float pos) : IComparable<ColorPoint>, IEditable
	{
		[Serialize]
		[Editable]
		public Color Color = color;

		[Serialize]
		[Editable]
		public float Position = pos;

		public readonly int CompareTo(ColorPoint other)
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

	/// <summary>
	/// Specifies how colors should be interpolated across the color curve.
	/// </summary>
	public enum InterpolateMode
	{
		Off,
		Rgb,
		Hsv
	}

	private const int PRECOMPUTED_RAMP_COLORS = 1024;

	[Serialize(Optional = true)]
	[Editable]
	public InterpolateMode Interpolate = InterpolateMode.Rgb;

	[Serialize(ReadContentOnly = true)]
	[Editable]
	public List<ColorPoint> Colors { get; } = new List<ColorPoint>
	{
		new ColorPoint(Color.Black, -1f),
		new ColorPoint(Color.White, 1f)
	};

	/// <summary>
	/// Initializes a new default-initialized BaseValueMapTextureLayer.
	/// </summary>
	protected BaseValueMapTextureLayer()
	{
	}

	/// <summary>
	/// Reads a BaseValueMapTextureLayer from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected BaseValueMapTextureLayer(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
	}

	/// <summary>
	/// Applies this layer onto the existing contents of the specified TextureData.
	/// </summary>
	public sealed override void ApplyTo(TextureData td, UnmanagedFast2DArray<byte> clippingMask, uint seed, CancellationToken cancellationToken, bool multiThreaded, IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		if (td == null)
		{
			throw new ArgumentNullException("td");
		}
		if (clippingMask == null)
		{
			throw new ArgumentNullException("clippingMask");
		}
		Color[] rampColors = new Color[1024];
		Range<float> rampValueRange = default;
		rampValueRange.Min = Colors[0].Position;
		ref Range<float> reference = ref rampValueRange;
		List<ColorPoint> colors = Colors;
		reference.Max = colors[colors.Count - 1].Position;
		for (int i = 0; i < 1024; i++)
		{
			float t = Mathx.InverseLerp(0f, 1023f, i);
			float value = Mathx.Lerp(rampValueRange, t);
			rampColors[i] = GetRampColor(value);
		}
		TCustomData customData = GetCustomData(heightmaps);
		if (multiThreaded)
		{
			ParallelOptions po = new ParallelOptions();
			po.CancellationToken = cancellationToken;
			Parallel.For(0, td.PixelSize.Y, po, _ApplyRow);
			return;
		}
		for (int y = 0; y < td.PixelSize.Y; y++)
		{
			_ApplyRow(y);
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}
		}
		void _ApplyRow(int y2)
		{
			for (int x = 0; x < td.PixelSize.X; x++)
			{
				float value2 = GetValue(x, y2, td.PixelSize, seed, customData);
				int index = Mathx.Clamp((int)(Mathx.InverseLerp(rampValueRange, value2) * 1024f), 0, 1023);
				Color c = rampColors[index];
				ApplyColor(c, td, clippingMask, x, y2);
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
			Colors.Sort();
		}
		return this;
	}

	/// <summary>
	/// Gets the value for the specified pixel.
	/// </summary>
	protected abstract float GetValue(int x, int y, IntVector2 textureSize, uint seed, TCustomData customData);

	/// <summary>
	/// Returns the custom data to pass into the GetValue method.
	/// </summary>
	protected virtual TCustomData GetCustomData(IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		return default;
	}

	/// <summary>
	/// Returns the ramp color that corresponds to the specified perlin noise value.
	/// </summary>
	protected Color GetRampColor(float value)
	{
		if (Colors.Count == 0)
		{
			return Color.Zero;
		}
		if (value <= Colors[0].Position)
		{
			return Colors[0].Color;
		}
		List<ColorPoint> colors = Colors;
		if (value >= colors[colors.Count - 1].Position)
		{
			List<ColorPoint> colors2 = Colors;
			return colors2[colors2.Count - 1].Color;
		}
		for (int i = Colors.Count - 1; i >= 0; i--)
		{
			ColorPoint cp = Colors[i];
			if (value >= cp.Position)
			{
				switch (Interpolate)
				{
				case InterpolateMode.Off:
					return cp.Color;
				case InterpolateMode.Rgb:
				{
					ColorPoint nextCP2 = Colors[i + 1];
					float t2 = Mathx.InverseLerp(cp.Position, nextCP2.Position, value);
					return Color.Lerp(in cp.Color, in nextCP2.Color, t2);
				}
				case InterpolateMode.Hsv:
				{
					ColorPoint nextCP = Colors[i + 1];
					float t = Mathx.InverseLerp(cp.Position, nextCP.Position, value);
					return Color.LerpHSVA(in cp.Color, in nextCP.Color, t);
				}
				default:
					throw new NotSupportedException($"Unknown interpolate mode '{Interpolate}'.");
				}
			}
		}
		throw new InvalidOperationException("Colors were out of order.");
	}
}
