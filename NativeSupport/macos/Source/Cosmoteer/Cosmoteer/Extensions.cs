using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Numerics;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Graphics;
using Halfling.Random;
using Halfling.Timing;

namespace Cosmoteer;

/// <summary>
/// Contains miscellaneous extension methods.
/// </summary>
internal static class Extensions
{
	/// <summary>
	/// Returns the shortened abbreviated version of the specified money string.
	/// </summary>
	public static string ToShortValueString(this int money)
	{
		if (money < 1000000)
		{
			if (money >= 1000)
			{
				return Strings.FormatText("Misc/ShortCostK", money);
			}
			return money.ToString("n0");
		}
		return Strings.FormatText("Misc/ShortCostM", money);
	}

	/// <summary>
	/// Returns the string representation of the specified monetary value formatted as green money.
	/// </summary>
	public static string ToXmlMoneyString(this int money)
	{
		return $"<img name='money' colored='true'/>{money:n0}";
	}

	/// <summary>
	/// Returns the abbreviated string representation of the specified monetary value formatted as green money.
	/// </summary>
	public static string ToXmlShortMoneyString(this int money)
	{
		return "<img name='money' colored='true'/>" + money.ToShortValueString();
	}

	/// <summary>
	/// Returns the string representation of the specified fame value formatted as blue fame.
	/// </summary>
	public static string ToXmlFameString(this int fame)
	{
		return $"<img name='fame' colored='true'/>{fame:n0}";
	}

	/// <summary>
	/// Returns the string representation of the specified fame value formatted as blue fame with the blue coloring.
	/// </summary>
	public static string ToXmlFameStringWithColor(this int fame)
	{
		return WidgetRules.Instance.FameTextColor.FormatWithXml(fame.ToXmlFameString());
	}

	/// <summary>
	/// Returns the abbreviated string representation of the specified fame value formatted as blue fame.
	/// </summary>
	public static string ToXmlShortFameString(this int fame)
	{
		return "<img name='fame' colored='true'/>" + fame.ToShortValueString();
	}

	/// <summary>
	/// Returns the XML-formatted string representation of the specified monetary cost.
	/// </summary>
	public static string ToXmlCostString(this int cost)
	{
		if (cost < 0)
		{
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml($"<img name='money' colored='true'/>+{-cost:n0}");
		}
		return WidgetRules.Instance.MoneyTextColor.FormatWithXml(cost.ToXmlMoneyString());
	}

	/// <summary>
	/// Returns the XML-formatted string representation of the specified monetary cost.
	/// The text will be displayed in red if the player has insufficient funds.
	/// </summary>
	public static string ToXmlCostString(this int cost, GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		return cost.ToXmlCostString(game.LocalPlayerSpendableMoney);
	}

	/// <summary>
	/// Returns the XML-formatted string representation of the specified monetary cost.
	/// The text will be displayed in red if the player has insufficient funds.
	/// </summary>
	public static string ToXmlCostString(this int cost, int maxCost)
	{
		if (cost < 0)
		{
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml($"<img name='money' colored='true'/>+{-cost:n0}");
		}
		if (cost == 0 || cost <= maxCost)
		{
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml(cost.ToXmlMoneyString());
		}
		return WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml(cost.ToXmlMoneyString());
	}

	/// <summary>
	/// Returns the XML-formatted string representation of the specified monetary cost.
	/// The text will be displayed in red if the player has insufficient funds.
	/// </summary>
	public static string ToXmlCostString(this int cost, int minCost, int maxCost)
	{
		if (cost < 0)
		{
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml($"<img name='money' colored='true'/>+{-cost:n0}");
		}
		if (cost >= minCost && cost <= maxCost)
		{
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml(cost.ToXmlMoneyString());
		}
		return WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml(cost.ToXmlMoneyString());
	}

