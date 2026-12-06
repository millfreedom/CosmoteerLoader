using System;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Halfling.Windows.Mac;

internal static class SdlCursorGlyph
{
	private const int Center = 12;
	private const int Size = 2 * Center + 1;
	private static readonly IntVector2 North = new(0, -1);
	private static readonly IntVector2 South = new(0, 1);
	private static readonly IntVector2 East = new(1, 0);
	private static readonly IntVector2 West = new(-1, 0);

	internal static TextureData Create(OSCursor cursor, out IntVector2 hotspot)
	{
		hotspot = cursor switch
		{
			OSCursor.Help => new IntVector2(2, 2),
			OSCursor.UpArrow => new IntVector2(Center, 2),
			_ => new IntVector2(Center, Center)
		};
		TextureData image = new(Size, Size);
		for (int y = 0; y < Size; y++)
		{
			for (int x = 0; x < Size; x++)
			{
				int dx = x - Center;
				int dy = y - Center;
				bool fill = Shape(cursor, dx, dy);
				bool border = !fill && (Shape(cursor, dx - 1, dy) || Shape(cursor, dx + 1, dy)
					|| Shape(cursor, dx, dy - 1) || Shape(cursor, dx, dy + 1));
				image[x, y, 0] = fill ? IntColor.White : border ? IntColor.Black : IntColor.Zero;
			}
		}
		return image;
	}

	private static bool Shape(OSCursor cursor, int x, int y)
	{
		bool center = x * x + y * y <= 4;
		return cursor switch
		{
			OSCursor.PanEast => center || Arrow(x, y, East),
			OSCursor.PanNE => center || Arrow(x, y, North + East),
			OSCursor.PanNorth => center || Arrow(x, y, North),
			OSCursor.PanNW => center || Arrow(x, y, North + West),
			OSCursor.PanSE => center || Arrow(x, y, South + East),
			OSCursor.PanSouth => center || Arrow(x, y, South),
			OSCursor.PanSW => center || Arrow(x, y, South + West),
			OSCursor.PanWest => center || Arrow(x, y, West),
			OSCursor.NoMove2D => center || Arrow(x, y, North) || Arrow(x, y, South) || Arrow(x, y, East) || Arrow(x, y, West),
			OSCursor.NoMoveHorizontal => center || Arrow(x, y, East) || Arrow(x, y, West),
			OSCursor.NoMoveVertical => center || Arrow(x, y, North) || Arrow(x, y, South),
			OSCursor.HorizontalSplit => (y == 0 && Math.Abs(x) <= 7) || Arrow(x, y, North) || Arrow(x, y, South),
			OSCursor.VerticalSplit => (x == 0 && Math.Abs(y) <= 7) || Arrow(x, y, East) || Arrow(x, y, West),
			OSCursor.UpArrow => (Math.Abs(x) <= 1 && y is >= -6 and <= 6) || Arrow(x, y, North),
			OSCursor.Help => Help(x + Center, y + Center),
			_ => throw new ArgumentOutOfRangeException(nameof(cursor))
		};
	}

	private static bool Arrow(int x, int y, IntVector2 direction)
	{
		float inverseLength = direction.X == 0 || direction.Y == 0 ? 1 : 0.707107f;
		float along = (x * direction.X + y * direction.Y) * inverseLength;
		float across = Math.Abs(x * direction.Y - y * direction.X) * inverseLength;
		return (along is >= 4 and <= 7 && across <= 1)
			|| (along is >= 6 and <= 10 && across <= (10 - along) + 0.5f);
	}

	private static bool Help(int x, int y)
	{
		// Pointer plus a question mark, with the pointer tip at the active pixel.
		int pointerRow = y - 2;
		bool pointer = pointerRow is >= 0 and <= 10 && x >= 2
			&& x <= 2 + Math.Min(pointerRow, 6) && x + y <= 16;
		bool pointerTail = y is >= 10 and <= 14 && x == 3 + (y - 9) / 2;
		return pointer || pointerTail || (x is >= 13 and <= 17 && y == 5)
			|| ((x == 12 || x == 18) && y == 6) || (x == 18 && y is 7 or 8)
			|| (x is >= 15 and <= 17 && y == 9) || (x == 15 && y is 10 or 13);
	}
}
