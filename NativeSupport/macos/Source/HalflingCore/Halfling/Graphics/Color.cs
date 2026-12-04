using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Halfling.Collections;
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
/// Stores a color as four single-precision floats in RGBA order.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[GenerateSwizzles(new string[] { "R", "G", "B", "A" }, "Halfling.Geometry.Vector2", new string[] { "X", "Y" })]
[GenerateSwizzles(new string[] { "R", "G", "B", "A" }, "Halfling.Geometry.Vector3", new string[] { "X", "Y", "Z" })]
[GenerateSwizzles(new string[] { "R", "G", "B", "A" }, "Color", new string[] { "R", "G", "B", "A" })]
public struct Color : IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IBinarySerializable, IBaseSerializable<BinarySerializer, BinaryWriter>, IObjectBitsSerializable, IBaseSerializable<ObjectBitsSerializer, OBNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>, IBinaryContentDeserializable, IBaseContentDeserializable<BinarySerializer, BinaryReader>, IObjectBitsContentDeserializable, IBaseContentDeserializable<ObjectBitsSerializer, OBNode>, IEquatable<Color>, IEquatable<IntColor>, IEquatable<Halfling.Geometry.Vector4>, IEquatable<Halfling.Geometry.Vector3>, IComparable, IComparable<Color>, IComparable<IntColor>, IComparable<Halfling.Geometry.Vector4>, IComparable<Halfling.Geometry.Vector3>, IEditable, IFormattable, IEqualityOperators<Color, Color, bool>, IAdditionOperators<Color, Color, Color>, ISubtractionOperators<Color, Color, Color>, IUnaryNegationOperators<Color, Color>, IMultiplyOperators<Color, Color, Color>, IDivisionOperators<Color, Color, Color>, IModulusOperators<Color, Color, Color>, IAdditiveIdentity<Color, Color>, IMultiplicativeIdentity<Color, Color>
{
	public static readonly Color Zero;

	public static readonly Color Black;

	public static readonly Color Red;

	public static readonly Color Green;

	public static readonly Color Blue;

	public static readonly Color Yellow;

	public static readonly Color Orange;

	public static readonly Color Magenta;

	public static readonly Color Cyan;

	public static readonly Color White;

	public static readonly Color Gray;

	public static readonly Color TransparentWhite;

	/// <summary>
	/// A collection of string names mapped to color values.
	/// Adding new names to this collection will allow colors to be serialized and deserialized using those names.
	/// </summary>
	public static readonly Dictionary<string, Color> NamedColors;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float R;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float G;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float B;

	[Serialize(InheritMember = true)]
	[PortableHash]
	public float A;

	static Color IAdditiveIdentity<Color, Color>.AdditiveIdentity => Zero;

	static Color IMultiplicativeIdentity<Color, Color>.MultiplicativeIdentity => White;