	/// <summary>
	/// Returns the XML-formatted string representation of the specified monetary cost.
	/// The text will be displayed in red if the player has insufficient funds.
	/// </summary>
	public static string ToXmlCostString(this int cost, bool canAfford)
	{
		if (canAfford)
		{
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml(cost.ToXmlMoneyString());
		}
		if (cost < 0)
		{
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml($"<img name='money' colored='true'/>+{-cost:n0}");
		}
		return WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml(cost.ToXmlMoneyString());
	}

	/// <summary>
	/// Returns the XML-formatted string representation of the specified monetary cost.
	/// The text will be displayed in red if the player has insufficient funds.
	/// </summary>
	public static string ToXmlShortCostString(this int cost, bool canAfford)
	{
		if (canAfford)
		{
			return WidgetRules.Instance.MoneyTextColor.FormatWithXml(cost.ToXmlShortMoneyString());
		}
		if (cost < 0)
		{
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml("<img name='money' colored='true'/>+" + (-cost).ToShortValueString());
		}
		return WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml(cost.ToXmlShortMoneyString());
	}

	/// <summary>
	/// Returns the XML-formatted text for displaying the specified difficulty tier.
	/// </summary>
	public static string ToXmlTierString(this int tier)
	{
		Color c = CareerGameModeManager.GetTierColor(tier);
		return Strings.FormatText("CareerMode/TierFmt", c.FormatWithXml(tier.ToString()));
	}

	/// <summary>
	/// Returns the XML-formatted text for displaying the specified difficulty tier range.
	/// </summary>
	public static string ToXmlTierString(this Range<int> tierRange)
	{
		if (tierRange.IsRanged)
		{
			Color c1 = CareerGameModeManager.GetTierColor(tierRange.Min);
			Color c2 = CareerGameModeManager.GetTierColor(tierRange.Max);
			return Strings.FormatText("CareerMode/TierRangeFmt", c1.FormatWithXml(tierRange.Min.ToString()), c2.FormatWithXml(tierRange.Max.ToString()));
		}
		return tierRange.Min.ToXmlTierString();
	}

	/// <summary>
	/// Returns the XML-formatted string showing a particular amount of fuel.
	/// </summary>
	public static string ToXmlFuelString(this int fuel)
	{
		string icon = GameApp.Rules.FtlFuelResource.GetResourceRules().TextIconXml;
		return icon + WidgetRules.Instance.FuelTextColor.FormatWithXml(fuel.ToString("n0"));
	}

	/// <summary>
	/// Returns the XML-formatted string showing a particular fuel cost.
	/// </summary>
	public static string ToXmlFuelCostString(this int fuel, int maxCost)
	{
		return fuel.ToXmlFuelCostString(fuel <= maxCost);
	}

	/// <summary>
	/// Returns the XML-formatted string showing a particular fuel cost.
	/// </summary>
	public static string ToXmlFuelCostString(this int fuel, bool canAfford)
	{
		if (canAfford)
		{
			return fuel.ToXmlFuelString();
		}
		string icon = GameApp.Rules.FtlFuelResource.GetResourceRules().TextIconXml;
		return icon + WidgetRules.Instance.InsufficientFuelTextColor.FormatWithXml(fuel.ToString("n0"));
	}

	/// <summary>
	/// Returns the XML-formatted string showing a particular fuel cost with the available amount also displayed.
	/// </summary>
	public static string ToXmlFuelCostAndAvailableString(this int cost, int available)
	{
		string icon = GameApp.Rules.FtlFuelResource.GetResourceRules().TextIconXml;
		string costStr = WidgetRules.Instance.FuelTextColor.FormatWithXml(cost.ToString("n0"));
		if (cost <= available)
		{
			return $"<gray>{available:n0}/</gray>{costStr}{icon}";
		}
		string availStr = WidgetRules.Instance.InsufficientFuelTextColor.FormatWithXml(available.ToString("n0"));
		return availStr + "<gray>/</gray>" + costStr + icon;
	}

