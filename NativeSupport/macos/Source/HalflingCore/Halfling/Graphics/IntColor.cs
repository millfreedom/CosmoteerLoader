using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.ObjectBits;
using Halfling.ObjectText;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.Binary;
using Halfling.Serialization.ObjectBits;
using Halfling.Serialization.ObjectText;
using Halfling.SourceGenerators;

namespace Halfling.Graphics;

/// <summary>
/// Stores a color as an integer with one byte for each of the four channels in BGRA order.
/// </summary>
[StructLayout(LayoutKind.Explicit)]
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "R", "G", "B", "A" }, "ValueTuple<byte, byte>", new string[] { "Item1", "Item2" })]
[GenerateSwizzles(new string[] { "R", "G", "B", "A" }, "ValueTuple<byte, byte, byte>", new string[] { "Item1", "Item2", "Item3" })]
[GenerateSwizzles(new string[] { "R", "G", "B", "A" }, "IntColor", new string[] { "R", "G", "B", "A" })]
public struct IntColor : IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEquatable<IntColor>, IEquatable<Color>, IEquatable<int>, IComparable, IComparable<IntColor>, IComparable<Color>, IComparable<int>, IEditable, IFormattable, IEqualityOperators<IntColor, IntColor, bool>, IAdditionOperators<IntColor, IntColor, IntColor>, ISubtractionOperators<IntColor, IntColor, IntColor>, IMultiplyOperators<IntColor, IntColor, IntColor>, IDivisionOperators<IntColor, IntColor, IntColor>, IModulusOperators<IntColor, IntColor, IntColor>, IAdditiveIdentity<IntColor, IntColor>, IMultiplicativeIdentity<IntColor, IntColor>
{
	public static readonly IntColor Zero;

	public static readonly IntColor Black;

	public static readonly IntColor Red;

	public static readonly IntColor Green;

	public static readonly IntColor Blue;

	public static readonly IntColor Yellow;

	public static readonly IntColor Orange;

	public static readonly IntColor Magenta;

	public static readonly IntColor Cyan;

	public static readonly IntColor White;

	public static readonly IntColor Gray;

	public static readonly IntColor TransparentWhite;

	/// <summary>
	/// A collection of string names mapped to color values.
	/// Adding new names to this collection will allow colors to be serialized and deserialized using those names.
	/// </summary>
	public static readonly Dictionary<string, IntColor> NamedColors;

	/// <summary>
	/// All four color channels combined as a single 32-bit integer value.
	/// </summary>
	[FieldOffset(0)]
	public int IntValue;

