using System.Collections.Generic;
using System.Numerics;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Common.Decomposition;
using Halfling.Physics2D.Common.PolygonManipulation;
using Halfling.Physics2D.Dynamics;

namespace Halfling.Physics2D.Common.TextureTools;

/// <summary>
/// Simple class to maintain a terrain. It can keep track
/// </summary>
public class Terrain
{
	/// <summary>
	/// World to manage terrain in.
	/// </summary>
	public World World;

	/// <summary>
	/// Center of terrain in world units.
	/// </summary>
	public Vector2 Center;

	/// <summary>
	/// Width of terrain in world units.
	/// </summary>
	public float Width;

	/// <summary>
	/// Height of terrain in world units.
	/// </summary>
	public float Height;

	/// <summary>
	/// Points per each world unit used to define the terrain in the point cloud.
	/// </summary>
	public int PointsPerUnit;

	/// <summary>
	/// Points per cell.
	/// </summary>
	public int CellSize;

	/// <summary>
	/// Points per sub cell.
	/// </summary>
	public int SubCellSize;

	/// <summary>
	/// Number of iterations to perform in the Marching Squares algorithm.
	/// Note: More then 3 has almost no effect on quality.
	/// </summary>
	public int Iterations = 2;

	/// <summary>
	/// Decomposer to use when regenerating terrain. Can be changed on the fly without consequence.
	/// Note: Some decomposerers are unstable.
	/// </summary>
	public TriangulationAlgorithm Decomposer;

	/// <summary>
	/// Point cloud defining the terrain.
	/// </summary>
	private sbyte[,] _terrainMap;

	/// <summary>
	/// Generated bodies.
	/// </summary>
	private List<Body>[,] _bodyMap;

	private float _localWidth;

	private float _localHeight;

	private int _xnum;

	private int _ynum;

	private AABB _dirtyArea;

	private Vector2 _topLeft;

	/// <summary>
	/// Creates a new terrain.
	/// </summary>
	/// <param name="world">The World</param>
	/// <param name="area">The area of the terrain.</param>
	public Terrain(World world, AABB area)
	{
		World = world;
		Width = area.Width;
		Height = area.Height;
		Center = area.Center;
	}

	/// <summary>
	/// Creates a new terrain
	/// </summary>
	/// <param name="world">The World</param>
	/// <param name="position">The position (center) of the terrain.</param>
	/// <param name="width">The width of the terrain.</param>
	/// <param name="height">The height of the terrain.</param>
	public Terrain(World world, Vector2 position, float width, float height)
	{
		World = world;
		Width = width;
		Height = height;
		Center = position;
	}

	/// <summary>
	/// Initialize the terrain for use.
	/// </summary>
	public void Initialize()
	{
		_topLeft = new Vector2(Center.X - Width * 0.5f, Center.Y - (0f - Height) * 0.5f);
		_localWidth = Width * (float)PointsPerUnit;
		_localHeight = Height * (float)PointsPerUnit;
		_terrainMap = new sbyte[(int)_localWidth + 1, (int)_localHeight + 1];
		for (int x = 0; (float)x < _localWidth; x++)
		{
			for (int y = 0; (float)y < _localHeight; y++)
			{
				_terrainMap[x, y] = 1;
			}
		}
		_xnum = (int)(_localWidth / (float)CellSize);
		_ynum = (int)(_localHeight / (float)CellSize);
		_bodyMap = new List<Body>[_xnum, _ynum];
		_dirtyArea = new AABB(new Vector2(float.MaxValue, float.MaxValue), new Vector2(float.MinValue, float.MinValue));
	}

	/// <summary>
	/// Apply the specified texture data to the terrain.
	/// </summary>
	/// <param name="data"></param>
	/// <param name="offset"></param>
	public void ApplyData(sbyte[,] data, Vector2 offset = default(Vector2))
	{
		for (int x = 0; x < data.GetUpperBound(0); x++)
		{
			for (int y = 0; y < data.GetUpperBound(1); y++)
			{
				if ((float)x + offset.X >= 0f && (float)x + offset.X < _localWidth && (float)y + offset.Y >= 0f && (float)y + offset.Y < _localHeight)
				{
					_terrainMap[(int)((float)x + offset.X), (int)((float)y + offset.Y)] = data[x, y];
				}
			}
		}
		RemoveOldData(0, _xnum, 0, _ynum);
	}