	/// <summary>
	/// Makes this color brighter.
	/// </summary>
	public static Color Brighten(this Color color)
	{
		color.ToHSVA(out var h, out var s, out var v, out var a);
		v = 1f;
		return Color.FromHSVA(h, s, v, a);
	}

	/// <summary>
	/// Returns this number of bytes formatted as a file size in bytes, kilobytes, megabytes, gigabytes, or terabytes.
	/// </summary>
	public static string ToFileSize(this long value, int decimalPlaces = 0)
	{
		double asTb = Mathx.Round((double)value / 1000000000000.0, decimalPlaces);
		double asGb = Mathx.Round((double)value / 1000000000.0, decimalPlaces);
		double asMb = Mathx.Round((double)value / 1000000.0, decimalPlaces);
		double asKb = Mathx.Round((double)value / 1000.0, decimalPlaces);
		string result;
		if (asTb > 1.0)
		{
			result = $"{asTb}TB";
		}
		else if (asGb > 1.0)
		{
			result = $"{asGb}GB";
		}
		else if (asMb > 1.0)
		{
			result = $"{asMb}MB";
		}
		else
		{
			result = ((asKb > 1.0) ? $"{asKb}KB" : $"{Mathx.Round((double)value, decimalPlaces)}B");
		}
		return result;
	}

	/// <summary>
	/// Returns this number of bytes formatted as a file size in bytes, kilobytes, megabytes, gigabytes, or terabytes.
	/// </summary>
	public static string ToFileSize(this ulong value, int decimalPlaces = 0)
	{
		return ((long)value).ToFileSize(decimalPlaces);
	}

	/// <summary>
	/// Returns this number of bytes formatted as a file size in bytes, kilobytes, megabytes, gigabytes, or terabytes.
	/// </summary>
	public static string ToFileSize(this int value, int decimalPlaces = 0)
	{
		return ((long)value).ToFileSize(decimalPlaces);
	}

	/// <summary>
	/// Returns this number of bytes formatted as a file size in bytes, kilobytes, megabytes, gigabytes, or terabytes.
	/// </summary>
	public static string ToFileSize(this uint value, int decimalPlaces = 0)
	{
		return ((long)value).ToFileSize(decimalPlaces);
	}