	/// <summary>
	/// Gets a Halfling.Geometry.Vector2 corresponding to the (R, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector2 RR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector2(R, R);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (R, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 RG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			G = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (R, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 RB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			B = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (R, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 RA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			A = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (G, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 GR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			R = value.Y;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector2 corresponding to the (G, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector2 GG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector2(G, G);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (G, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 GB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			B = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (G, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 GA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			A = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (B, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 BR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			R = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (B, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 BG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			G = value.Y;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector2 corresponding to the (B, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector2 BB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector2(B, B);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (B, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 BA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			A = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (A, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 AR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			R = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (A, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 AG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			G = value.Y;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector2 corresponding to the (A, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector2 AB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector2(A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			B = value.Y;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector2 corresponding to the (A, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector2 AA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector2(A, A);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, R, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, R, R);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, R, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, R, G);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, R, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, R, B);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, R, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, R, A);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, G, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, G, R);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, G, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (R, G, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 RGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(R, G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			G = value.Y;
			B = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (R, G, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 RGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(R, G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			G = value.Y;
			A = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, B, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, B, R);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (R, B, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 RBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(R, B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			B = value.Y;
			G = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, B, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (R, B, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 RBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(R, B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			B = value.Y;
			A = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, A, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, A, R);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (R, A, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 RAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(R, A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			A = value.Y;
			G = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (R, A, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 RAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(R, A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			R = value.X;
			A = value.Y;
			B = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (R, A, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 RAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(R, A, A);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, R, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, R, R);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, R, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, R, G);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (G, R, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 GRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(G, R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			R = value.Y;
			B = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (G, R, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 GRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(G, R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			R = value.Y;
			A = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, G, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, G, R);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, G, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, G, G);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, G, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, G, B);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, G, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (G, B, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 GBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(G, B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			B = value.Y;
			R = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, B, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, B, G);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, B, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (G, B, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 GBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(G, B, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			B = value.Y;
			A = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (G, A, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 GAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(G, A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			A = value.Y;
			R = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, A, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, A, G);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (G, A, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 GAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(G, A, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			G = value.X;
			A = value.Y;
			B = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (G, A, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 GAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(G, A, A);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, R, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (B, R, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 BRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(B, R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			R = value.Y;
			G = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, R, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, R, B);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (B, R, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 BRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(B, R, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			R = value.Y;
			A = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (B, G, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 BGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(B, G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			G = value.Y;
			R = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, G, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, G, G);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, G, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, G, B);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (B, G, A) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 BGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(B, G, A);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			G = value.Y;
			A = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, B, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, B, R);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, B, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, B, G);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, B, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, B, B);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, B, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, B, A);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (B, A, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 BAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(B, A, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			A = value.Y;
			R = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (B, A, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 BAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(B, A, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			B = value.X;
			A = value.Y;
			G = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, A, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, A, B);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (B, A, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 BAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(B, A, A);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, R, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 ARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (A, R, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 ARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(A, R, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			R = value.Y;
			G = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (A, R, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 ARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(A, R, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			R = value.Y;
			B = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, R, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 ARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, R, A);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (A, G, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 AGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(A, G, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			G = value.Y;
			R = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, G, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 AGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (A, G, B) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 AGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(A, G, B);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			G = value.Y;
			B = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, G, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 AGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (A, B, R) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 ABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(A, B, R);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			B = value.Y;
			R = value.Z;
		}
	}

	/// <summary>
	/// Gets or sets a Halfling.Geometry.Vector3 corresponding to the (A, B, G) components of this Color.
	/// </summary>
	public Halfling.Geometry.Vector3 ABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Halfling.Geometry.Vector3(A, B, G);
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		set
		{
			A = value.X;
			B = value.Y;
			G = value.Z;
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, B, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 ABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, B, B);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, B, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 ABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, B, A);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, A, R) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 AAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, A, R);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, A, G) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 AAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, A, G);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, A, B) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 AAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, A, B);
		}
	}

	/// <summary>
	/// Gets a Halfling.Geometry.Vector3 corresponding to the (A, A, A) components of this Color.
	/// </summary>
	public readonly Halfling.Geometry.Vector3 AAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Halfling.Geometry.Vector3(A, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, R, R) components of this Color.
	/// </summary>
	public readonly Color RRRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, R, G) components of this Color.
	/// </summary>
	public readonly Color RRRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, R, B) components of this Color.
	/// </summary>
	public readonly Color RRRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, R, A) components of this Color.
	/// </summary>
	public readonly Color RRRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, G, R) components of this Color.
	/// </summary>
	public readonly Color RRGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, G, G) components of this Color.
	/// </summary>
	public readonly Color RRGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, G, B) components of this Color.
	/// </summary>
	public readonly Color RRGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, G, A) components of this Color.
	/// </summary>
	public readonly Color RRGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, B, R) components of this Color.
	/// </summary>
	public readonly Color RRBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, B, G) components of this Color.
	/// </summary>
	public readonly Color RRBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, B, B) components of this Color.
	/// </summary>
	public readonly Color RRBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, B, A) components of this Color.
	/// </summary>
	public readonly Color RRBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, A, R) components of this Color.
	/// </summary>
	public readonly Color RRAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, A, G) components of this Color.
	/// </summary>
	public readonly Color RRAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, A, B) components of this Color.
	/// </summary>
	public readonly Color RRAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, R, A, A) components of this Color.
	/// </summary>
	public readonly Color RRAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, R, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, R, R) components of this Color.
	/// </summary>
	public readonly Color RGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, R, G) components of this Color.
	/// </summary>
	public readonly Color RGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, R, B) components of this Color.
	/// </summary>
	public readonly Color RGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, R, A) components of this Color.
	/// </summary>
	public readonly Color RGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, G, R) components of this Color.
	/// </summary>
	public readonly Color RGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, G, G) components of this Color.
	/// </summary>
	public readonly Color RGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, G, B) components of this Color.
	/// </summary>
	public readonly Color RGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, G, A) components of this Color.
	/// </summary>
	public readonly Color RGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, B, R) components of this Color.
	/// </summary>
	public readonly Color RGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, B, G) components of this Color.
	/// </summary>
	public readonly Color RGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, B, B) components of this Color.
	/// </summary>
	public readonly Color RGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (R, G, B, A) components of this Color.
	/// </summary>
	public Color RGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(R, G, B, A);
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
	/// Gets a Color corresponding to the (R, G, A, R) components of this Color.
	/// </summary>
	public readonly Color RGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, G, A, G) components of this Color.
	/// </summary>
	public readonly Color RGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, A, G);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (R, G, A, B) components of this Color.
	/// </summary>
	public Color RGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(R, G, A, B);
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
	/// Gets a Color corresponding to the (R, G, A, A) components of this Color.
	/// </summary>
	public readonly Color RGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, G, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, R, R) components of this Color.
	/// </summary>
	public readonly Color RBRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, R, G) components of this Color.
	/// </summary>
	public readonly Color RBRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, R, B) components of this Color.
	/// </summary>
	public readonly Color RBRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, R, A) components of this Color.
	/// </summary>
	public readonly Color RBRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, G, R) components of this Color.
	/// </summary>
	public readonly Color RBGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, G, G) components of this Color.
	/// </summary>
	public readonly Color RBGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, G, B) components of this Color.
	/// </summary>
	public readonly Color RBGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, G, B);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (R, B, G, A) components of this Color.
	/// </summary>
	public Color RBGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(R, B, G, A);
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
	/// Gets a Color corresponding to the (R, B, B, R) components of this Color.
	/// </summary>
	public readonly Color RBBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, B, G) components of this Color.
	/// </summary>
	public readonly Color RBBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, B, B) components of this Color.
	/// </summary>
	public readonly Color RBBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, B, A) components of this Color.
	/// </summary>
	public readonly Color RBBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, A, R) components of this Color.
	/// </summary>
	public readonly Color RBAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, A, R);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (R, B, A, G) components of this Color.
	/// </summary>
	public Color RBAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(R, B, A, G);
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
	/// Gets a Color corresponding to the (R, B, A, B) components of this Color.
	/// </summary>
	public readonly Color RBAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, B, A, A) components of this Color.
	/// </summary>
	public readonly Color RBAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, B, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, R, R) components of this Color.
	/// </summary>
	public readonly Color RARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, R, G) components of this Color.
	/// </summary>
	public readonly Color RARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, R, B) components of this Color.
	/// </summary>
	public readonly Color RARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, R, A) components of this Color.
	/// </summary>
	public readonly Color RARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, G, R) components of this Color.
	/// </summary>
	public readonly Color RAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, G, G) components of this Color.
	/// </summary>
	public readonly Color RAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (R, A, G, B) components of this Color.
	/// </summary>
	public Color RAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(R, A, G, B);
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
	/// Gets a Color corresponding to the (R, A, G, A) components of this Color.
	/// </summary>
	public readonly Color RAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, B, R) components of this Color.
	/// </summary>
	public readonly Color RABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, B, R);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (R, A, B, G) components of this Color.
	/// </summary>
	public Color RABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(R, A, B, G);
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
	/// Gets a Color corresponding to the (R, A, B, B) components of this Color.
	/// </summary>
	public readonly Color RABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, B, A) components of this Color.
	/// </summary>
	public readonly Color RABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, A, R) components of this Color.
	/// </summary>
	public readonly Color RAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, A, G) components of this Color.
	/// </summary>
	public readonly Color RAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, A, B) components of this Color.
	/// </summary>
	public readonly Color RAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (R, A, A, A) components of this Color.
	/// </summary>
	public readonly Color RAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(R, A, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, R, R) components of this Color.
	/// </summary>
	public readonly Color GRRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, R, G) components of this Color.
	/// </summary>
	public readonly Color GRRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, R, B) components of this Color.
	/// </summary>
	public readonly Color GRRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, R, A) components of this Color.
	/// </summary>
	public readonly Color GRRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, G, R) components of this Color.
	/// </summary>
	public readonly Color GRGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, G, G) components of this Color.
	/// </summary>
	public readonly Color GRGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, G, B) components of this Color.
	/// </summary>
	public readonly Color GRGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, G, A) components of this Color.
	/// </summary>
	public readonly Color GRGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, B, R) components of this Color.
	/// </summary>
	public readonly Color GRBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, B, G) components of this Color.
	/// </summary>
	public readonly Color GRBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, B, B) components of this Color.
	/// </summary>
	public readonly Color GRBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, B, B);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (G, R, B, A) components of this Color.
	/// </summary>
	public Color GRBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(G, R, B, A);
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
	/// Gets a Color corresponding to the (G, R, A, R) components of this Color.
	/// </summary>
	public readonly Color GRAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, R, A, G) components of this Color.
	/// </summary>
	public readonly Color GRAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, A, G);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (G, R, A, B) components of this Color.
	/// </summary>
	public Color GRAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(G, R, A, B);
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
	/// Gets a Color corresponding to the (G, R, A, A) components of this Color.
	/// </summary>
	public readonly Color GRAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, R, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, R, R) components of this Color.
	/// </summary>
	public readonly Color GGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, R, G) components of this Color.
	/// </summary>
	public readonly Color GGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, R, B) components of this Color.
	/// </summary>
	public readonly Color GGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, R, A) components of this Color.
	/// </summary>
	public readonly Color GGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, G, R) components of this Color.
	/// </summary>
	public readonly Color GGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, G, G) components of this Color.
	/// </summary>
	public readonly Color GGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, G, B) components of this Color.
	/// </summary>
	public readonly Color GGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, G, A) components of this Color.
	/// </summary>
	public readonly Color GGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, B, R) components of this Color.
	/// </summary>
	public readonly Color GGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, B, G) components of this Color.
	/// </summary>
	public readonly Color GGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, B, B) components of this Color.
	/// </summary>
	public readonly Color GGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, B, A) components of this Color.
	/// </summary>
	public readonly Color GGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, A, R) components of this Color.
	/// </summary>
	public readonly Color GGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, A, G) components of this Color.
	/// </summary>
	public readonly Color GGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, A, B) components of this Color.
	/// </summary>
	public readonly Color GGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, G, A, A) components of this Color.
	/// </summary>
	public readonly Color GGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, G, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, R, R) components of this Color.
	/// </summary>
	public readonly Color GBRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, R, G) components of this Color.
	/// </summary>
	public readonly Color GBRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, R, B) components of this Color.
	/// </summary>
	public readonly Color GBRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, R, B);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (G, B, R, A) components of this Color.
	/// </summary>
	public Color GBRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(G, B, R, A);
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
	/// Gets a Color corresponding to the (G, B, G, R) components of this Color.
	/// </summary>
	public readonly Color GBGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, G, G) components of this Color.
	/// </summary>
	public readonly Color GBGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, G, B) components of this Color.
	/// </summary>
	public readonly Color GBGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, G, A) components of this Color.
	/// </summary>
	public readonly Color GBGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, B, R) components of this Color.
	/// </summary>
	public readonly Color GBBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, B, G) components of this Color.
	/// </summary>
	public readonly Color GBBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, B, B) components of this Color.
	/// </summary>
	public readonly Color GBBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, B, A) components of this Color.
	/// </summary>
	public readonly Color GBBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, B, A);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (G, B, A, R) components of this Color.
	/// </summary>
	public Color GBAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(G, B, A, R);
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
	/// Gets a Color corresponding to the (G, B, A, G) components of this Color.
	/// </summary>
	public readonly Color GBAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, A, B) components of this Color.
	/// </summary>
	public readonly Color GBAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, B, A, A) components of this Color.
	/// </summary>
	public readonly Color GBAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, B, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, R, R) components of this Color.
	/// </summary>
	public readonly Color GARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, R, G) components of this Color.
	/// </summary>
	public readonly Color GARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, R, G);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (G, A, R, B) components of this Color.
	/// </summary>
	public Color GARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(G, A, R, B);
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
	/// Gets a Color corresponding to the (G, A, R, A) components of this Color.
	/// </summary>
	public readonly Color GARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, G, R) components of this Color.
	/// </summary>
	public readonly Color GAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, G, G) components of this Color.
	/// </summary>
	public readonly Color GAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, G, B) components of this Color.
	/// </summary>
	public readonly Color GAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, G, A) components of this Color.
	/// </summary>
	public readonly Color GAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (G, A, B, R) components of this Color.
	/// </summary>
	public Color GABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(G, A, B, R);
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
	/// Gets a Color corresponding to the (G, A, B, G) components of this Color.
	/// </summary>
	public readonly Color GABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, B, B) components of this Color.
	/// </summary>
	public readonly Color GABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, B, A) components of this Color.
	/// </summary>
	public readonly Color GABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, A, R) components of this Color.
	/// </summary>
	public readonly Color GAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, A, G) components of this Color.
	/// </summary>
	public readonly Color GAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, A, B) components of this Color.
	/// </summary>
	public readonly Color GAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (G, A, A, A) components of this Color.
	/// </summary>
	public readonly Color GAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(G, A, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, R, R) components of this Color.
	/// </summary>
	public readonly Color BRRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, R, G) components of this Color.
	/// </summary>
	public readonly Color BRRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, R, B) components of this Color.
	/// </summary>
	public readonly Color BRRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, R, A) components of this Color.
	/// </summary>
	public readonly Color BRRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, G, R) components of this Color.
	/// </summary>
	public readonly Color BRGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, G, G) components of this Color.
	/// </summary>
	public readonly Color BRGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, G, B) components of this Color.
	/// </summary>
	public readonly Color BRGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, G, B);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (B, R, G, A) components of this Color.
	/// </summary>
	public Color BRGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(B, R, G, A);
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
	/// Gets a Color corresponding to the (B, R, B, R) components of this Color.
	/// </summary>
	public readonly Color BRBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, B, G) components of this Color.
	/// </summary>
	public readonly Color BRBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, B, B) components of this Color.
	/// </summary>
	public readonly Color BRBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, B, A) components of this Color.
	/// </summary>
	public readonly Color BRBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, A, R) components of this Color.
	/// </summary>
	public readonly Color BRAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, A, R);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (B, R, A, G) components of this Color.
	/// </summary>
	public Color BRAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(B, R, A, G);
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
	/// Gets a Color corresponding to the (B, R, A, B) components of this Color.
	/// </summary>
	public readonly Color BRAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, R, A, A) components of this Color.
	/// </summary>
	public readonly Color BRAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, R, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, R, R) components of this Color.
	/// </summary>
	public readonly Color BGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, R, G) components of this Color.
	/// </summary>
	public readonly Color BGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, R, B) components of this Color.
	/// </summary>
	public readonly Color BGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, R, B);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (B, G, R, A) components of this Color.
	/// </summary>
	public Color BGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(B, G, R, A);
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
	/// Gets a Color corresponding to the (B, G, G, R) components of this Color.
	/// </summary>
	public readonly Color BGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, G, G) components of this Color.
	/// </summary>
	public readonly Color BGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, G, B) components of this Color.
	/// </summary>
	public readonly Color BGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, G, A) components of this Color.
	/// </summary>
	public readonly Color BGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, B, R) components of this Color.
	/// </summary>
	public readonly Color BGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, B, G) components of this Color.
	/// </summary>
	public readonly Color BGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, B, B) components of this Color.
	/// </summary>
	public readonly Color BGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, B, A) components of this Color.
	/// </summary>
	public readonly Color BGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, B, A);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (B, G, A, R) components of this Color.
	/// </summary>
	public Color BGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(B, G, A, R);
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
	/// Gets a Color corresponding to the (B, G, A, G) components of this Color.
	/// </summary>
	public readonly Color BGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, A, B) components of this Color.
	/// </summary>
	public readonly Color BGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, G, A, A) components of this Color.
	/// </summary>
	public readonly Color BGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, G, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, R, R) components of this Color.
	/// </summary>
	public readonly Color BBRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, R, G) components of this Color.
	/// </summary>
	public readonly Color BBRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, R, B) components of this Color.
	/// </summary>
	public readonly Color BBRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, R, A) components of this Color.
	/// </summary>
	public readonly Color BBRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, G, R) components of this Color.
	/// </summary>
	public readonly Color BBGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, G, G) components of this Color.
	/// </summary>
	public readonly Color BBGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, G, B) components of this Color.
	/// </summary>
	public readonly Color BBGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, G, A) components of this Color.
	/// </summary>
	public readonly Color BBGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, B, R) components of this Color.
	/// </summary>
	public readonly Color BBBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, B, G) components of this Color.
	/// </summary>
	public readonly Color BBBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, B, B) components of this Color.
	/// </summary>
	public readonly Color BBBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, B, A) components of this Color.
	/// </summary>
	public readonly Color BBBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, A, R) components of this Color.
	/// </summary>
	public readonly Color BBAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, A, G) components of this Color.
	/// </summary>
	public readonly Color BBAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, A, B) components of this Color.
	/// </summary>
	public readonly Color BBAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, B, A, A) components of this Color.
	/// </summary>
	public readonly Color BBAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, B, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, R, R) components of this Color.
	/// </summary>
	public readonly Color BARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (B, A, R, G) components of this Color.
	/// </summary>
	public Color BARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(B, A, R, G);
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
	/// Gets a Color corresponding to the (B, A, R, B) components of this Color.
	/// </summary>
	public readonly Color BARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, R, A) components of this Color.
	/// </summary>
	public readonly Color BARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, R, A);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (B, A, G, R) components of this Color.
	/// </summary>
	public Color BAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(B, A, G, R);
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
	/// Gets a Color corresponding to the (B, A, G, G) components of this Color.
	/// </summary>
	public readonly Color BAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, G, B) components of this Color.
	/// </summary>
	public readonly Color BAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, G, A) components of this Color.
	/// </summary>
	public readonly Color BAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, B, R) components of this Color.
	/// </summary>
	public readonly Color BABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, B, G) components of this Color.
	/// </summary>
	public readonly Color BABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, B, B) components of this Color.
	/// </summary>
	public readonly Color BABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, B, A) components of this Color.
	/// </summary>
	public readonly Color BABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, A, R) components of this Color.
	/// </summary>
	public readonly Color BAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, A, G) components of this Color.
	/// </summary>
	public readonly Color BAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, A, B) components of this Color.
	/// </summary>
	public readonly Color BAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (B, A, A, A) components of this Color.
	/// </summary>
	public readonly Color BAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(B, A, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, R, R) components of this Color.
	/// </summary>
	public readonly Color ARRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, R, G) components of this Color.
	/// </summary>
	public readonly Color ARRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, R, B) components of this Color.
	/// </summary>
	public readonly Color ARRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, R, A) components of this Color.
	/// </summary>
	public readonly Color ARRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, G, R) components of this Color.
	/// </summary>
	public readonly Color ARGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, G, G) components of this Color.
	/// </summary>
	public readonly Color ARGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, G, G);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (A, R, G, B) components of this Color.
	/// </summary>
	public Color ARGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(A, R, G, B);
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
	/// Gets a Color corresponding to the (A, R, G, A) components of this Color.
	/// </summary>
	public readonly Color ARGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, B, R) components of this Color.
	/// </summary>
	public readonly Color ARBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, B, R);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (A, R, B, G) components of this Color.
	/// </summary>
	public Color ARBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(A, R, B, G);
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
	/// Gets a Color corresponding to the (A, R, B, B) components of this Color.
	/// </summary>
	public readonly Color ARBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, B, A) components of this Color.
	/// </summary>
	public readonly Color ARBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, A, R) components of this Color.
	/// </summary>
	public readonly Color ARAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, A, G) components of this Color.
	/// </summary>
	public readonly Color ARAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, A, B) components of this Color.
	/// </summary>
	public readonly Color ARAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, R, A, A) components of this Color.
	/// </summary>
	public readonly Color ARAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, R, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, R, R) components of this Color.
	/// </summary>
	public readonly Color AGRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, R, G) components of this Color.
	/// </summary>
	public readonly Color AGRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, R, G);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (A, G, R, B) components of this Color.
	/// </summary>
	public Color AGRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(A, G, R, B);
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
	/// Gets a Color corresponding to the (A, G, R, A) components of this Color.
	/// </summary>
	public readonly Color AGRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, G, R) components of this Color.
	/// </summary>
	public readonly Color AGGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, G, G) components of this Color.
	/// </summary>
	public readonly Color AGGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, G, B) components of this Color.
	/// </summary>
	public readonly Color AGGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, G, A) components of this Color.
	/// </summary>
	public readonly Color AGGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, G, A);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (A, G, B, R) components of this Color.
	/// </summary>
	public Color AGBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(A, G, B, R);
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
	/// Gets a Color corresponding to the (A, G, B, G) components of this Color.
	/// </summary>
	public readonly Color AGBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, B, B) components of this Color.
	/// </summary>
	public readonly Color AGBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, B, A) components of this Color.
	/// </summary>
	public readonly Color AGBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, A, R) components of this Color.
	/// </summary>
	public readonly Color AGAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, A, G) components of this Color.
	/// </summary>
	public readonly Color AGAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, A, B) components of this Color.
	/// </summary>
	public readonly Color AGAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, G, A, A) components of this Color.
	/// </summary>
	public readonly Color AGAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, G, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, R, R) components of this Color.
	/// </summary>
	public readonly Color ABRR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, R, R);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (A, B, R, G) components of this Color.
	/// </summary>
	public Color ABRG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(A, B, R, G);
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
	/// Gets a Color corresponding to the (A, B, R, B) components of this Color.
	/// </summary>
	public readonly Color ABRB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, R, A) components of this Color.
	/// </summary>
	public readonly Color ABRA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, R, A);
		}
	}

	/// <summary>
	/// Gets or sets a Color corresponding to the (A, B, G, R) components of this Color.
	/// </summary>
	public Color ABGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		readonly get
		{
			return new Color(A, B, G, R);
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
	/// Gets a Color corresponding to the (A, B, G, G) components of this Color.
	/// </summary>
	public readonly Color ABGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, G, B) components of this Color.
	/// </summary>
	public readonly Color ABGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, G, A) components of this Color.
	/// </summary>
	public readonly Color ABGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, B, R) components of this Color.
	/// </summary>
	public readonly Color ABBR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, B, G) components of this Color.
	/// </summary>
	public readonly Color ABBG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, B, B) components of this Color.
	/// </summary>
	public readonly Color ABBB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, B, A) components of this Color.
	/// </summary>
	public readonly Color ABBA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, A, R) components of this Color.
	/// </summary>
	public readonly Color ABAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, A, G) components of this Color.
	/// </summary>
	public readonly Color ABAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, A, B) components of this Color.
	/// </summary>
	public readonly Color ABAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, B, A, A) components of this Color.
	/// </summary>
	public readonly Color ABAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, B, A, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, R, R) components of this Color.
	/// </summary>
	public readonly Color AARR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, R, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, R, G) components of this Color.
	/// </summary>
	public readonly Color AARG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, R, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, R, B) components of this Color.
	/// </summary>
	public readonly Color AARB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, R, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, R, A) components of this Color.
	/// </summary>
	public readonly Color AARA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, R, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, G, R) components of this Color.
	/// </summary>
	public readonly Color AAGR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, G, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, G, G) components of this Color.
	/// </summary>
	public readonly Color AAGG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, G, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, G, B) components of this Color.
	/// </summary>
	public readonly Color AAGB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, G, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, G, A) components of this Color.
	/// </summary>
	public readonly Color AAGA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, G, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, B, R) components of this Color.
	/// </summary>
	public readonly Color AABR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, B, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, B, G) components of this Color.
	/// </summary>
	public readonly Color AABG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, B, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, B, B) components of this Color.
	/// </summary>
	public readonly Color AABB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, B, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, B, A) components of this Color.
	/// </summary>
	public readonly Color AABA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, B, A);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, A, R) components of this Color.
	/// </summary>
	public readonly Color AAAR
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, A, R);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, A, G) components of this Color.
	/// </summary>
	public readonly Color AAAG
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, A, G);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, A, B) components of this Color.
	/// </summary>
	public readonly Color AAAB
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, A, B);
		}
	}

	/// <summary>
	/// Gets a Color corresponding to the (A, A, A, A) components of this Color.
	/// </summary>
	public readonly Color AAAA
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return new Color(A, A, A, A);
		}
	}

	/// <summary>
	/// Constructs the collection of named colors.
	/// </summary>
	static Color()
	{
		Zero = default;
		Black = new Color(0f, 0f, 0f);
		Red = new Color(1f, 0f, 0f);
		Green = new Color(0f, 1f, 0f);
		Blue = new Color(0f, 0f, 1f);
		Yellow = new Color(1f, 1f, 0f);
		Orange = new Color(1f, 0.5f, 0f);
		Magenta = new Color(1f, 0f, 1f);
		Cyan = new Color(0f, 1f, 1f);
		White = new Color(1f, 1f, 1f);
		Gray = new Color(0.5f, 0.5f, 0.5f);
		TransparentWhite = new Color(1f, 1f, 1f, 0f);
		NamedColors = new Dictionary<string, Color>(StringComparer.InvariantCultureIgnoreCase);
		FieldInfo[] fields = typeof(Color).GetFields(BindingFlags.Static | BindingFlags.Public);
		foreach (FieldInfo fi in fields)
		{
			if (fi.FieldType == typeof(Color))
			{
				NamedColors.Add(fi.Name, (Color)fi.GetValue(null));
			}
		}
	}

	/// <summary>
	/// Returns a new IntColor parsed from the specified HTML-style hexadecimal color string.
	/// </summary>
	public static Color FromHex(string hex)
	{
		return IntColor.FromHex(hex);
	}

	/// <summary>
	/// Initializes a new Color to the specified RGBA values between 0 and 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Color(float r, float g, float b, float a)
	{
		R = r;
		G = g;
		B = b;
		A = a;
	}

	/// <summary>
	/// Initializes a new Color to the specified RGB values between 0 and 1.
	/// The alpha (A) value will be initialized to 1.0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Color(float r, float g, float b)
	{
		R = r;
		G = g;
		B = b;
		A = 1f;
	}

	/// <summary>
	/// Initializes a new Color to the specified RGBA values between 0 and 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Color(in Halfling.Geometry.Vector4 rgba)
	{
		R = rgba.X;
		G = rgba.Y;
		B = rgba.Z;
		A = rgba.W;
	}

	/// <summary>
	/// Initializes a new Color to the specified RGB values between 0 and 1.
	/// The alpha (A) value will be initialized to 1.0.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Color(in Halfling.Geometry.Vector3 rgb)
	{
		R = rgb.X;
		G = rgb.Y;
		B = rgb.Z;
		A = 1f;
	}

	/// <summary>
	/// Initializes a new Color from the specified IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public Color(IntColor color)
	{
		R = (float)(int)color.R / 255f;
		G = (float)(int)color.G / 255f;
		B = (float)(int)color.B / 255f;
		A = (float)(int)color.A / 255f;
	}

	/// <summary>
	/// Deconstructs this Color into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out float r, out float g, out float b, out float a)
	{
		r = R;
		g = G;
		b = B;
		a = A;
	}

	/// <summary>
	/// Deconstructs this Color into its component values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out float r, out float g, out float b)
	{
		r = R;
		g = G;
		b = B;
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified object.
	/// </summary>
	public override readonly bool Equals(object? obj)
	{
		if (!(obj is Color color))
		{
			if (!(obj is IntColor intColor))
			{
				if (!(obj is Halfling.Geometry.Vector3 vector3d))
				{
					if (obj is Halfling.Geometry.Vector4 vector4d)
					{
						return Equals(in vector4d);
					}
					return false;
				}
				return Equals(in vector3d);
			}
			return Equals(intColor);
		}
		return Equals(in color);
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Color color)
	{
		if (R.Equals(color.R) && G.Equals(color.G) && B.Equals(color.B))
		{
			return A.Equals(color.A);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified Color.
	/// </summary>
	bool IEquatable<Color>.Equals(Color other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(IntColor color)
	{
		return Equals(new Color(color));
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified RGBA Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Halfling.Geometry.Vector4 rgba)
	{
		return Equals(new Color(in rgba));
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified RGBA Vector4.
	/// </summary>
	bool IEquatable<Halfling.Geometry.Vector4>.Equals(Halfling.Geometry.Vector4 other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified RGB Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly bool Equals(in Halfling.Geometry.Vector3 rgb)
	{
		return Equals(new Color(in rgb));
	}

	/// <summary>
	/// Returns whether this Color is equal to the specified RGB Vector3.
	/// </summary>
	bool IEquatable<Halfling.Geometry.Vector3>.Equals(Halfling.Geometry.Vector3 other)
	{
		return Equals(in other);
	}

	/// <summary>
	/// Compares this Color to the specified object.
	/// </summary>
	public readonly int CompareTo(object? obj)
	{
		if (obj != null)
		{
			if (!(obj is Color color))
			{
				if (!(obj is IntColor intColor))
				{
					if (!(obj is Halfling.Geometry.Vector3 vector3d))
					{
						if (obj is Halfling.Geometry.Vector4 vector4d)
						{
							return CompareTo(in vector4d);
						}
						throw new NotSupportedException("Cannot compare a Color to an object of type " + obj.GetType().FullName + ".");
					}
					return CompareTo(in vector3d);
				}
				return CompareTo(intColor);
			}
			return CompareTo(in color);
		}
		return 1;
	}

	/// <summary>
	/// Compares this Color to the specified Color.
	/// </summary>
	public readonly int CompareTo(in Color color)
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
	/// Compares this Color to the specified Color.
	/// </summary>
	int IComparable<Color>.CompareTo(Color other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Compares this Color to the specified IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(IntColor color)
	{
		return CompareTo(new Color(color));
	}

	/// <summary>
	/// Compares this Color to the specified RGBA Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in Halfling.Geometry.Vector4 rgba)
	{
		return CompareTo(new Color(in rgba));
	}

	/// <summary>
	/// Compares this Color to the specified RGBA Vector4.
	/// </summary>
	int IComparable<Halfling.Geometry.Vector4>.CompareTo(Halfling.Geometry.Vector4 other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Compares this Color to the specified RGB Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly int CompareTo(in Halfling.Geometry.Vector3 rgb)
	{
		return CompareTo(new Color(in rgb));
	}

	/// <summary>
	/// Compares this Color to the specified RGB Vector3.
	/// </summary>
	int IComparable<Halfling.Geometry.Vector3>.CompareTo(Halfling.Geometry.Vector3 other)
	{
		return CompareTo(in other);
	}

	/// <summary>
	/// Returns the hash code for this Color.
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
	/// Returns the string representation of this Color.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{R={R}, G={G}, B={B}, A={A}}}";
	}

	/// <summary>
	/// Returns the string representation of this Color.
	/// </summary>
	public readonly string ToString(string format)
	{
		return $"{{R={R.ToString(format)}, G={G.ToString(format)}, B={B.ToString(format)}, A={A.ToString(format)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Color.
	/// </summary>
	public readonly string ToString(IFormatProvider provider)
	{
		return $"{{R={R.ToString(provider)}, G={G.ToString(provider)}, B={B.ToString(provider)}, A={A.ToString(provider)}}}";
	}

	/// <summary>
	/// Returns the string representation of this Color.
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
		return $"<color r=\"{(R * 255f).ToString(CultureInfo.InvariantCulture)}\" g=\"{(G * 255f).ToString(CultureInfo.InvariantCulture)}\" b=\"{(B * 255f).ToString(CultureInfo.InvariantCulture)}\" a=\"{(A * 255f).ToString(CultureInfo.InvariantCulture)}\">{text}</color>";
	}

	/// <summary>
	/// Converts this Color to an IntColor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly IntColor ToIntColor()
	{
		return new IntColor(this);
	}

	/// <summary>
	/// Converts this Color to an RGB Vector3 with values between 0 and 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Halfling.Geometry.Vector3 ToVector3()
	{
		return new Halfling.Geometry.Vector3(R, G, B);
	}

	/// <summary>
	/// Converts this Color to an RGBA Vector4 with values between 0 and 1.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly Halfling.Geometry.Vector4 ToVector4()
	{
		return new Halfling.Geometry.Vector4(R, G, B, A);
	}

	/// <summary>
	/// Computes and outputs the hue, saturation, and value components of this Color.
	/// Hue will have a range of [0,360), while saturation and value will have ranges of [0,1].
	/// </summary>
	public readonly void ToHSV(out float hue, out float saturation, out float value)
	{
		float max = Mathx.Min(Mathx.Min(R, G), B);
		float min = Mathx.Max(Mathx.Max(R, G), B);
		float chroma = min - max;
		if (chroma != 0f)
		{
			if (R == min)
			{
				hue = (G - B) / chroma;
				if ((double)hue < 0.0)
				{
					hue += 6f;
				}
			}
			else if (G == min)
			{
				hue = (B - R) / chroma + 2f;
			}
			else
			{
				hue = (R - G) / chroma + 4f;
			}
			hue *= 60f;
			saturation = chroma / min;
		}
		else
		{
			hue = 0f;
			saturation = 0f;
		}
		value = min;
	}

	/// <summary>
	/// Computes and outputs the hue, saturation, and value components of this Color along with its alpha value.
	/// Hue will have a range of [0,360), while saturation, value, and alpha will have ranges of [0,1].
	/// </summary>
	public readonly void ToHSVA(out float hue, out float saturation, out float value, out float alpha)
	{
		ToHSV(out hue, out saturation, out value);
		alpha = A;
	}

	/// <summary>
	/// Multiplies the red channel by the specified value and returns the result.
	/// </summary>
	public readonly Color MultiplyR(float r)
	{
		return new Color(R * r, G, B, A);
	}

	/// <summary>
	/// Multiplies the green channel by the specified value and returns the result.
	/// </summary>
	public readonly Color MultiplyG(float g)
	{
		return new Color(R, G * g, B, A);
	}

	/// <summary>
	/// Multiplies the blue channel by the specified value and returns the result.
	/// </summary>
	public readonly Color MultiplyB(float b)
	{
		return new Color(R, G, B * b, A);
	}

	/// <summary>
	/// Multiplies the alpha channel by the specified value and returns the result.
	/// </summary>
	public readonly Color MultiplyA(float a)
	{
		return new Color(R, G, B, A * a);
	}

	/// <summary>
	/// Clamps each component of this Color to between 0.0-1.0 and returns the result.
	/// </summary>
	public readonly Color ClampToNormal()
	{
		return new Color(Mathx.Clamp01(R), Mathx.Clamp01(G), Mathx.Clamp01(B), Mathx.Clamp01(A));
	}

	/// <summary>
	/// Serializes this Color to an ObjectText node.
	/// </summary>
	readonly void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode node, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (node is OTFieldNode field)
		{
			Color c = this;
			if (NamedColors.TryFind((KeyValuePair<string, Color> kvp) => kvp.Value.Equals(in c), out KeyValuePair<string, Color> nc))
			{
				field.Value = nc.Key;
			}
			else
			{
				node = OTListNode.Replace(node, 0, Array.Empty<string>());
			}
			return;
		}
		if (node is OTListNode list)
		{
			s.WriteToPath(list, "0", R * 255f, WriteFlags.None, null, member);
			s.WriteToPath(list, "1", G * 255f, WriteFlags.None, null, member);
			s.WriteToPath(list, "2", B * 255f, WriteFlags.None, null, member);
			if (!A.Equals(1f) || list.Count >= 4)
			{
				s.WriteToPath(list, "3", A * 255f, WriteFlags.None, null, member);
			}
			return;
		}
		if (!(node is OTGroupNode))
		{
			node = OTGroupNode.Replace(node, (string[]?)null, (string[]?)null);
		}
		if (s.HasPath(node, "H") && s.HasPath(node, "S") && s.HasPath(node, "V"))
		{
			ToHSV(out var hue, out var sat, out var val);
			s.WriteToPath(node, "H", hue, WriteFlags.None, null, member);
			s.WriteToPath(node, "S", sat, WriteFlags.None, null, member);
			s.WriteToPath(node, "V", val, WriteFlags.None, null, member);
		}
		else
		{
			if (s.HasPath(node, "R"))
			{
				s.WriteToPath(node, "R", R * 255f, WriteFlags.None, null, member);
			}
			else
			{
				s.WriteToPath(node, "Rf", R, WriteFlags.None, null, member);
			}
			if (s.HasPath(node, "G"))
			{
				s.WriteToPath(node, "G", G * 255f, WriteFlags.None, null, member);
			}
			else
			{
				s.WriteToPath(node, "Gf", G, WriteFlags.None, null, member);
			}
			if (s.HasPath(node, "B"))
			{
				s.WriteToPath(node, "B", B * 255f, WriteFlags.None, null, member);
			}
			else
			{
				s.WriteToPath(node, "Bf", B, WriteFlags.None, null, member);
			}
		}
		if (s.HasPath(node, "A"))
		{
			s.WriteToPath(node, "A", A * 255f, WriteFlags.None, null, member);
		}
		else
		{
			s.WriteToPath(node, "Af", A, WriteFlags.None, null, member);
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
				R = s.ReadFromPath<float>(l, "0", ReadFlags.None, null, member) / 255f;
				G = s.ReadFromPath<float>(l, "1", ReadFlags.None, null, member) / 255f;
				B = s.ReadFromPath<float>(l, "2", ReadFlags.None, null, member) / 255f;
				A = ((l.Count >= 4) ? (s.ReadFromPath<float>(l, "3", ReadFlags.None, null, member) / 255f) : 1f);
				return;
			}
			throw new DeserializeException("Unable to read a Color from node at path " + source.PathAndPosWithFile + ".");
		}
		if (source is OTGroupNode g)
		{
			if (s.TryReadFromPath<float>(g, "H", out var hue, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "S", out var sat, ReadFlags.None, null, member) && s.TryReadFromPath<float>(g, "V", out var val, ReadFlags.None, null, member))
			{
				RGB = FromHSV(hue, sat, val).RGB;
			}
			else
			{
				if (s.TryReadFromPath<float>(g, "R", out var red, ReadFlags.None, null, member))
				{
					R = red / 255f;
				}
				else if (!s.TryReadFromPath<float>(g, "Rf", out R, ReadFlags.None, null, member))
				{
					throw new DeserializeException("Unable to read a Color from node at path " + source.PathAndPosWithFile + ".");
				}
				if (s.TryReadFromPath<float>(g, "G", out var green, ReadFlags.None, null, member))
				{
					G = green / 255f;
				}
				else if (!s.TryReadFromPath<float>(g, "Gf", out G, ReadFlags.None, null, member))
				{
					throw new DeserializeException("Unable to read a Color from node at path " + source.PathAndPosWithFile + ".");
				}
				if (s.TryReadFromPath<float>(g, "B", out var blue, ReadFlags.None, null, member))
				{
					B = blue / 255f;
				}
				else if (!s.TryReadFromPath<float>(g, "Bf", out B, ReadFlags.None, null, member))
				{
					throw new DeserializeException("Unable to read a Color from node at path " + source.PathAndPosWithFile + ".");
				}
			}
			if (s.TryReadFromPath<float>(g, "A", out var alpha, ReadFlags.None, null, member))
			{
				A = alpha / 255f;
			}
			else if (!s.TryReadFromPath<float>(g, "Af", out A, ReadFlags.None, null, member))
			{
				A = 1f;
			}
			return;
		}
		throw new DeserializeException("Unable to read a Color from node at path " + source.PathAndPosWithFile + ".");
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<BinarySerializer, BinaryReader>.ReadContentFrom(BinarySerializer s, BinaryReader source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		R = source.ReadSingle();
		G = source.ReadSingle();
		B = source.ReadSingle();
		A = source.ReadSingle();
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectBitsSerializer, OBNode>.ReadContentFrom(ObjectBitsSerializer s, OBNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		using BinaryReader reader = source.GetDataReader();
		R = reader.ReadSingle();
		G = reader.ReadSingle();
		B = reader.ReadSingle();
		A = reader.ReadSingle();
	}

	/// <summary>
	/// Returns an Color where each component is the minimum of the corresponding components in the specified colors.
	/// </summary>
	public static Color Min(in Color a, in Color b)
	{
		return new Color(Mathx.Min(a.R, b.R), Mathx.Min(a.G, b.G), Mathx.Min(a.B, b.B), Mathx.Min(a.A, b.A));
	}

	/// <summary>
	/// Returns an Color where each component is the maximum of the corresponding components in the specified colors.
	/// </summary>
	public static Color Max(in Color a, in Color b)
	{
		return new Color(Mathx.Max(a.R, b.R), Mathx.Max(a.G, b.G), Mathx.Max(a.B, b.B), Mathx.Max(a.A, b.A));
	}

	/// <summary>
	/// Computes and returns a new Color object from the specified hue, saturation, and value parameters.
	/// Hue should have a range of [0,360), while saturation and value should have ranges of [0,1].
	/// The alpha value of the returned color will be 1.
	/// </summary>
	public static Color FromHSV(float hue, float saturation, float value)
	{
		return FromHSVA(hue, saturation, value, 1f);
	}

	/// <summary>
	/// Computes and returns a new Color object from the specified hue, saturation, value, and alpha parameters.
	/// Hue should have a range of [0,360), while saturation, value, and alpha should have ranges of [0,1].
	/// </summary>
	public static Color FromHSVA(float hue, float saturation, float value, float alpha)
	{
		Color ret = default;
		ret.A = alpha;
		float chroma = saturation * value;
		float hdash = hue / 60f;
		float x = chroma * (1f - Mathx.Abs(hdash % 2f - 1f));
		if (hdash < 1f)
		{
			ret.R = chroma;
			ret.G = x;
			ret.B = 0f;
		}
		else if ((double)hdash < 2.0)
		{
			ret.R = x;
			ret.G = chroma;
			ret.B = 0f;
		}
		else if ((double)hdash < 3.0)
		{
			ret.G = chroma;
			ret.B = x;
			ret.R = 0f;
		}
		else if ((double)hdash < 4.0)
		{
			ret.G = x;
			ret.B = chroma;
			ret.R = 0f;
		}
		else if ((double)hdash < 5.0)
		{
			ret.R = x;
			ret.B = chroma;
			ret.G = 0f;
		}
		else if ((double)hdash <= 6.0)
		{
			ret.R = chroma;
			ret.B = x;
			ret.G = 0f;
		}
		else
		{
			ret.R = 0f;
			ret.G = 0f;
			ret.B = 0f;
		}
		float min = value - chroma;
		ret.R += min;
		ret.G += min;
		ret.B += min;
		return ret;
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color Lerp(in Color from, in Color to, float t)
	{
		t = Mathx.Min(Mathx.Max(t, 0f), 1f);
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color UnclampedLerp(in Color from, in Color to, float t)
	{
		return from + (to - from) * t;
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// If 't' is .5, returns the average of 'from' and 'to'.
	/// The interpolation will be done using the hue, saturation, value, and alpha values of the colors instead of their base color channels.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color LerpHSVA(in Color from, in Color to, float t)
	{
		from.ToHSVA(out var fromHue, out var fromSat, out var fromVal, out var fromAlpha);
		to.ToHSVA(out var toHue, out var toSat, out var toVal, out var toAlpha);
		return FromHSVA(Mathx.Wrap(Direction.Lerp(Direction.FromDegrees(fromHue), Direction.FromDegrees(toHue), t).ToDegrees(), 0f, Mathx.BitDecrement(360f)), Mathx.Lerp(fromSat, toSat, t), Mathx.Lerp(fromVal, toVal, t), Mathx.Lerp(fromAlpha, toAlpha, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// </summary>
	public static Color EaseIn(in Color from, in Color to, float t)
	{
		return new Color(Mathx.EaseIn(from.R, to.R, t), Mathx.EaseIn(from.G, to.G, t), Mathx.EaseIn(from.B, to.B, t), Mathx.EaseIn(from.A, to.A, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in" such that it increases more quickly as 't' increases.
	/// The interpolation will be done using the hue, saturation, value, and alpha values of the colors instead of their base color channels.
	/// </summary>
	public static Color EaseInHSVA(in Color from, in Color to, float t)
	{
		from.ToHSVA(out var fromHue, out var fromSat, out var fromVal, out var fromAlpha);
		to.ToHSVA(out var toHue, out var toSat, out var toVal, out var toAlpha);
		return FromHSVA(Mathx.Wrap(Direction.EaseIn(Direction.FromDegrees(fromHue), Direction.FromDegrees(toHue), t).ToDegrees(), 0f, Mathx.BitDecrement(360f)), Mathx.EaseIn(fromSat, toSat, t), Mathx.EaseIn(fromVal, toVal, t), Mathx.EaseIn(fromAlpha, toAlpha, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// </summary>
	public static Color EaseOut(in Color from, in Color to, float t)
	{
		return new Color(Mathx.EaseOut(from.R, to.R, t), Mathx.EaseOut(from.G, to.G, t), Mathx.EaseOut(from.B, to.B, t), Mathx.EaseOut(from.A, to.A, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased out" such that it increases more slowly as 't' increases.
	/// The interpolation will be done using the hue, saturation, value, and alpha values of the colors instead of their base color channels.
	/// </summary>
	public static Color EaseOutHSVA(in Color from, in Color to, float t)
	{
		from.ToHSVA(out var fromHue, out var fromSat, out var fromVal, out var fromAlpha);
		to.ToHSVA(out var toHue, out var toSat, out var toVal, out var toAlpha);
		return FromHSVA(Mathx.Wrap(Direction.EaseOut(Direction.FromDegrees(fromHue), Direction.FromDegrees(toHue), t).ToDegrees(), 0f, Mathx.BitDecrement(360f)), Mathx.EaseOut(fromSat, toSat, t), Mathx.EaseOut(fromVal, toVal, t), Mathx.EaseOut(fromAlpha, toAlpha, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// </summary>
	public static Color EaseInOut(in Color from, in Color to, float t)
	{
		return new Color(Mathx.EaseInOut(from.R, to.R, t), Mathx.EaseInOut(from.G, to.G, t), Mathx.EaseInOut(from.B, to.B, t), Mathx.EaseInOut(from.A, to.A, t));
	}

	/// <summary>
	/// Returns 'from' interpolated towards 'to' by 't'.
	/// The 't' field will be clamped to the range [0,1].
	/// If 't' is 0, returns 'from'. If 't' is 1, returns 'to'.
	/// The returned value will be "eased in and out" such that it increases slowly when t is near 0 or near 1.
	/// The interpolation will be done using the hue, saturation, value, and alpha values of the colors instead of their base color channels.
	/// </summary>
	public static Color EaseInOutHSVA(in Color from, in Color to, float t)
	{
		from.ToHSVA(out var fromHue, out var fromSat, out var fromVal, out var fromAlpha);
		to.ToHSVA(out var toHue, out var toSat, out var toVal, out var toAlpha);
		return FromHSVA(Mathx.Wrap(Direction.EaseInOut(Direction.FromDegrees(fromHue), Direction.FromDegrees(toHue), t).ToDegrees(), 0f, Mathx.BitDecrement(360f)), Mathx.EaseInOut(fromSat, toSat, t), Mathx.EaseInOut(fromVal, toVal, t), Mathx.EaseInOut(fromAlpha, toAlpha, t));
	}

	/// <summary>
	/// Explicitly converts a Halfling.Graphics.Color to a System.Drawing.Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator System.Drawing.Color(in Color c)
	{
		return System.Drawing.Color.FromArgb((int)(c.A * 255f), (int)(c.R * 255f), (int)(c.G * 255f), (int)(c.B * 255f));
	}

	/// <summary>
	/// Explicitly converts a System.Drawing.Color to a Halfling.Graphics.Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in System.Drawing.Color c)
	{
		return new Color((float)(int)c.R / 255f, (float)(int)c.G / 255f, (float)(int)c.B / 255f, (float)(int)c.A / 255f);
	}

	/// <summary>
	/// Implicitly converts a Color to a Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Halfling.Geometry.Vector4(in Color c)
	{
		return c.ToVector4();
	}

	/// <summary>
	/// Implicitly converts a Vector4 to a Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in Halfling.Geometry.Vector4 v)
	{
		return new Color(in v);
	}

	/// <summary>
	/// Explicitly converts a Color to a Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Halfling.Geometry.Vector3(in Color c)
	{
		return c.ToVector3();
	}

	/// <summary>
	/// Implicitly converts a Vector3 to a Color.
	/// </summary>
	/// <param name="v"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in Halfling.Geometry.Vector3 v)
	{
		return new Color(in v);
	}

	/// <summary>
	/// Implicitly converts a Color to a 4-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator (float R, float G, float B, float A)(in Color c)
	{
		return (R: c.R, G: c.G, B: c.B, A: c.A);
	}

	/// <summary>
	/// Explicitly converts a Color to a 3-tuple.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator (float R, float G, float B)(in Color c)
	{
		return (R: c.R, G: c.G, B: c.B);
	}

	/// <summary>
	/// Implicitly converts a 4-tuple to a Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in (float R, float G, float B, float A) tuple)
	{
		return new Color(tuple.R, tuple.G, tuple.B, tuple.A);
	}

	/// <summary>
	/// Implicitly converts a 3-tuple to a Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in (float R, float G, float B) tuple)
	{
		return new Color(tuple.R, tuple.G, tuple.B);
	}

	/// <summary>
	/// Implicitly converts a Color to a SIMD Vector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator System.Numerics.Vector4(in Color c)
	{
		return new System.Numerics.Vector4(c.R, c.G, c.B, c.A);
	}

	/// <summary>
	/// Implicitly converts a SIMD Vector4 to a Color.
	/// </summary>
	/// <param name="v"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in System.Numerics.Vector4 v)
	{
		return new Color(v.X, v.Y, v.Z, v.W);
	}

	/// <summary>
	/// Explicitly converts a Color to a SIMD Vector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator System.Numerics.Vector3(in Color c)
	{
		return new System.Numerics.Vector3(c.R, c.G, c.B);
	}

	/// <summary>
	/// Implicitly converts a SIMD Vector3 to a Color.
	/// </summary>
	/// <param name="v"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in System.Numerics.Vector3 v)
	{
		return new Color(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Implicitly converts a Color to a TVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator TVector4<float>(in Color c)
	{
		return new TVector4<float>(c.R, c.G, c.B, c.A);
	}

	/// <summary>
	/// Implicitly converts a TVector4 to a Color.
	/// </summary>
	/// <param name="v"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in TVector4<float> v)
	{
		return new Color(v.X, v.Y, v.Z, v.W);
	}

	/// <summary>
	/// Explicitly converts a Color to a TVector3.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator TVector3<float>(in Color c)
	{
		return new TVector3<float>(c.R, c.G, c.B);
	}

	/// <summary>
	/// Implicitly converts a TVector3 to a Color.
	/// </summary>
	/// <param name="v"></param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator Color(in TVector3<float> v)
	{
		return new Color(v.X, v.Y, v.Z);
	}

	/// <summary>
	/// Explicitly converts a Color to a half-precision TVector4.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator TVector4<Half>(in Color v)
	{
		return new TVector4<Half>((Half)v.R, (Half)v.G, (Half)v.B, (Half)v.A);
	}

	/// <summary>
	/// Explicitly converts a half-precision TVector4 to a Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static explicit operator Color(in TVector4<Half> v)
	{
		return new Color((float)v.X, (float)v.Y, (float)v.Z, (float)v.W);
	}

	/// <summary>
	/// Returns whether the specified Colors are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(in Color c1, in Color c2)
	{
		if (c1.R == c2.R && c1.G == c2.G && c1.B == c2.B)
		{
			return c1.A == c2.A;
		}
		return false;
	}

	static bool IEqualityOperators<Color, Color, bool>.operator ==(Color left, Color right)
	{
		return left == right;
	}

	/// <summary>
	/// Returns whether the specified Colors are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(in Color c1, in Color c2)
	{
		if (c1.R == c2.R && c1.G == c2.G && c1.B == c2.B)
		{
			return c1.A != c2.A;
		}
		return true;
	}

	static bool IEqualityOperators<Color, Color, bool>.operator !=(Color left, Color right)
	{
		return left != right;
	}

	/// <summary>
	/// Returns the component-wise addition of the specified Colors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator +(in Color c1, in Color c2)
	{
		return new Color(c1.R + c2.R, c1.G + c2.G, c1.B + c2.B, c1.A + c2.A);
	}

	static Color IAdditionOperators<Color, Color, Color>.operator +(Color left, Color right)
	{
		return left + right;
	}

	/// <summary>
	/// Adds the specified Color to this Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator +=(in Color c)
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
	public static Color operator -(in Color c1, in Color c2)
	{
		return new Color(c1.R - c2.R, c1.G - c2.G, c1.B - c2.B, c1.A - c2.A);
	}

	static Color ISubtractionOperators<Color, Color, Color>.operator -(Color left, Color right)
	{
		return left - right;
	}

	/// <summary>
	/// Subtracts the specified Color from this Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator -=(in Color c)
	{
		R -= c.R;
		G -= c.G;
		B -= c.B;
		A -= c.A;
	}

	/// <summary>
	/// Returns the component-wise negation of the specified color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator -(in Color c)
	{
		return new Color(0f - c.R, 0f - c.G, 0f - c.B, 0f - c.A);
	}

	static Color IUnaryNegationOperators<Color, Color>.operator -(Color value)
	{
		return -value;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Colors.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator *(in Color c1, in Color c2)
	{
		return new Color(c1.R * c2.R, c1.G * c2.G, c1.B * c2.B, c1.A * c2.A);
	}

	static Color IMultiplyOperators<Color, Color, Color>.operator *(Color left, Color right)
	{
		return left * right;
	}

	/// <summary>
	/// Multiplies this Color by the specified Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(in Color c)
	{
		R *= c.R;
		G *= c.G;
		B *= c.B;
		A *= c.A;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator Color by the denominator Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator /(in Color numerator, in Color denominator)
	{
		return new Color(numerator.R / denominator.R, numerator.G / denominator.G, numerator.B / denominator.B, numerator.A / denominator.A);
	}

	static Color IDivisionOperators<Color, Color, Color>.operator /(Color left, Color right)
	{
		return left / right;
	}

	/// <summary>
	/// Divides this Color by the specified Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(in Color c)
	{
		R /= c.R;
		G /= c.G;
		B /= c.B;
		A /= c.A;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator Color by the denominator Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator %(in Color numerator, in Color denominator)
	{
		return new Color(numerator.R % denominator.R, numerator.G % denominator.G, numerator.B % denominator.B, numerator.A % denominator.A);
	}

	static Color IModulusOperators<Color, Color, Color>.operator %(Color left, Color right)
	{
		return left % right;
	}

	/// <summary>
	/// Modulates this Color by the specified Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(in Color c)
	{
		R %= c.R;
		G %= c.G;
		B %= c.B;
		A %= c.A;
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Color by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator *(in Color c, float factor)
	{
		return new Color(c.R * factor, c.G * factor, c.B * factor, c.A * factor);
	}

	/// <summary>
	/// Returns the component-wise multiplication of the specified Color by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator *(float factor, in Color c)
	{
		return new Color(factor * c.R, factor * c.G, factor * c.B, factor * c.A);
	}

	/// <summary>
	/// Multiplies this Color by the specified factor.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator *=(float f)
	{
		R *= f;
		G *= f;
		B *= f;
		A *= f;
	}

	/// <summary>
	/// Returns the component-wise division of the numerator Color by the denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator /(in Color numerator, float denominator)
	{
		return new Color(numerator.R / denominator, numerator.G / denominator, numerator.B / denominator, numerator.A / denominator);
	}

	/// <summary>
	/// Returns the component-wise division of the numerator by the denominator Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator /(float numerator, in Color denominator)
	{
		return new Color(numerator / denominator.R, numerator / denominator.G, numerator / denominator.B, numerator / denominator.A);
	}

	/// <summary>
	/// Divides this Color by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator /=(float f)
	{
		R /= f;
		G /= f;
		B /= f;
		A /= f;
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator Color by the denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator %(in Color numerator, float denominator)
	{
		return new Color(numerator.R % denominator, numerator.G % denominator, numerator.B % denominator, numerator.A % denominator);
	}

	/// <summary>
	/// Returns the component-wise modulus of the numerator by the denominator Color.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static Color operator %(float numerator, in Color denominator)
	{
		return new Color(numerator % denominator.R, numerator % denominator.G, numerator % denominator.B, numerator % denominator.A);
	}

	/// <summary>
	/// Modulates this Color by the specified denominator.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public void operator %=(float f)
	{
		R %= f;
		G %= f;
		B %= f;
		A %= f;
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
			gui.Image(new Sprite((Texture?)null, this, Halfling.Geometry.Vector2.Zero, Rect.Zero), QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.Width(20f));
			if ((bool)useHsva)
			{
				ToHSVA(out var h, out var s, out var v, out var a);
				a *= 255f;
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
						gui.HorizontalScrollBar(ref a, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(1f), QuickWidgetModifiers.IncrementAmount(0.1f), QuickWidgetModifiers.PageSize(0.1f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.0"));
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
							gui.SingleEditField(ref a);
						}
					}
				}
				this = FromHSVA(h, s, v, a / 255f);
			}
			else
			{
				float r = R * 255f;
				float g = G * 255f;
				float b = B * 255f;
				float a2 = A * 255f;
				if ((bool)useSliders)
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.HorizontalScrollBar(ref r, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(1f), QuickWidgetModifiers.IncrementAmount(0.1f), QuickWidgetModifiers.PageSize(0.1f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.0"));
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("G:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.HorizontalScrollBar(ref g, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(1f), QuickWidgetModifiers.IncrementAmount(0.1f), QuickWidgetModifiers.PageSize(0.1f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.0"));
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("B:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.HorizontalScrollBar(ref b, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(1f), QuickWidgetModifiers.IncrementAmount(0.1f), QuickWidgetModifiers.PageSize(0.1f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.0"));
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						gui.Label("A:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
						gui.HorizontalScrollBar(ref a2, QuickWidgetModifiers.MinValue(0f), QuickWidgetModifiers.MaxValue(1f), QuickWidgetModifiers.IncrementAmount(0.1f), QuickWidgetModifiers.PageSize(0.1f), QuickWidgetModifiers.ShowValueText, QuickWidgetModifiers.ValueTextFormat("0.0"));
					}
				}
				else
				{
					using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("R:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.SingleEditField(ref r);
						}
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("G:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.SingleEditField(ref g);
						}
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.WidgetPadding(0f, 0f)))
					{
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("B:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.SingleEditField(ref b);
						}
						using (gui.LayoutRegion(LayoutAlgorithms.StretchTopToBottom, QuickWidgetModifiers.DisableAutoWidth, QuickWidgetModifiers.PercentileWidth(50f), QuickWidgetModifiers.WidgetPadding(0f, 0f)))
						{
							gui.Label("A:", QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.Width(24f));
							gui.SingleEditField(ref a2);
						}
					}
				}
				R = r / 255f;
				G = g / 255f;
				B = b / 255f;
				A = a2 / 255f;
			}
		}
		return this;
	}
}