	/// <summary>
	/// Modify a single point in the terrain.
	/// </summary>
	/// <param name="location">World location to modify. Automatically clipped.</param>
	/// <param name="value">-1 = inside terrain, 1 = outside terrain</param>
	public void ModifyTerrain(Vector2 location, sbyte value)
	{
		Vector2 p = location - _topLeft;
		p.X = p.X * _localWidth / Width;
		p.Y = p.Y * (0f - _localHeight) / Height;
		if (p.X >= 0f && p.X < _localWidth && p.Y >= 0f && p.Y < _localHeight)
		{
			_terrainMap[(int)p.X, (int)p.Y] = value;
			if (p.X < _dirtyArea.LowerBound.X)
			{
				_dirtyArea.LowerBound.X = p.X;
			}
			if (p.X > _dirtyArea.UpperBound.X)
			{
				_dirtyArea.UpperBound.X = p.X;
			}
			if (p.Y < _dirtyArea.LowerBound.Y)
			{
				_dirtyArea.LowerBound.Y = p.Y;
			}
			if (p.Y > _dirtyArea.UpperBound.Y)
			{
				_dirtyArea.UpperBound.Y = p.Y;
			}
		}
	}

	/// <summary>
	/// Regenerate the terrain.
	/// </summary>
	public void RegenerateTerrain()
	{
		int xStart = (int)(_dirtyArea.LowerBound.X / (float)CellSize);
		if (xStart < 0)
		{
			xStart = 0;
		}
		int xEnd = (int)(_dirtyArea.UpperBound.X / (float)CellSize) + 1;
		if (xEnd > _xnum)
		{
			xEnd = _xnum;
		}
		int yStart = (int)(_dirtyArea.LowerBound.Y / (float)CellSize);
		if (yStart < 0)
		{
			yStart = 0;
		}
		int yEnd = (int)(_dirtyArea.UpperBound.Y / (float)CellSize) + 1;
		if (yEnd > _ynum)
		{
			yEnd = _ynum;
		}
		RemoveOldData(xStart, xEnd, yStart, yEnd);
		_dirtyArea = new AABB(new Vector2(float.MaxValue, float.MaxValue), new Vector2(float.MinValue, float.MinValue));
	}

	private void RemoveOldData(int xStart, int xEnd, int yStart, int yEnd)
	{
		for (int x = xStart; x < xEnd; x++)
		{
			for (int y = yStart; y < yEnd; y++)
			{
				if (_bodyMap[x, y] != null)
				{
					for (int i = 0; i < _bodyMap[x, y].Count; i++)
					{
						World.Remove(_bodyMap[x, y][i]);
					}
				}
				_bodyMap[x, y] = null;
				GenerateTerrain(x, y);
			}
		}
	}

	private void GenerateTerrain(int gx, int gy)
	{
		float ax = gx * CellSize;
		float ay = gy * CellSize;
		List<Vertices> polys = MarchingSquares.DetectSquares(new AABB(new Vector2(ax, ay), new Vector2(ax + (float)CellSize, ay + (float)CellSize)), SubCellSize, SubCellSize, _terrainMap, Iterations, combine: true);
		if (polys.Count == 0)
		{
			return;
		}
		_bodyMap[gx, gy] = new List<Body>();
		Vector2 scale = new Vector2(1f / (float)PointsPerUnit, 1f / (float)(-PointsPerUnit));
		foreach (Vertices item in polys)
		{
			item.Scale(ref scale);
			item.Translate(ref _topLeft);
			Vertices simplified = SimplifyTools.CollinearSimplify(item);
			List<Vertices> decompPolys = Triangulate.ConvexPartition(simplified, Decomposer);
			foreach (Vertices poly in decompPolys)
			{
				if (poly.Count > 2)
				{
					_bodyMap[gx, gy].Add(World.CreatePolygon(poly, 1f));
				}
			}
		}
	}
}