	/// <summary>
	/// The red component.
	/// </summary>
	[FieldOffset(2)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public byte R;

	/// <summary>
	/// The green component.
	/// </summary>
	[FieldOffset(1)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public byte G;

	/// <summary>
	/// The blue component.
	/// </summary>
	[FieldOffset(0)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public byte B;

	/// <summary>
	/// The alpha component.
	/// </summary>
	[FieldOffset(3)]
	[Serialize(InheritMember = true)]
	[PortableHash]
	public byte A;

	public static IntColor AdditiveIdentity => Zero;

	public static IntColor MultiplicativeIdentity => White;

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte&gt; corresponding to the (R, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte) RR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, R);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (R, G) components of this IntColor.
	/// </summary>
	public (byte, byte) RG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, G) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (R, B) components of this IntColor.
	/// </summary>
	public (byte, byte) RB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, B) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (R, A) components of this IntColor.
	/// </summary>
	public (byte, byte) RA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, A) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (G, R) components of this IntColor.
	/// </summary>
	public (byte, byte) GR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, R) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte&gt; corresponding to the (G, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte) GG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, G);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (G, B) components of this IntColor.
	/// </summary>
	public (byte, byte) GB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, B) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (G, A) components of this IntColor.
	/// </summary>
	public (byte, byte) GA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, A) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (B, R) components of this IntColor.
	/// </summary>
	public (byte, byte) BR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, R) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (B, G) components of this IntColor.
	/// </summary>
	public (byte, byte) BG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, G) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte&gt; corresponding to the (B, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte) BB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, B);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (B, A) components of this IntColor.
	/// </summary>
	public (byte, byte) BA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, A) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (A, R) components of this IntColor.
	/// </summary>
	public (byte, byte) AR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, R) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (A, G) components of this IntColor.
	/// </summary>
	public (byte, byte) AG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, G) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte&gt; corresponding to the (A, B) components of this IntColor.
	/// </summary>
	public (byte, byte) AB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, B) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte&gt; corresponding to the (A, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte) AA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, A);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, R, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, R, R);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, R, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, R, G);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, R, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, R, B);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, R, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, R, A);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, G, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, G, R);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, G, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, G, B) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) RGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, G, B) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, G, A) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) RGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, G, A) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, B, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, B, R);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, B, G) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) RBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, B, G) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, B, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, B, A) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) RBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, B, A) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, A, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, A, R);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, A, G) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) RAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, A, G) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, A, B) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) RAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (R, A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(R, A, B) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (R, A, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) RAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (R, A, A);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, R, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, R, R);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, R, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, R, G);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, R, B) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) GRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, R, B) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, R, A) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) GRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, R, A) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, G, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, G, R);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, G, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, G, G);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, G, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, G, B);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, G, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, B, R) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) GBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, B, R) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, B, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, B, G);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, B, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, B, A) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) GBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, B, A) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, A, R) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) GAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, A, R) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, A, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, A, G);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, A, B) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) GAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (G, A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(G, A, B) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (G, A, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) GAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (G, A, A);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, R, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, R, G) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) BRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, R, G) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, R, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, R, B);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, R, A) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) BRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, R, A) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, G, R) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) BGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, G, R) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, G, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, G, G);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, G, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, G, B);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, G, A) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) BGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, G, A) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, B, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, B, R);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, B, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, B, G);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, B, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, B, B);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, B, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, B, A);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, A, R) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) BAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, A, R) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, A, G) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) BAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (B, A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(B, A, G) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, A, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, A, B);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (B, A, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) BAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (B, A, A);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, R, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) ARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, R, G) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) ARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, R, G) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, R, B) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) ARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, R, B) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, R, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) ARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, R, A);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, G, R) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) AGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, G, R) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, G, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) AGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, G, B) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) AGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, G, B) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, G, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) AGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, B, R) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) ABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, B, R) = value;
		}
	}

	/// <summary>
	/// Gets or sets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, B, G) components of this IntColor.
	/// </summary>
	public (byte, byte, byte) ABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return (A, B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			(A, B, G) = value;
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, B, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) ABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, B, B);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, B, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) ABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, B, A);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, A, R) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) AAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, A, R);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, A, G) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) AAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, A, G);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, A, B) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) AAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, A, B);
		}
	}

	/// <summary>
	/// Gets a ValueTuple&lt;byte, byte, byte&gt; corresponding to the (A, A, A) components of this IntColor.
	/// </summary>
	public readonly (byte, byte, byte) AAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return (A, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RRRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RRRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RRRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RRRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RRGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RRGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RRGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RRGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RRBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RRBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RRBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RRBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RRAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RRAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RRAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, R, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RRAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, R, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (R, G, B, A) components of this IntColor.
	/// </summary>
	public IntColor RGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(R, G, B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.R;
			G = value.G;
			B = value.B;
			A = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, A, G);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (R, G, A, B) components of this IntColor.
	/// </summary>
	public IntColor RGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(R, G, A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.R;
			G = value.G;
			A = value.B;
			B = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, G, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, G, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RBRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RBRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RBRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RBRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RBGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RBGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RBGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, G, B);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (R, B, G, A) components of this IntColor.
	/// </summary>
	public IntColor RBGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(R, B, G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.R;
			B = value.G;
			G = value.B;
			A = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RBBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RBBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RBBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RBBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RBAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, A, R);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (R, B, A, G) components of this IntColor.
	/// </summary>
	public IntColor RBAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(R, B, A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.R;
			B = value.G;
			A = value.B;
			G = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RBAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, B, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RBAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, B, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (R, A, G, B) components of this IntColor.
	/// </summary>
	public IntColor RAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(R, A, G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.R;
			A = value.G;
			G = value.B;
			B = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, B, R);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (R, A, B, G) components of this IntColor.
	/// </summary>
	public IntColor RABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(R, A, B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.R;
			A = value.G;
			B = value.B;
			G = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor RAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor RAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor RAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (R, A, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor RAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(R, A, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GRRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GRRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GRRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GRRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GRGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GRGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GRGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GRGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GRBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GRBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GRBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (G, R, B, A) components of this IntColor.
	/// </summary>
	public IntColor GRBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(G, R, B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.R;
			R = value.G;
			B = value.B;
			A = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GRAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GRAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, A, G);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (G, R, A, B) components of this IntColor.
	/// </summary>
	public IntColor GRAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(G, R, A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.R;
			R = value.G;
			A = value.B;
			B = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, R, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GRAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, R, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, G, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, G, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GBRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GBRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GBRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, R, B);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (G, B, R, A) components of this IntColor.
	/// </summary>
	public IntColor GBRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(G, B, R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.R;
			B = value.G;
			R = value.B;
			A = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GBGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GBGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GBGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GBGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GBBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GBBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GBBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GBBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, B, A);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (G, B, A, R) components of this IntColor.
	/// </summary>
	public IntColor GBAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(G, B, A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.R;
			B = value.G;
			A = value.B;
			R = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GBAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GBAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, B, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GBAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, B, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, R, G);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (G, A, R, B) components of this IntColor.
	/// </summary>
	public IntColor GARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(G, A, R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.R;
			A = value.G;
			R = value.B;
			B = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (G, A, B, R) components of this IntColor.
	/// </summary>
	public IntColor GABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(G, A, B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.R;
			A = value.G;
			B = value.B;
			R = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor GAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor GAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor GAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (G, A, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor GAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(G, A, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BRRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BRRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BRRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BRRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BRGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BRGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BRGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, G, B);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (B, R, G, A) components of this IntColor.
	/// </summary>
	public IntColor BRGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(B, R, G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.R;
			R = value.G;
			G = value.B;
			A = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BRBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BRBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BRBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BRBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BRAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, A, R);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (B, R, A, G) components of this IntColor.
	/// </summary>
	public IntColor BRAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(B, R, A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.R;
			R = value.G;
			A = value.B;
			G = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BRAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, R, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BRAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, R, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, R, B);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (B, G, R, A) components of this IntColor.
	/// </summary>
	public IntColor BGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(B, G, R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.R;
			G = value.G;
			R = value.B;
			A = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, B, A);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (B, G, A, R) components of this IntColor.
	/// </summary>
	public IntColor BGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(B, G, A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.R;
			G = value.G;
			A = value.B;
			R = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, G, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, G, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BBRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BBRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BBRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BBRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BBGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BBGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BBGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BBGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BBBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BBBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BBBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BBBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BBAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BBAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BBAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, B, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BBAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, B, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (B, A, R, G) components of this IntColor.
	/// </summary>
	public IntColor BARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(B, A, R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.R;
			A = value.G;
			R = value.B;
			G = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, R, A);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (B, A, G, R) components of this IntColor.
	/// </summary>
	public IntColor BAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(B, A, G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.R;
			A = value.G;
			G = value.B;
			R = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor BAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor BAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor BAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (B, A, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor BAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(B, A, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor ARRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor ARRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor ARRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ARRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor ARGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor ARGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (A, R, G, B) components of this IntColor.
	/// </summary>
	public IntColor ARGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(A, R, G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.R;
			R = value.G;
			G = value.B;
			B = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ARGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor ARBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, B, R);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (A, R, B, G) components of this IntColor.
	/// </summary>
	public IntColor ARBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(A, R, B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.R;
			R = value.G;
			B = value.B;
			G = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor ARBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ARBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor ARAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor ARAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor ARAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, R, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ARAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, R, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor AGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, R, G);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (A, G, R, B) components of this IntColor.
	/// </summary>
	public IntColor AGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(A, G, R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.R;
			G = value.G;
			R = value.B;
			B = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor AGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor AGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (A, G, B, R) components of this IntColor.
	/// </summary>
	public IntColor AGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(A, G, B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.R;
			G = value.G;
			B = value.B;
			R = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor AGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor AGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor AGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, G, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, G, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor ABRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (A, B, R, G) components of this IntColor.
	/// </summary>
	public IntColor ABRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(A, B, R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.R;
			B = value.G;
			R = value.B;
			G = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor ABRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ABRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, R, A);
		}
	}

	/// <summary>
	/// Gets or sets a IntColor corresponding to the (A, B, G, R) components of this IntColor.
	/// </summary>
	public IntColor ABGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new IntColor(A, B, G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.R;
			B = value.G;
			G = value.B;
			R = value.A;
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor ABGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor ABGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ABGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor ABBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor ABBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor ABBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ABBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor ABAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor ABAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor ABAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, B, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor ABAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, B, A, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, R, R) components of this IntColor.
	/// </summary>
	public readonly IntColor AARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, R, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, R, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, R, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, R, B) components of this IntColor.
	/// </summary>
	public readonly IntColor AARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, R, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, R, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, R, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, G, R) components of this IntColor.
	/// </summary>
	public readonly IntColor AAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, G, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, G, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, G, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, G, B) components of this IntColor.
	/// </summary>
	public readonly IntColor AAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, G, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, G, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, G, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, B, R) components of this IntColor.
	/// </summary>
	public readonly IntColor AABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, B, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, B, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, B, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, B, B) components of this IntColor.
	/// </summary>
	public readonly IntColor AABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, B, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, B, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, B, A);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, A, R) components of this IntColor.
	/// </summary>
	public readonly IntColor AAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, A, R);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, A, G) components of this IntColor.
	/// </summary>
	public readonly IntColor AAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, A, G);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, A, B) components of this IntColor.
	/// </summary>
	public readonly IntColor AAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, A, B);
		}
	}

	/// <summary>
	/// Gets a IntColor corresponding to the (A, A, A, A) components of this IntColor.
	/// </summary>
	public readonly IntColor AAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new IntColor(A, A, A, A);
		}
	}

	/// <summary>
	/// Constructs the collection of named colors.
	/// </summary>
	static IntColor()
	{
		Zero = default;
		Black = new IntColor(0, 0, 0);
		Red = new IntColor(byte.MaxValue, 0, 0);
		Green = new IntColor(0, byte.MaxValue, 0);
		Blue = new IntColor(0, 0, byte.MaxValue);
		Yellow = new IntColor(byte.MaxValue, byte.MaxValue, 0);
		Orange = new IntColor(byte.MaxValue, 127, 0);
		Magenta = new IntColor(byte.MaxValue, 0, byte.MaxValue);
		Cyan = new IntColor(0, byte.MaxValue, byte.MaxValue);
		White = new IntColor(byte.MaxValue, byte.MaxValue, byte.MaxValue);
		Gray = new IntColor(127, 127, 127);
		TransparentWhite = new IntColor(byte.MaxValue, byte.MaxValue, byte.MaxValue, 0);
		NamedColors = new Dictionary<string, IntColor>(StringComparer.InvariantCultureIgnoreCase);
		FieldInfo[] fields = typeof(IntColor).GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fi in fields)
		{
			if (fi.FieldType == typeof(IntColor))
			{
				NamedColors.Add(fi.Name, (IntColor)fi.GetValue(null));
			}
		}
	}

	/// <summary>
	/// Creates a new IntColor initialized to the specified ARGB integer.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntColor(int intValue)
	{
		IntValue = intValue;
		Unsafe.SkipInit<byte>(out R);
		Unsafe.SkipInit<byte>(out G);
		Unsafe.SkipInit<byte>(out B);
		Unsafe.SkipInit<byte>(out A);
	}

	/// <summary>
	/// Creates a new IntColor initialized to the specified RGBA values between 0 and 255.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntColor(byte r, byte g, byte b, byte a = byte.MaxValue)
	{
		R = r;
		G = g;
		B = b;
		A = a;
		Unsafe.SkipInit<int>(out IntValue);
	}

	/// <summary>
	/// Creates a new IntColor initialized to the specified Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public IntColor(in Color color)
	{
		R = (byte)(Mathx.Clamp01(color.R) * 255f);
		G = (byte)(Mathx.Clamp01(color.G) * 255f);
		B = (byte)(Mathx.Clamp01(color.B) * 255f);
		A = (byte)(Mathx.Clamp01(color.A) * 255f);
		Unsafe.SkipInit<int>(out IntValue);
	}

	/// <summary>
	/// Deconstructs this IntColor into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out byte r, out byte g, out byte b, out byte a)
	{
		r = R;
		g = G;
		b = B;
		a = A;
	}

	/// <summary>
	/// Deconstructs this IntColor into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out byte r, out byte g, out byte b)
	{
		r = R;
		g = G;
		b = B;
	}

	/// <summary>
	/// Returns whether this IntColor is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (!(obj is IntColor intColor))
		{
			if (!(obj is Color color))
			{
				if (obj is int argb)
				{
					return Equals(argb);
				}
				return false;
			}
			return Equals(in color);
		}
		return Equals(intColor);
	}

	/// <summary>
	/// Returns whether this IntColor is equal to the specified IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(IntColor color)
	{
		if (R.Equals(color.R) && B.Equals(color.B) && G.Equals(color.G))
		{
			return A.Equals(color.A);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this IntColor is equal to the specified Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Color color)
	{
		return color.Equals(this);
	}

	/// <summary>
	/// Returns whether this IntColor is equal to the specified Color.
	/// </summary>
	bool IEquatable<Color>.Equals(Color other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Returns whether this IntColor is equal to the specified ARGB integer.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(int argb)
	{
		return Equals(new IntColor(argb));
	}

	/// <summary>
	/// Compares this IntColor to the specified object.
	/// </summary>
	public readonly int CompareTo(object? obj)
	{
		if (!(obj is IntColor intColor))
		{
			if (!(obj is Color color))
			{
				if (!(obj is int argb))
				{
					if (obj == null)
					{
						return 1;
					}
					throw new NotSupportedException("Cannot compare an IntColor to an object of type " + obj.GetType().FullName + ".");
				}
				return CompareTo(argb);
			}
			return CompareTo(in color);
		}
		return CompareTo(intColor);
	}

	/// <summary>
	/// Compares this IntColor to the specified IntColor.
	/// </summary>
	public readonly int CompareTo(IntColor color)
	{
		int ret = R.CompareTo(color.R);
		if (ret != 0)
		{
			return ret;
		}
		ret = G.CompareTo(color.G);
		if (ret != 0)
		{
			return ret;
		}
		ret = B.CompareTo(color.B);
		if (ret != 0)
		{
			return ret;
		}
		return A.CompareTo(color.A);
	}

	/// <summary>
	/// Compares this IntColor to the specified Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in Color color)
	{
		return new Color(this).CompareTo(in color);
	}

	/// <summary>
	/// Compares this IntColor to the specified Color.
	/// </summary>
	int IComparable<Color>.CompareTo(Color other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Compares this IntColor to the specified integer argb.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(int argb)
	{
		return CompareTo(new IntColor(argb));
	}

	/// <summary>
	/// Returns the hash code for this IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override readonly int GetHashCode()
	{
		int hash = 17;
		hash = hash * 23 + R.GetHashCode();
		hash = hash * 23 + G.GetHashCode();
		hash = hash * 23 + B.GetHashCode();
		return hash * 23 + A.GetHashCode();
	}

	/// <summary>
	/// Returns the string representation of this IntColor.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{R={R}, G={G}, B={B}, A={A}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntColor.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{R={R.ToString(format)}, G={G.ToString(format)}, B={B.ToString(format)}, A={A.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntColor.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{R={R.ToString(provider)}, G={G.ToString(provider)}, B={B.ToString(provider)}, A={A.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this IntColor.
	/// </summary>
	public readonly string ToString(string? format, IFormatProvider? provider)
	{
		return $"{{R={R.ToString(format, provider)}, G={G.ToString(format, provider)}, B={B.ToString(format, provider)}, A={A.ToString(format, provider)}}}";
	}

	/// <summary>
	/// Returns the specified text surrounded by XML that shows the text in this color.
	/// </summary>
	public readonly string FormatWithXml(string text)
	{
		return $"<color r=\"{R.ToString(CultureInfo.InvariantCulture)}\" g=\"{G.ToString(CultureInfo.InvariantCulture)}\" b=\"{B.ToString(CultureInfo.InvariantCulture)}\" a=\"{A.ToString(CultureInfo.InvariantCulture)}\">{text}</color>";
	}

	/// <summary>
	/// Converts this IntColor to a Color.
	/// </summary>
	public readonly Color ToColor()
	{
		return new Color(this);
	}

	/// <summary>
	/// Returns the hex string representation of this IntColor.
	/// </summary>
	public readonly string ToHex()
	{
		return ((R << 24) | (G << 16) | (B << 8) | A).ToString("X8");
	}

	/// <summary>
	/// Serializes IntColor Color to an ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTFieldNode field)
		{
			IntColor c = this;
			string name = NamedColors.FirstOrDefault((KeyValuePair<string, IntColor> kvp) => kvp.Value == c).Key;
			if (name != null)
			{
				field.Value = name;
			}
			else
			{
				node = OTListNode.Replace(node, 0, Array.Empty<string>());
			}
			return;
		}
		if (node is OTListNode list)
		{
			s.WriteToPath(list, "0", R, WriteFlags.None, null, member);
			s.WriteToPath(list, "1", G, WriteFlags.None, null, member);
			s.WriteToPath(list, "2", B, WriteFlags.None, null, member);
			if (A != 1 || list.Count >= 4)
			{
				s.WriteToPath(list, "3", A, WriteFlags.None, null, member);
			}
			return;
		}
		if (!(node is OTGroupNode))
		{
			node = OTGroupNode.Replace(node, (string[]?)null, (string[]?)null);
		}
		if (s.HasPath(node, "H") && s.HasPath(node, "S") && s.HasPath(node, "V"))
		{
			ToColor().ToHSV(out var hue, out var sat, out var val);
			s.WriteToPath(node, "H", hue, WriteFlags.None, null, member);
			s.WriteToPath(node, "S", sat, WriteFlags.None, null, member);
			s.WriteToPath(node, "V", val, WriteFlags.None, null, member);
		}
		else
		{
			if (s.HasPath(node, "R"))
			{
				s.WriteToPath(node, "R", R, WriteFlags.None, null, member);
			}
			else
			{
				s.WriteToPath(node, "Rf", (float)(int)R / 255f, WriteFlags.None, null, member);
			}
			if (s.HasPath(node, "G"))
			{
				s.WriteToPath(node, "G", G, WriteFlags.None, null, member);
			}
			else
			{
				s.WriteToPath(node, "Gf", (float)(int)G / 255f, WriteFlags.None, null, member);
			}
			if (s.HasPath(node, "B"))
			{
				s.WriteToPath(node, "B", B, WriteFlags.None, null, member);
			}
			else
			{
				s.WriteToPath(node, "Bf", (float)(int)B / 255f, WriteFlags.None, null, member);
			}
		}
		if (s.HasPath(node, "A"))
		{
			s.WriteToPath(node, "A", A, WriteFlags.None, null, member);
		}
		else
		{
			s.WriteToPath(node, "Af", (float)(int)A / 255f, WriteFlags.None, null, member);
		}
	}

	/// <summary>
	/// Writes this object to the specified BinaryWriter.
	/// </summary>
	readonly void IBaseSerializable<BinarySerializer, BinaryWriter>.WriteTo(BinarySerializer s, BinaryWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(R);
		writer.Write(G);
		writer.Write(B);
		writer.Write(A);
	}

	/// <summary>
	/// Writes this object to the specified ObjectBits node.
	/// </summary>
	readonly void IBaseSerializable<ObjectBitsSerializer, OBNode>.WriteTo(ObjectBitsSerializer s, OBNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryWriter writer = node.GetDataWriter();
		writer.Write(R);
		writer.Write(G);
		writer.Write(B);
		writer.Write(A);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (source is OTFieldNode f)
		{
			string name = f.Value;
			if (!NamedColors.TryGetValue(name, out this))
			{
				throw new DeserializeException($"Unrecognized color name '{name}' in node at path {source.PathAndPosWithFile}.");
			}
			return;
		}
		if (source is OTListNode l)
		{
			if (l.Count == 3 || l.Count == 4)
			{
				R = s.ReadFromPath<byte>(l, "0", ReadFlags.None, null, member);
				G = s.ReadFromPath<byte>(l, "1", ReadFlags.None, null, member);
				B = s.ReadFromPath<byte>(l, "2", ReadFlags.None, null, member);
				A = ((l.Count >= 4) ? s.ReadFromPath<byte>(l, "3", ReadFlags.None, null, member) : byte.MaxValue);
				return;
			}
			throw new DeserializeException("Unable to read an IntColor from node at path " + source.PathAndPosWithFile + ".");
		}
		if (source is OTGroupNode g)
		{
			if (s.TryReadFromPath<float>(g, "H", out var hue, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "S", out var sat, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "V", out var val, ReadFlags.None, null, member))
			{
				IntColor c = Color.FromHSV(hue, sat, val).ToIntColor();
				R = c.R;
				G = c.G;
				B = c.B;
			}
			else
			{
				if (!s.TryReadFromPath<byte>(g, "R", out R, ReadFlags.None, null, member))
				{
					if (!s.TryReadFromPath<float>(g, "Rf", out var red, ReadFlags.None, null, member))
					{
						throw new DeserializeException("Unable to read a IntColor from node at path " + source.PathAndPosWithFile + ".");
					}
					R = (byte)(red * 255f);
				}
				if (!s.TryReadFromPath<byte>(g, "G", out G, ReadFlags.None, null, member))
				{
					if (!s.TryReadFromPath<float>(g, "Gf", out var green, ReadFlags.None, null, member))
					{
						throw new DeserializeException("Unable to read a IntColor from node at path " + source.PathAndPosWithFile + ".");
					}
					G = (byte)(green * 255f);
				}
				if (!s.TryReadFromPath<byte>(g, "B", out B, ReadFlags.None, null, member))
				{
					if (!s.TryReadFromPath<float>(g, "Bf", out var blue, ReadFlags.None, null, member))
					{
						throw new DeserializeException("Unable to read a IntColor from node at path " + source.PathAndPosWithFile + ".");
					}
					B = (byte)(blue * 255f);
				}
			}
			if (!s.TryReadFromPath<byte>(g, "A", out A, ReadFlags.None, null, member))
			{
				if (s.TryReadFromPath<float>(g, "Af", out var alpha, ReadFlags.None, null, member))
				{
					A = (byte)(alpha * 255f);
				}
				else
				{
					A = byte.MaxValue;
				}
			}
			return;
		}
		throw new DeserializeException("Unable to read a IntColor from node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		R = source.ReadByte();
		G = source.ReadByte();
		B = source.ReadByte();
		A = source.ReadByte();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		R = reader.ReadByte();
		G = reader.ReadByte();
		B = reader.ReadByte();
		A = reader.ReadByte();
	}

	/// <summary>
	/// Returns an IntColor where each component is the minimum of the corresponding components in the specified colors.
	/// </summary>
	public static IntColor Min(IntColor a, IntColor b)
	{
		return new IntColor(Mathx.Min(a.R, b.R), Mathx.Min(a.G, b.G), Mathx.Min(a.B, b.B), Mathx.Min(a.A, b.A));
	}

	/// <summary>
	/// Returns an IntColor where each component is the maximum of the corresponding components in the specified colors.
	/// </summary>
	public static IntColor Max(IntColor a, IntColor b)
	{
		return new IntColor(Mathx.Max(a.R, b.R), Mathx.Max(a.G, b.G), Mathx.Max(a.B, b.B), Mathx.Max(a.A, b.A));
	}

	/// <summary>
	/// Returns a new IntColor parsed from the specified HTML-style hexadecimal color string.
	/// </summary>
	public static IntColor FromHex(string hex)
	{
		if (hex == null)
		{
			throw new ArgumentNullException("hex");
		}
		if (hex.Length != 6 && hex.Length != 8)
		{
			throw new ArgumentException("Length of hex string must be either 6 or 8 depending on whether it includes an alpha channel.", "hex");
		}
		byte r = byte.Parse(hex.Substring(0, 2), NumberStyles.HexNumber);
		byte g = byte.Parse(hex.Substring(2, 2), NumberStyles.HexNumber);
		byte b = byte.Parse(hex.Substring(4, 2), NumberStyles.HexNumber);
		byte a = ((hex.Length == 8) ? byte.Parse(hex.Substring(6, 2), NumberStyles.HexNumber) : byte.MaxValue);
		return new IntColor(r, g, b, a);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor Lerp(IntColor from, IntColor to, double t)
	{
		t = Mathx.Min(Mathx.Max(t, 0.0), 1.0);
		return new IntColor((byte)(from.R + (int)((double)(to.R - from.R) * t)), (byte)(from.G + (int)((double)(to.G - from.G) * t)), (byte)(from.B + (int)((double)(to.B - from.B) * t)), (byte)(from.A + (int)((double)(to.A - from.A) * t)));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static IntColor EaseIn(IntColor from, IntColor to, double t)
	{
		return new IntColor(Mathx.EaseIn(from.R, to.R, t), Mathx.EaseIn(from.G, to.G, t), Mathx.EaseIn(from.B, to.B, t), Mathx.EaseIn(from.A, to.A, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static IntColor EaseOut(IntColor from, IntColor to, double t)
	{
		return new IntColor(Mathx.EaseOut(from.R, to.R, t), Mathx.EaseOut(from.G, to.G, t), Mathx.EaseOut(from.B, to.B, t), Mathx.EaseOut(from.A, to.A, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static IntColor EaseInOut(IntColor from, IntColor to, double t)
	{
		return new IntColor(Mathx.EaseInOut(from.R, to.R, t), Mathx.EaseInOut(from.G, to.G, t), Mathx.EaseInOut(from.B, to.B, t), Mathx.EaseInOut(from.A, to.A, t));
	}

	/// <summary>
	/// Implicitly converts an IntColor to a Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(IntColor ic)
	{
		return new Color(ic);
	}

	/// <summary>
	/// Explicitly converts a Color to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntColor(Color c)
	{
		return new IntColor(in c);
	}

	/// <summary>
	/// Implicitly converts an IntColor to a System.Drawing.Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Drawing.Color(IntColor ic)
	{
		return System.Drawing.Color.FromArgb(ic.A, ic.R, ic.G, ic.B);
	}

	/// <summary>
	/// Implicitly converts a System.Drawing.Color to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntColor(System.Drawing.Color c)
	{
		return new IntColor(c.R, c.G, c.B, c.A);
	}

	/// <summary>
	/// Returns whether the specified IntColors are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(IntColor c1, IntColor c2)
	{
		if (c1.R == c2.R && c1.B == c2.B && c1.G == c2.G)
		{
			return c1.A == c2.A;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified IntColors are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(IntColor c1, IntColor c2)
	{
		if (c1.R == c2.R && c1.B == c2.B && c1.G == c2.G)
		{
			return c1.A != c2.A;
		}
		return true;
	}

	/// <summary>
	/// Returns the component-wise addition of the specified IntColors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator +(IntColor c1, IntColor c2)
	{
		return new IntColor((byte)(c1.R + c2.R), (byte)(c1.G + c2.G), (byte)(c1.B + c2.B), (byte)(c1.A + c2.A));
	}

	/// <summary>
	/// Adds the specified IntColor to this IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(IntColor c)
	{
		R += c.R;
		G += c.G;
		B += c.B;
		A += c.A;
	}

	/// <summary>
	/// Returns the component-wise subtraction of c2 from c1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator -(IntColor c1, IntColor c2)
	{
		return new IntColor((byte)(c1.R - c2.R), (byte)(c1.G - c2.G), (byte)(c1.B - c2.B), (byte)(c1.A - c2.A));
	}

	/// <summary>
	/// Subtracts the specified IntColor from this IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(IntColor c)
	{
		R -= c.R;
		G -= c.G;
		B -= c.B;
		A -= c.A;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntColors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator *(IntColor c1, IntColor c2)
	{
		return new IntColor((byte)(c1.R * c2.R), (byte)(c1.G * c2.G), (byte)(c1.B * c2.B), (byte)(c1.A * c2.A));
	}

	/// <summary>
	/// Multiplies this IntColor by the specified IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(IntColor c)
	{
		R *= c.R;
		G *= c.G;
		B *= c.B;
		A *= c.A;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator IntColor by the denominator Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator /(IntColor numerator, IntColor denominator)
	{
		return new IntColor((byte)(numerator.R / denominator.R), (byte)(numerator.G / denominator.G), (byte)(numerator.B / denominator.B), (byte)(numerator.A / denominator.A));
	}

	/// <summary>
	/// Divides this IntColor by the specified IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(IntColor c)
	{
		R /= c.R;
		G /= c.G;
		B /= c.B;
		A /= c.A;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator IntColor by the denominator Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator %(IntColor numerator, IntColor denominator)
	{
		return new IntColor((byte)(numerator.R % denominator.R), (byte)(numerator.G % denominator.G), (byte)(numerator.B % denominator.B), (byte)(numerator.A % denominator.A));
	}

	/// <summary>
	/// Modulates this IntColor by the specified IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(IntColor c)
	{
		R %= c.R;
		G %= c.G;
		B %= c.B;
		A %= c.A;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntColor by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator *(IntColor c, byte factor)
	{
		return new IntColor((byte)(c.R * factor), (byte)(c.G * factor), (byte)(c.B * factor), (byte)(c.A * factor));
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified IntColor by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator *(byte factor, IntColor c)
	{
		return new IntColor((byte)(factor * c.R), (byte)(factor * c.G), (byte)(factor * c.B), (byte)(factor * c.A));
	}

	/// <summary>
	/// Multiplies this IntColor by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(byte f)
	{
		R *= f;
		G *= f;
		B *= f;
		A *= f;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator IntColor by the denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator /(IntColor numerator, byte denominator)
	{
		return new IntColor((byte)(numerator.R / denominator), (byte)(numerator.G / denominator), (byte)(numerator.B / denominator), (byte)(numerator.A / denominator));
	}

	/// <summary>
	/// Returns the component-wise division of the numerator by the denominator IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator /(byte numerator, IntColor denominator)
	{
		return new IntColor((byte)(numerator / denominator.R), (byte)(numerator / denominator.G), (byte)(numerator / denominator.B), (byte)(numerator / denominator.A));
	}

	/// <summary>
	/// Divides this IntColor by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(byte f)
	{
		R /= f;
		G /= f;
		B /= f;
		A /= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator IntColor by the denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator %(IntColor numerator, byte denominator)
	{
		return new IntColor((byte)(numerator.R % denominator), (byte)(numerator.G % denominator), (byte)(numerator.B % denominator), (byte)(numerator.A % denominator));
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator by the denominator IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static IntColor operator %(byte numerator, IntColor denominator)
	{
		return new IntColor((byte)(numerator % denominator.R), (byte)(numerator % denominator.G), (byte)(numerator % denominator.B), (byte)(numerator % denominator.A));
	}

	/// <summary>
	/// Modulates this IntColor by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(byte f)
	{
		R %= f;
		G %= f;
		B %= f;
		A %= f;
	}

	/// <summary>
	/// Implicitly converts an IntColor to a 4-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (byte R, byte G, byte B, byte A)(IntColor c)
	{
		return (R: c.R, G: c.G, B: c.B, A: c.A);
	}

	/// <summary>
	/// Explicitly converts an IntColor to a 3-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator (byte R, byte G, byte B)(IntColor c)
	{
		return (R: c.R, G: c.G, B: c.B);
	}

	/// <summary>
	/// Implicitly converts a 4-tuple to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntColor((byte R, byte G, byte B, byte A) tuple)
	{
		return new IntColor(tuple.R, tuple.G, tuple.B, tuple.A);
	}

	/// <summary>
	/// Implicitly converts a 3-tuple to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntColor((byte R, byte G, byte B) tuple)
	{
		return new IntColor(tuple.R, tuple.G, tuple.B);
	}

	/// <summary>
	/// Implicitly converts an IntColor to a TVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector4<byte>(IntColor c)
	{
		return new TVector4<byte>(c.R, c.G, c.B, c.A);
	}

	/// <summary>
	/// Explicitly converts an IntColor to a TVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator TVector3<byte>(IntColor c)
	{
		return new TVector3<byte>(c.R, c.G, c.B);
	}

	/// <summary>
	/// Implicitly converts a TVector4 to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntColor(TVector4<byte> v)
	{
		return new IntColor(v.X, v.Y, v.Z, v.W);
	}

	/// <summary>
	/// Implicitly converts a TVector3 to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator IntColor(TVector3<byte> v)
	{
		return new IntColor(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Explicitly converts an IntColor to its 32-bit int equivalent.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator int(IntColor c)
	{
		return c.IntValue;
	}

	/// <summary>
	/// Explicitly converts a 32-bit integer to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator IntColor(int intValue)
	{
		return new IntColor(intValue);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	readonly EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Inline;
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
		QuickVar<bool> useSliders = gui.GetVariable<bool>(curPath + ".useSliders");
		QuickVar<bool> useHsva = gui.GetVariable<bool>(curPath + ".useHsva");
		ContextMenuRef contextMenu;
		bool open;
		using (gui.ContextMenu(out contextMenu, out open))
		{
			if (open)
			{
				bool wasUseSliders = useSliders;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Text", !wasUseSliders) & wasUseSliders)
				{
					useSliders.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "Sliders", wasUseSliders) && !wasUseSliders)
				{
					useSliders.Value = true;
				}
				gui.MenuSeparator();
				bool wasUseHsva = useHsva;
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "RGBA", !wasUseHsva) & wasUseHsva)
				{
					useHsva.Value = false;
				}
				if (gui.MenuToggleItem(ToggleButton.Style.Radio, "HSVA", wasUseHsva) && !wasUseHsva)
				{
					useHsva.Value = true;
				}
			}
		}
		using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, EditorHelpers.ReadOnly(flags), contextMenu, EditorHelpers.ContextMenuTooltip))
		{
			gui.Image(new Sprite((Texture?)null, (Color)this, Halfling.Geometry.Vector2.Zero, Rect.Zero), QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.Width(20f));
			if ((bool)useHsva)
			{
				ToColor().ToHSV(out var h, out var s, out var v);
				if ((bool)useSliders)
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("H:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.HorizontalScrollBar(ref h, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(360f), QuickWidgetModifiers.IncrementAmount(10f), QuickWidgetModifiers.PageSize(10f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.00"));
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("S:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.HorizontalScrollBar(ref s, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(1f), QuickWidgetModifiers.IncrementAmount(0.1f), QuickWidgetModifiers.PageSize(0.1f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.00"));
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("V:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.HorizontalScrollBar(ref v, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(1f), QuickWidgetModifiers.IncrementAmount(0.1f), QuickWidgetModifiers.PageSize(0.1f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.00"));
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("A:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						A = (byte)gui.HorizontalScrollBar((int)A, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(255f), QuickWidgetModifiers.ScrollInterval(1f), QuickWidgetModifiers.ShowValueText);
					}
				}
				else
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("H:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.SingleEditField(ref h);
						}
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("S:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.SingleEditField(ref s);
						}
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("V:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.SingleEditField(ref v);
						}
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("A:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.ByteEditField(ref A);
						}
					}
				}
				Color c = Color.FromHSV(h, s, v);
				R = (byte)Mathx.Round(c.R * 255f);
				G = (byte)Mathx.Round(c.G * 255f);
				B = (byte)Mathx.Round(c.B * 255f);
			}
			else if ((bool)useSliders)
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
					R = (byte)gui.HorizontalScrollBar((int)R, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(255f), QuickWidgetModifiers.ScrollInterval(1f), QuickWidgetModifiers.ShowValueText);
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					gui.Label("G:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
					G = (byte)gui.HorizontalScrollBar((int)G, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(255f), QuickWidgetModifiers.ScrollInterval(1f), QuickWidgetModifiers.ShowValueText);
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					gui.Label("B:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
					B = (byte)gui.HorizontalScrollBar((int)B, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(255f), QuickWidgetModifiers.ScrollInterval(1f), QuickWidgetModifiers.ShowValueText);
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					gui.Label("A:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
					A = (byte)gui.HorizontalScrollBar((int)A, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(255f), QuickWidgetModifiers.ScrollInterval(1f), QuickWidgetModifiers.ShowValueText);
				}
			}
			else
			{
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.ByteEditField(ref R);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("G:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.ByteEditField(ref G);
					}
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("B:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.ByteEditField(ref B);
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("A:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.ByteEditField(ref A);
					}
				}
			}
		}
		return this;
	}
}