	/// <summary>
	/// Returns all of the cells that are adjacent to the this rect.
	/// </summary>
	public static IEnumerable<IntVector2> GetAdjacentCells(this IntRect rect, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		if ((adjacency & AdjacencyFlags.TopLeft) != 0)
		{
			yield return new IntVector2(rect.Left - 1, rect.Top - 1);
		}
		if ((adjacency & AdjacencyFlags.Top) != 0)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				yield return new IntVector2(x, rect.Top - 1);
			}
		}
		if ((adjacency & AdjacencyFlags.TopRight) != 0)
		{
			yield return new IntVector2(rect.Right, rect.Top - 1);
		}
		if ((adjacency & AdjacencyFlags.Right) != 0)
		{
			for (int x = rect.Top; x < rect.Bottom; x++)
			{
				yield return new IntVector2(rect.Right, x);
			}
		}
		if ((adjacency & AdjacencyFlags.BottomRight) != 0)
		{
			yield return new IntVector2(rect.Right, rect.Bottom);
		}
		if ((adjacency & AdjacencyFlags.Bottom) != 0)
		{
			for (int x = rect.Right - 1; x >= rect.Left; x--)
			{
				yield return new IntVector2(x, rect.Bottom);
			}
		}
		if ((adjacency & AdjacencyFlags.BottomLeft) != 0)
		{
			yield return new IntVector2(rect.Left - 1, rect.Bottom);
		}
		if ((adjacency & AdjacencyFlags.Left) != 0)
		{
			for (int x = rect.Bottom - 1; x >= rect.Top; x--)
			{
				yield return new IntVector2(rect.Left - 1, x);
			}
		}
	}

	/// <summary>
	/// Returns all of the cells that are adjacent to the this rect.
	/// </summary>
	public static IEnumerable<(IntVector2 Cell, AdjacencyFlags Adjacency)> GetAdjacentCellsWithAdjacency(this IntRect rect, AdjacencyFlags adjacency = AdjacencyFlags.Sides)
	{
		if ((adjacency & AdjacencyFlags.TopLeft) != 0)
		{
			yield return (Cell: new IntVector2(rect.Left - 1, rect.Top - 1), Adjacency: AdjacencyFlags.TopLeft);
		}
		if ((adjacency & AdjacencyFlags.Top) != 0)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				yield return (Cell: new IntVector2(x, rect.Top - 1), Adjacency: AdjacencyFlags.Top);
			}
		}
		if ((adjacency & AdjacencyFlags.TopRight) != 0)
		{
			yield return (Cell: new IntVector2(rect.Right, rect.Top - 1), Adjacency: AdjacencyFlags.TopRight);
		}
		if ((adjacency & AdjacencyFlags.Right) != 0)
		{
			for (int x = rect.Top; x < rect.Bottom; x++)
			{
				yield return (Cell: new IntVector2(rect.Right, x), Adjacency: AdjacencyFlags.Right);
			}
		}
		if ((adjacency & AdjacencyFlags.BottomRight) != 0)
		{
			yield return (Cell: new IntVector2(rect.Right, rect.Bottom), Adjacency: AdjacencyFlags.BottomRight);
		}
		if ((adjacency & AdjacencyFlags.Bottom) != 0)
		{
			for (int x = rect.Right - 1; x >= rect.Left; x--)
			{
				yield return (Cell: new IntVector2(x, rect.Bottom), Adjacency: AdjacencyFlags.Bottom);
			}
		}
		if ((adjacency & AdjacencyFlags.BottomLeft) != 0)
		{
			yield return (Cell: new IntVector2(rect.Left - 1, rect.Bottom), Adjacency: AdjacencyFlags.BottomLeft);
		}
		if ((adjacency & AdjacencyFlags.Left) != 0)
		{
			for (int x = rect.Bottom - 1; x >= rect.Top; x--)
			{
				yield return (Cell: new IntVector2(rect.Left - 1, x), Adjacency: AdjacencyFlags.Left);
			}
		}
	}

	/// <summary>
	/// Returns the <see cref="T:Cosmoteer.Ships.Parts.AdjacencyFlags" /> representing the relationship from <paramref name="a" /> to <paramref name="b" />.
	/// </summary>
	public static AdjacencyFlags GetAdjacency(this IntVector2 a, IntVector2 b)
	{
		IntVector2 displacement = b - a;
		if (displacement == new IntVector2(-1, -1))
		{
			return AdjacencyFlags.TopLeft;
		}
		if (displacement == new IntVector2(0, -1))
		{
			return AdjacencyFlags.Top;
		}
		if (displacement == new IntVector2(1, -1))
		{
			return AdjacencyFlags.TopRight;
		}
		if (displacement == new IntVector2(1, 0))
		{
			return AdjacencyFlags.Right;
		}
		if (displacement == new IntVector2(1, 1))
		{
			return AdjacencyFlags.BottomRight;
		}
		if (displacement == new IntVector2(0, 1))
		{
			return AdjacencyFlags.Bottom;
		}
		if (displacement == new IntVector2(-1, 1))
		{
			return AdjacencyFlags.BottomLeft;
		}
		if (displacement == new IntVector2(-1, 0))
		{
			return AdjacencyFlags.Left;
		}
		return AdjacencyFlags.None;
	}

	/// <summary>
	/// Clamps the specified color's saturation, value, and alpha to within the specified range.
	/// </summary>
	public static Color Clamp(this Color color, Range<float> saturationRange, Range<float> valueRange, Range<float> alphaRange)
	{
		color.ToHSVA(out var h, out var s, out var v, out var a);
		s = saturationRange.Clamp(s);
		v = valueRange.Clamp(v);
		a = alphaRange.Clamp(a);
		return Color.FromHSVA(h, s, v, a);
	}

	/// <summary>
	/// Returns <paramref name="range" /> with its modifiable values evaluated to their underlying type.
	/// </summary>
	public static Range<T> GetModifiedRange<TModifiable, T>(this Range<TModifiable> range, HitEffectParams effectParams) where TModifiable : ModifiableValue<T> where T : struct, IMinMaxValue<T>
	{
		T min = range.Min.GetValue(effectParams);
		return new Range<T>(min, range.IsRanged ? range.Max.GetValue(effectParams) : min);
	}

	/// <summary>
	/// Writes the specified sequence of header characters to the specified Stream.
	/// </summary>
	public static void WriteHeader(this Stream stream, params char[] characters)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		if (characters == null)
		{
			throw new ArgumentNullException("characters");
		}
		for (int i = 0; i < characters.Length; i++)
		{
			stream.WriteByte((byte)characters[i]);
		}
	}

	/// <summary>
	/// Checks whether the specified stream starts with the specified header characters.
	/// If true, the position of the stream will be the byte after the header.
	/// If false, the position of the stream will be unchanged.
	/// </summary>
	public static bool CheckHeader(this Stream stream, params char[] characters)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		if (characters == null)
		{
			throw new ArgumentNullException("characters");
		}
		long startPos = stream.Position;
		for (int i = 0; i < characters.Length; i++)
		{
			int c = stream.ReadByte();
			if (c != characters[i])
			{
				stream.Position = startPos;
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Decompressed this g-zipped stream, returning the decompressed bytes as a MemoryStream.
	/// </summary>
	public static MemoryStream DecompressGzip(this Stream stream)
	{
		MemoryStream ms = new MemoryStream();
		using (GZipStream gz = new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true))
		{
			gz.CopyTo(ms);
		}
		ms.Position = 0L;
		return ms;
	}

	/// <summary>
	/// Returns the ShaderConstantCollection for this GuiSprite, creating it if necessary.
	/// </summary>
	public static ShaderConstantCollection GetShaderConstants(this GuiSprite gs)
	{
		if (gs.ShaderConstants == null)
		{
			gs.ShaderConstants = new ShaderConstantCollection();
		}
		return gs.ShaderConstants;
	}

	/// <summary>
	/// Returns the count associated with the specified key.
	/// </summary>
	public static TValue GetCount<TKey, TValue>(this IDictionary<TKey, TValue> dict, TKey key) where TValue : struct, INumber<TValue>
	{
		if (dict == null)
		{
			throw new ArgumentNullException("dict");
		}
		dict.TryGetValue(key, out var count);
		return count;
	}

	/// <summary>
	/// Sets the count associated with the specified key to the specified value.
	/// </summary>
	public static void SetCount<TKey, TValue>(this IDictionary<TKey, TValue> dict, TKey key, TValue count) where TValue : struct, INumber<TValue>
	{
		if (dict == null)
		{
			throw new ArgumentNullException("dict");
		}
		if (count != TValue.AdditiveIdentity)
		{
			dict[key] = count;
		}
		else
		{
			dict.Remove(key);
		}
	}

	/// <summary>
	/// Adds the specified number to the current count associated with the specified key.
	/// </summary>
	/// <returns>The new count.</returns>
	public static TValue AddCount<TKey, TValue>(this IDictionary<TKey, TValue> dict, TKey key, TValue toAdd) where TValue : struct, INumber<TValue>
	{
		if (dict == null)
		{
			throw new ArgumentNullException("dict");
		}
		TValue count = dict.GetCount(key) + toAdd;
		dict.SetCount(key, count);
		return count;
	}

	/// <summary>
	/// Generates the integrity hash for this byte.
	/// </summary>
	public static void GetIntegrityHash(this byte num, IntegrityHash iHash)
	{
		iHash.AddHash(num);
	}

	/// <summary>
	/// Generates the integrity hash for this sbyte.
	/// </summary>
	public static void GetIntegrityHash(this sbyte num, IntegrityHash iHash)
	{
		iHash.AddHash(num);
	}

	/// <summary>
	/// Generates the integrity hash for this short.
	/// </summary>
	public static void GetIntegrityHash(this short num, IntegrityHash iHash)
	{
		iHash.AddHash(num);
	}

	/// <summary>
	/// Generates the integrity hash for this ushort.
	/// </summary>
	public static void GetIntegrityHash(this ushort num, IntegrityHash iHash)
	{
		iHash.AddHash(num);
	}

	/// <summary>
	/// Generates the integrity hash for this int.
	/// </summary>
	public static void GetIntegrityHash(this int num, IntegrityHash iHash)
	{
		iHash.AddHash(num);
	}

	/// <summary>
	/// Generates the integrity hash for this uint.
	/// </summary>
	public static void GetIntegrityHash(this uint num, IntegrityHash iHash)
	{
		iHash.AddHash((int)num);
	}

	/// <summary>
	/// Generates the integrity hash for this long.
	/// </summary>
	public static void GetIntegrityHash(this long num, IntegrityHash iHash)
	{
		iHash.AddHash((int)num);
		iHash.AddHash((int)(num >> 32));
	}

	/// <summary>
	/// Generates the integrity hash for this ulong.
	/// </summary>
	public static void GetIntegrityHash(this ulong num, IntegrityHash iHash)
	{
		((long)num).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this float.
	/// </summary>
	public unsafe static void GetIntegrityHash(this float num, IntegrityHash iHash)
	{
		if (num.Equals(0f))
		{
			iHash.AddHash(0);
		}
		else
		{
			iHash.AddHash(*(int*)(&num));
		}
	}

	/// <summary>
	/// Generates the integrity hash for this double.
	/// </summary>
	public unsafe static void GetIntegrityHash(this double num, IntegrityHash iHash)
	{
		if (num.Equals(0.0))
		{
			iHash.AddHash(0);
			iHash.AddHash(0);
		}
		else
		{
			((long*)(&num))->GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Generates the integrity hash for this bool.
	/// </summary>
	public static void GetIntegrityHash(this bool b, IntegrityHash iHash)
	{
		if (b)
		{
			iHash.AddHash(1);
		}
		else
		{
			iHash.AddHash(0);
		}
	}

	/// <summary>
	/// Generates the integrity hash for this Angle.
	/// </summary>
	public static void GetIntegrityHash(this Angle angle, IntegrityHash iHash)
	{
		((float)angle).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Direction.
	/// </summary>
	public static void GetIntegrityHash(this Direction dir, IntegrityHash iHash)
	{
		((float)dir).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Time.
	/// </summary>
	public static void GetIntegrityHash(this Time time, IntegrityHash iHash)
	{
		((double)time).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Vector2.
	/// </summary>
	public static void GetIntegrityHash(this Halfling.Geometry.Vector2 v, IntegrityHash iHash)
	{
		v.X.GetIntegrityHash(iHash);
		v.Y.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Vector3.
	/// </summary>
	public static void GetIntegrityHash(this Halfling.Geometry.Vector3 v, IntegrityHash iHash)
	{
		v.X.GetIntegrityHash(iHash);
		v.Y.GetIntegrityHash(iHash);
		v.Z.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Vector4.
	/// </summary>
	public static void GetIntegrityHash(this Halfling.Geometry.Vector4 v, IntegrityHash iHash)
	{
		v.X.GetIntegrityHash(iHash);
		v.Y.GetIntegrityHash(iHash);
		v.Z.GetIntegrityHash(iHash);
		v.W.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this IntVector2.
	/// </summary>
	public static void GetIntegrityHash(this IntVector2 v, IntegrityHash iHash)
	{
		v.X.GetIntegrityHash(iHash);
		v.Y.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this IntVector3.
	/// </summary>
	public static void GetIntegrityHash(this IntVector3 v, IntegrityHash iHash)
	{
		v.X.GetIntegrityHash(iHash);
		v.Y.GetIntegrityHash(iHash);
		v.Z.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this IntVector4.
	/// </summary>
	public static void GetIntegrityHash(this IntVector4 v, IntegrityHash iHash)
	{
		v.X.GetIntegrityHash(iHash);
		v.Y.GetIntegrityHash(iHash);
		v.Z.GetIntegrityHash(iHash);
		v.W.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Circle.
	/// </summary>
	public static void GetIntegrityHash(this Circle c, IntegrityHash iHash)
	{
		c.Center.GetIntegrityHash(iHash);
		c.Radius.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Arc.
	/// </summary>
	public static void GetIntegrityHash(this Arc a, IntegrityHash iHash)
	{
		a.NearEdge.GetIntegrityHash(iHash);
		a.Width.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this Sector.
	/// </summary>
	public static void GetIntegrityHash(this Sector s, IntegrityHash iHash)
	{
		s.Circle.GetIntegrityHash(iHash);
		s.Arc.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for this FastRand object.
	/// </summary>
	public static void GetIntegrityHash(this FastRand rand, IntegrityHash iHash)
	{
		rand.GetState(out var a, out var b);
		a.GetIntegrityHash(iHash);
		b.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Generates the integrity hash for the specified enum value.
	/// </summary>
	public unsafe static void GetIntegrityHash<T>(this T enumValue, IntegrityHash iHash) where T : unmanaged, Enum
	{
		switch (sizeof(T))
		{
		case 8:
			((long*)(&enumValue))->GetIntegrityHash(iHash);
			return;
		case 4:
			((int*)(&enumValue))->GetIntegrityHash(iHash);
			return;
		case 2:
			((short*)(&enumValue))->GetIntegrityHash(iHash);
			return;
		case 1:
			((byte*)(&enumValue))->GetIntegrityHash(iHash);
			return;
		}
		throw new ArgumentException($"Cannot get integrity hash of enum with underlying type {Enum.GetUnderlyingType(typeof(T))}.", "enumValue");
	}

	/// <summary>
	/// Returns the ResourceRules for the specified resource type.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ResourceRules GetResourceRules(this ID<ResourceRules> resourceType)
	{
		return GameApp.Rules.GetResourceRules(resourceType);
	}

	/// <summary>
	/// Returns a string that uniquely identifies the player tied to this EndPoint.
	/// </summary>
	public static string GetUniquePlayerKey(this EndPoint endPoint)
	{
		if (endPoint == null)
		{
			throw new ArgumentNullException("endPoint");
		}
		if (!(endPoint is IPEndPoint ipep))
		{
			if (endPoint is SteamEndPoint { SteamID: var steamID })
			{
				return steamID.GetSteamID().m_SteamID.ToString();
			}
			throw new ArgumentException("endPoint");
		}
		return ipep.Address.ToString();
	}

	/// <summary>
	/// Returns the Direction that corresponds to the specified ShipFlightDirection.
	/// </summary>
	public static Direction ToDirection(this ShipFlightDirection flightDirection)
	{
		return flightDirection switch
		{
			ShipFlightDirection.UpLeft => Direction.UpLeft, 
			ShipFlightDirection.Up => Direction.Up, 
			ShipFlightDirection.UpRight => Direction.UpRight, 
			ShipFlightDirection.Right => Direction.Right, 
			ShipFlightDirection.DownRight => Direction.DownRight, 
			ShipFlightDirection.Down => Direction.Down, 
			ShipFlightDirection.DownLeft => Direction.DownLeft, 
			ShipFlightDirection.Left => Direction.Left, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Returns the opposite door orientation.
	/// </summary>
	public static DoorOrientation Opposite(this DoorOrientation orientation)
	{
		return orientation switch
		{
			DoorOrientation.Horizontal => DoorOrientation.Vertical, 
			DoorOrientation.Vertical => DoorOrientation.Horizontal, 
			_ => throw new ArgumentOutOfRangeException("orientation", orientation, null), 
		};
	}
}
