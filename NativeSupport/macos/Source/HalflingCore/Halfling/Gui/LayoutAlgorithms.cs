using System;
using System.Reflection;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Layout;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Gui;

/// <summary>
/// Contains a variety of pre-defined ILayoutAlgorithm implementations usable for automatically arranging children.
/// </summary>
public static class LayoutAlgorithms
{
	/// <summary>
	/// Serializes and deserializes an ILayoutAlgorithm by allowing a pre-defined layout algorithm to be specified.
	/// </summary>
	public class Serializer : IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
	{
		public bool CanWrite(Type type)
		{
			return type == typeof(ILayoutAlgorithm);
		}

		public void Write(ObjectTextSerializer s, IOTNode dest, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
		{
			FieldInfo[] fields = typeof(LayoutAlgorithms).GetFields(BindingFlags.Static | BindingFlags.Public);
			foreach (FieldInfo fi in fields)
			{
				if (fi.GetValue(null) == obj)
				{
					s.Write(dest, fi.Name, WriteFlags.None, null, member);
					return;
				}
			}
			s.Write(dest, obj, WriteFlags.None, null, member);
		}

		public bool CanRead(Type type)
		{
			return type == typeof(ILayoutAlgorithm);
		}

		public object? Read(ObjectTextSerializer s, IOTNode source, Type type, ProgressTracker? progressTracker, MemberInfo? member)
		{
			if (source is OTFieldNode f)
			{
				string name = s.Read<string>(f, ReadFlags.None, null, member);
				FieldInfo fi = typeof(LayoutAlgorithms).GetField(name, BindingFlags.Static | BindingFlags.Public);
				if (fi != null)
				{
					return fi.GetValue(null);
				}
				throw new DeserializeException("There is no layout algorithm called '" + f.Value + "'.");
			}
			return s.Read<ILayoutAlgorithm>(source, ReadFlags.None, null, member);
		}
	}

	/// <summary>
	/// The children will be stretched to match the width of the container and then arranged sequentially from top to bottom.
	/// </summary>
	public static readonly ILayoutAlgorithm StretchTopToBottom = new LayoutStretchAlgorithm(LayoutStretchAlgorithm.LayoutDirection.TopToBottom);

	/// <summary>
	/// The children will be stretched to match the width of the container and then arranged sequentially from bottom to top.
	/// </summary>
	public static readonly ILayoutAlgorithm StretchBottomToTop = new LayoutStretchAlgorithm(LayoutStretchAlgorithm.LayoutDirection.BottomToTop);

	/// <summary>
	/// The children will be stretched to match the height of the container and then arranged sequentially from left to right.
	/// </summary>
	public static readonly ILayoutAlgorithm StretchLeftToRight = new LayoutStretchAlgorithm(LayoutStretchAlgorithm.LayoutDirection.LeftToRight);

	/// <summary>
	/// The children will be stretched to match the height of the container and then arranged sequentially from right to left.
	/// </summary>
	public static readonly ILayoutAlgorithm StretchRightToLeft = new LayoutStretchAlgorithm(LayoutStretchAlgorithm.LayoutDirection.RightToLeft);

	/// <summary>
	/// The children will be tiled starting at the top-left and expanding across.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopLeftHorizontal = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftHorizontal, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the top-left and expanding down.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopLeftVertical = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftVertical, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the top-right and expanding across.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopRightHorizontal = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopRightHorizontal, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the top-right and expanding down.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopRightVertical = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopRightVertical, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the bottom-left and expanding across.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomLeftHorizontal = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomLeftHorizontal, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the bottom-left and expanding down.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomLeftVertical = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomLeftVertical, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the bottom-right and expanding across.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomRightHorizontal = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomRightHorizontal, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the bottom-right and expanding down.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomRightVertical = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomRightVertical, wrap: false);

	/// <summary>
	/// The children will be tiled starting at the top-left and expanding across before expanding down.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopLeftHorizontalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftHorizontal, wrap: true);

	/// <summary>
	/// The children will be tiled starting at the top-left and expanding down before expanding right.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopLeftVerticalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftVertical, wrap: true);

	/// <summary>
	/// The children will be tiled starting at the top-right and expanding across before expanding down.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopRightHorizontalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopRightHorizontal, wrap: true);

	/// <summary>
	/// The children will be tiled starting at the top-right and expanding down before expanding left.
	/// </summary>
	public static readonly ILayoutAlgorithm TileTopRightVerticalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopRightVertical, wrap: true);

	/// <summary>
	/// The children will be tiled starting at the bottom-left and expanding across before expanding up.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomLeftHorizontalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomLeftHorizontal, wrap: true);

	/// <summary>
	/// The children will be tiled starting at the bottom-left and expanding down before expanding right.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomLeftVerticalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomLeftVertical, wrap: true);

	/// <summary>
	/// The children will be tiled starting at the bottom-right and expanding across before expanding up.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomRightHorizontalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomRightHorizontal, wrap: true);

	/// <summary>
	/// The children will be tiled starting at the bottom-right and expanding down before expanding left.
	/// </summary>
	public static readonly ILayoutAlgorithm TileBottomRightVerticalWrap = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomRightVertical, wrap: true);

	/// <summary>
	/// The children will be arranged into a row and then perfectly centered to the width and height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterMiddleByRow = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.MiddleByRow, wrap: false);

	/// <summary>
	/// The children will be arranged into a column and then perfectly cetered to the width and height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterMiddleByColumn = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.MiddleByColumn, wrap: false);

	/// <summary>
	/// The children will be arranged into a column along the left edge and centered vertically to the height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterLeft = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Left, wrap: false);

	/// <summary>
	/// The children will be arranged into a column along the right edge and centered vertically to the height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterRight = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Right, wrap: false);

	/// <summary>
	/// The children will be arranged into a row along the top edge and centered horizontally to the width of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterTop = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Top, wrap: false);

	/// <summary>
	/// The children will be arranged into a row along the bottom edge and centered horizontally to the width of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterBottom = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Bottom, wrap: false);

	/// <summary>
	/// The children will be arranged into rows and then perfectly centered to the width and height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterMiddleByRowWrap = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.MiddleByRow, wrap: true);

	/// <summary>
	/// The children will be arranged into columns and then perfectly cetered to the width and height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterMiddleByColumnWrap = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.MiddleByColumn, wrap: true);

	/// <summary>
	/// The children will be arranged into columns along the left edge and centered vertically to the height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterLeftWrap = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Left, wrap: true);

	/// <summary>
	/// The children will be arranged into columns along the right edge and centered vertically to the height of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterRightWrap = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Right, wrap: true);

	/// <summary>
	/// The children will be arranged into rows along the top edge and centered horizontally to the width of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterTopWrap = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Top, wrap: true);

	/// <summary>
	/// The children will be arranged into rows along the bottom edge and centered horizontally to the width of the container.
	/// </summary>
	public static readonly ILayoutAlgorithm CenterBottomWrap = new LayoutCenterAlgorithm(LayoutCenterAlgorithm.LayoutArrangement.Bottom, wrap: true);
}
