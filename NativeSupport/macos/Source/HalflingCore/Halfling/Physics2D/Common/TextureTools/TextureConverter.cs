using System;
using System.Collections.Generic;
using System.Numerics;
using Halfling.Geometry;

namespace Halfling.Physics2D.Common.TextureTools;

public sealed class TextureConverter
{
	private const int ClosepixelsLength = 8;

	/// <summary>
	/// This array is ment to be readonly.
	/// It's not because it is accessed very frequently.
	/// </summary>
	private static int[,] _closePixels = new int[8, 2]
	{
		{ -1, -1 },
		{ 0, -1 },
		{ 1, -1 },
		{ 1, 0 },
		{ 1, 1 },
		{ 0, 1 },
		{ -1, 1 },
		{ -1, 0 }
	};

	private uint[] _data;

	private int _dataLength;

	private int _width;

	private int _height;

	private VerticesDetectionType _polygonDetectionType;

	private uint _alphaTolerance;

	private float _hullTolerance;

	private bool _holeDetection;

	private bool _multipartDetection;

	private Matrix _transform = Matrix.Identity;

	private int _tempIsSolidX;

	private int _tempIsSolidY;

	/// <summary>
	/// Get or set the polygon detection type.
	/// </summary>
	public VerticesDetectionType PolygonDetectionType
	{
		get
		{
			return _polygonDetectionType;
		}
		set
		{
			_polygonDetectionType = value;
		}
	}

	/// <summary>
	/// Will detect texture 'holes' if set to true. Slows down the detection. Default is false.
	/// </summary>
	public bool HoleDetection
	{
		get
		{
			return _holeDetection;
		}
		set
		{
			_holeDetection = value;
		}
	}

	/// <summary>
	/// Will detect texture multiple 'solid' isles if set to true. Slows down the detection. Default is false.
	/// </summary>
	public bool MultipartDetection
	{
		get
		{
			return _multipartDetection;
		}
		set
		{
			_multipartDetection = value;
		}
	}

	/// <summary>
	/// Will optimize the vertex positions along the interpolated normal between two edges about a half pixel (post processing). Default is false.
	/// </summary>
	public bool PixelOffsetOptimization
	{
		get
		{
			return field;
		}
		set;
	}

	/// <summary>
	/// Can be used for scaling.
	/// </summary>
	public Matrix Transform
	{
		get
		{
			return _transform;
		}
		set
		{
			_transform = value;
		}
	}

	/// <summary>
	/// Alpha (coverage) tolerance. Default is 20: Every pixel with a coverage value equal or greater to 20 will be counts as solid.
	/// </summary>
	public byte AlphaTolerance
	{
		get
		{
			return (byte)(_alphaTolerance >> 24);
		}
		set
		{
			_alphaTolerance = (uint)(value << 24);
		}
	}

	/// <summary>
	/// Default is 1.5f.
	/// </summary>
	public float HullTolerance
	{
		get
		{
			return _hullTolerance;
		}
		set
		{
			if (value > 4f)
			{
				_hullTolerance = 4f;
			}
			else if (value < 0.9f)
			{
				_hullTolerance = 0.9f;
			}
			else
			{
				_hullTolerance = value;
			}
		}
	}

	public TextureConverter()
	{
		Initialize(null, null, null, null, null, null, null, null);
	}

	public TextureConverter(byte? alphaTolerance, float? hullTolerance, bool? holeDetection, bool? multipartDetection, bool? pixelOffsetOptimization, Matrix? transform)
	{
		Initialize(null, null, alphaTolerance, hullTolerance, holeDetection, multipartDetection, pixelOffsetOptimization, transform);
	}

	public TextureConverter(uint[] data, int width)
	{
		Initialize(data, width, null, null, null, null, null, null);
	}

	public TextureConverter(uint[] data, int width, byte? alphaTolerance, float? hullTolerance, bool? holeDetection, bool? multipartDetection, bool? pixelOffsetOptimization, Matrix? transform)
	{
		Initialize(data, width, alphaTolerance, hullTolerance, holeDetection, multipartDetection, pixelOffsetOptimization, transform);
	}

	private void Initialize(uint[] data, int? width, byte? alphaTolerance, float? hullTolerance, bool? holeDetection, bool? multipartDetection, bool? pixelOffsetOptimization, Matrix? transform)
	{
		if (data != null && !width.HasValue)
		{
			throw new ArgumentNullException("width", "'width' can't be null if 'data' is set.");
		}
		if (data == null && width.HasValue)
		{
			throw new ArgumentNullException("data", "'data' can't be null if 'width' is set.");
		}
		if (data != null && width.HasValue)
		{
			SetTextureData(data, width.Value);
		}
		if (alphaTolerance.HasValue)
		{
			AlphaTolerance = alphaTolerance.Value;
		}
		else
		{
			AlphaTolerance = 20;
		}
		if (hullTolerance.HasValue)
		{
			HullTolerance = hullTolerance.Value;
		}
		else
		{
			HullTolerance = 1.5f;
		}
		if (holeDetection.HasValue)
		{
			HoleDetection = holeDetection.Value;
		}
		else
		{
			HoleDetection = false;
		}
		if (multipartDetection.HasValue)
		{
			MultipartDetection = multipartDetection.Value;
		}
		else
		{
			MultipartDetection = false;
		}
		if (pixelOffsetOptimization.HasValue)
		{
			PixelOffsetOptimization = pixelOffsetOptimization.Value;
		}
		else
		{
			PixelOffsetOptimization = false;
		}
		if (transform.HasValue)
		{
			Transform = transform.Value;
		}
		else
		{
			Transform = Matrix.Identity;
		}
	}

	private void SetTextureData(uint[] data, int width)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data", "'data' can't be null.");
		}
		if (data.Length < 4)
		{
			throw new ArgumentOutOfRangeException("data", "'data' length can't be less then 4. Your texture must be at least 2 x 2 pixels in size.");
		}
		if (width < 2)
		{
			throw new ArgumentOutOfRangeException("width", "'width' can't be less then 2. Your texture must be at least 2 x 2 pixels in size.");
		}
		if (data.Length % width != 0)
		{
			throw new ArgumentException("'width' has an invalid value.");
		}
		_data = data;
		_dataLength = _data.Length;
		_width = width;
		_height = _dataLength / width;
	}

	/// <summary>
	/// Detects the vertices of the supplied texture data. (PolygonDetectionType.Integrated)
	/// </summary>
	/// <param name="data">The texture data.</param>
	/// <param name="width">The texture width.</param>
	/// <returns></returns>
	public static Vertices DetectVertices(uint[] data, int width)
	{
		TextureConverter tc = new TextureConverter(data, width);
		List<Vertices> detectedVerticesList = tc.DetectVertices();
		return detectedVerticesList[0];
	}

	/// <summary>
	/// Detects the vertices of the supplied texture data.
	/// </summary>
	/// <param name="data">The texture data.</param>
	/// <param name="width">The texture width.</param>
	/// <param name="holeDetection">if set to <c>true</c> it will perform hole detection.</param>
	/// <returns></returns>
	public static Vertices DetectVertices(uint[] data, int width, bool holeDetection)
	{
		TextureConverter tc = new TextureConverter(data, width)
		{
			HoleDetection = holeDetection
		};
		List<Vertices> detectedVerticesList = tc.DetectVertices();
		return detectedVerticesList[0];
	}

	/// <summary>
	/// Detects the vertices of the supplied texture data.
	/// </summary>
	/// <param name="data">The texture data.</param>
	/// <param name="width">The texture width.</param>
	/// <param name="holeDetection">if set to <c>true</c> it will perform hole detection.</param>
	/// <param name="hullTolerance">The hull tolerance.</param>
	/// <param name="alphaTolerance">The alpha tolerance.</param>
	/// <param name="multiPartDetection">if set to <c>true</c> it will perform multi part detection.</param>
	/// <returns></returns>
	public static List<Vertices> DetectVertices(uint[] data, int width, float hullTolerance, byte alphaTolerance, bool multiPartDetection, bool holeDetection)
	{
		TextureConverter tc = new TextureConverter(data, width)
		{
			HullTolerance = hullTolerance,
			AlphaTolerance = alphaTolerance,
			MultipartDetection = multiPartDetection,
			HoleDetection = holeDetection
		};
		List<Vertices> detectedVerticesList = tc.DetectVertices();
		List<Vertices> result = new List<Vertices>();
		for (int i = 0; i < detectedVerticesList.Count; i++)
		{
			result.Add(detectedVerticesList[i]);
		}
		return result;
	}

	public List<Vertices> DetectVertices()
	{
		if (_data == null)
		{
			throw new Exception("'_data' can't be null. You have to use SetTextureData(uint[] data, int width) before calling this method.");
		}
		if (_data.Length < 4)
		{
			throw new Exception("'_data' length can't be less then 4. Your texture must be at least 2 x 2 pixels in size. You have to use SetTextureData(uint[] data, int width) before calling this method.");
		}
		if (_width < 2)
		{
			throw new Exception("'_width' can't be less then 2. Your texture must be at least 2 x 2 pixels in size. You have to use SetTextureData(uint[] data, int width) before calling this method.");
		}
		if (_data.Length % _width != 0)
		{
			throw new Exception("'_width' has an invalid value. You have to use SetTextureData(uint[] data, int width) before calling this method.");
		}
		List<Vertices> detectedPolygons = new List<Vertices>();
		System.Numerics.Vector2? holeEntrance = null;
		System.Numerics.Vector2? polygonEntrance = null;
		List<System.Numerics.Vector2> blackList = new List<System.Numerics.Vector2>();
		bool searchOn;
		do
		{
			Vertices polygon;
			if (detectedPolygons.Count == 0)
			{
				polygon = new Vertices(CreateSimplePolygon(System.Numerics.Vector2.Zero, System.Numerics.Vector2.Zero));
				if (polygon.Count > 2)
				{
					polygonEntrance = GetTopMostVertex(polygon);
				}
			}
			else
			{
				if (!polygonEntrance.HasValue)
				{
					break;
				}
				polygon = new Vertices(CreateSimplePolygon(polygonEntrance.Value, new System.Numerics.Vector2(polygonEntrance.Value.X - 1f, polygonEntrance.Value.Y)));
			}
			searchOn = false;
			if (polygon.Count > 2)
			{
				if (_holeDetection)
				{
					while (true)
					{
						holeEntrance = SearchHoleEntrance(polygon, holeEntrance);
						if (!holeEntrance.HasValue || blackList.Contains(holeEntrance.Value))
						{
							break;
						}
						blackList.Add(holeEntrance.Value);
						Vertices holePolygon = CreateSimplePolygon(holeEntrance.Value, new System.Numerics.Vector2(holeEntrance.Value.X + 1f, holeEntrance.Value.Y));
						if (holePolygon == null || holePolygon.Count <= 2)
						{
							continue;
						}
						switch (_polygonDetectionType)
						{
						case VerticesDetectionType.Integrated:
						{
							holePolygon.Add(holePolygon[0]);
							if (SplitPolygonEdge(polygon, holeEntrance.Value, out var _, out var vertex2Index))
							{
								polygon.InsertRange(vertex2Index, holePolygon);
							}
							break;
						}
						case VerticesDetectionType.Separated:
							if (polygon.Holes == null)
							{
								polygon.Holes = new List<Vertices>();
							}
							polygon.Holes.Add(holePolygon);
							break;
						}
					}
				}
				detectedPolygons.Add(polygon);
			}
			if ((_multipartDetection || polygon.Count <= 2) && SearchNextHullEntrance(detectedPolygons, polygonEntrance.Value, out polygonEntrance))
			{
				searchOn = true;
			}
		}
		while (searchOn);
		if (detectedPolygons == null || (detectedPolygons != null && detectedPolygons.Count == 0))
		{
			throw new Exception("Couldn't detect any vertices.");
		}
		if (PolygonDetectionType == VerticesDetectionType.Separated)
		{
			ApplyTriangulationCompatibleWinding(ref detectedPolygons);
		}
		if (_transform != Matrix.Identity)
		{
			ApplyTransform(ref detectedPolygons);
		}
		return detectedPolygons;
	}

	private void ApplyTriangulationCompatibleWinding(ref List<Vertices> detectedPolygons)
	{
		for (int i = 0; i < detectedPolygons.Count; i++)
		{
			detectedPolygons[i].Reverse();
			if (detectedPolygons[i].Holes != null && detectedPolygons[i].Holes.Count > 0)
			{
				for (int j = 0; j < detectedPolygons[i].Holes.Count; j++)
				{
					detectedPolygons[i].Holes[j].Reverse();
				}
			}
		}
	}

	private void ApplyTransform(ref List<Vertices> detectedPolygons)
	{
		for (int i = 0; i < detectedPolygons.Count; i++)
		{
			detectedPolygons[i].Transform(ref _transform);
		}
	}

	public bool IsSolid(ref System.Numerics.Vector2 v)
	{
		_tempIsSolidX = (int)v.X;
		_tempIsSolidY = (int)v.Y;
		if (_tempIsSolidX >= 0 && _tempIsSolidX < _width && _tempIsSolidY >= 0 && _tempIsSolidY < _height)
		{
			return _data[_tempIsSolidX + _tempIsSolidY * _width] >= _alphaTolerance;
		}
		return false;
	}

	public bool IsSolid(ref int x, ref int y)
	{
		if (x >= 0 && x < _width && y >= 0 && y < _height)
		{
			return _data[x + y * _width] >= _alphaTolerance;
		}
		return false;
	}

	public bool IsSolid(ref int index)
	{
		if (index >= 0 && index < _dataLength)
		{
			return _data[index] >= _alphaTolerance;
		}
		return false;
	}

	public bool InBounds(ref System.Numerics.Vector2 coord)
	{
		if (coord.X >= 0f && coord.X < (float)_width && coord.Y >= 0f)
		{
			return coord.Y < (float)_height;
		}
		return false;
	}

	/// <summary>
	/// Function to search for an entrance point of a hole in a polygon. It searches the polygon from top to bottom between the polygon edges.
	/// </summary>
	/// <param name="polygon">The polygon to search in.</param>
	/// <param name="lastHoleEntrance">The last entrance point.</param>
	/// <returns>The next holes entrance point. Null if ther are no holes.</returns>
	private System.Numerics.Vector2? SearchHoleEntrance(Vertices polygon, System.Numerics.Vector2? lastHoleEntrance)
	{
		if (polygon == null)
		{
			throw new ArgumentNullException("'polygon' can't be null.");
		}
		if (polygon.Count < 3)
		{
			throw new ArgumentException("'polygon.MainPolygon.Count' can't be less then 3.");
		}
		int lastSolid = 0;
		int startY = ((!lastHoleEntrance.HasValue) ? ((int)GetTopMostCoord(polygon)) : ((int)lastHoleEntrance.Value.Y));
		int endY = (int)GetBottomMostCoord(polygon);
		if (startY > 0 && startY < _height && endY > 0 && endY < _height)
		{
			for (int y = startY; y <= endY; y++)
			{
				List<float> xCoords = SearchCrossingEdges(polygon, y);
				if (xCoords.Count > 1 && xCoords.Count % 2 == 0)
				{
					for (int i = 0; i < xCoords.Count; i += 2)
					{
						bool foundSolid = false;
						bool foundTransparent = false;
						for (int x = (int)xCoords[i]; x <= (int)xCoords[i + 1]; x++)
						{
							if (IsSolid(ref x, ref y))
							{
								if (!foundTransparent)
								{
									foundSolid = true;
									lastSolid = x;
								}
								if (foundSolid & foundTransparent)
								{
									System.Numerics.Vector2? entrance = new System.Numerics.Vector2(lastSolid, y);
									if (DistanceToHullAcceptable(polygon, entrance.Value, higherDetail: true))
									{
										return entrance;
									}
									entrance = null;
									break;
								}
							}
							else if (foundSolid)
							{
								foundTransparent = true;
							}
						}
					}
				}
				else
				{
					_ = xCoords.Count % 2;
				}
			}
		}
		return null;
	}

	private bool DistanceToHullAcceptableHoles(Vertices polygon, System.Numerics.Vector2 point, bool higherDetail)
	{
		if (polygon == null)
		{
			throw new ArgumentNullException("polygon", "'polygon' can't be null.");
		}
		if (polygon.Count < 3)
		{
			throw new ArgumentException("'polygon.MainPolygon.Count' can't be less then 3.");
		}
		if (DistanceToHullAcceptable(polygon, point, higherDetail))
		{
			if (polygon.Holes != null)
			{
				for (int i = 0; i < polygon.Holes.Count; i++)
				{
					if (!DistanceToHullAcceptable(polygon.Holes[i], point, higherDetail))
					{
						return false;
					}
				}
			}
			return true;
		}
		return false;
	}

	private bool DistanceToHullAcceptable(Vertices polygon, System.Numerics.Vector2 point, bool higherDetail)
	{
		if (polygon == null)
		{
			throw new ArgumentNullException("polygon", "'polygon' can't be null.");
		}
		if (polygon.Count < 3)
		{
			throw new ArgumentException("'polygon.Count' can't be less then 3.");
		}
		System.Numerics.Vector2 edgeVertex2 = polygon[polygon.Count - 1];
		if (higherDetail)
		{
			for (int i = 0; i < polygon.Count; i++)
			{
				System.Numerics.Vector2 edgeVertex3 = polygon[i];
				if (LineTools.DistanceBetweenPointAndLineSegment(ref point, ref edgeVertex3, ref edgeVertex2) <= _hullTolerance || System.Numerics.Vector2.Distance(point, edgeVertex3) <= _hullTolerance)
				{
					return false;
				}
				edgeVertex2 = polygon[i];
			}
			return true;
		}
		for (int j = 0; j < polygon.Count; j++)
		{
			System.Numerics.Vector2 edgeVertex3 = polygon[j];
			if (LineTools.DistanceBetweenPointAndLineSegment(ref point, ref edgeVertex3, ref edgeVertex2) <= _hullTolerance)
			{
				return false;
			}
			edgeVertex2 = polygon[j];
		}
		return true;
	}

	private bool InPolygon(Vertices polygon, System.Numerics.Vector2 point)
	{
		if (DistanceToHullAcceptableHoles(polygon, point, higherDetail: true))
		{
			List<float> xCoords = SearchCrossingEdgesHoles(polygon, (int)point.Y);
			if (xCoords.Count > 0 && xCoords.Count % 2 == 0)
			{
				for (int i = 0; i < xCoords.Count; i += 2)
				{
					if (xCoords[i] <= point.X && xCoords[i + 1] >= point.X)
					{
						return true;
					}
				}
			}
			return false;
		}
		return true;
	}

	private System.Numerics.Vector2? GetTopMostVertex(Vertices vertices)
	{
		float topMostValue = float.MaxValue;
		System.Numerics.Vector2? topMost = null;
		for (int i = 0; i < vertices.Count; i++)
		{
			if (topMostValue > vertices[i].Y)
			{
				topMostValue = vertices[i].Y;
				topMost = vertices[i];
			}
		}
		return topMost;
	}

	private float GetTopMostCoord(Vertices vertices)
	{
		float returnValue = float.MaxValue;
		for (int i = 0; i < vertices.Count; i++)
		{
			if (returnValue > vertices[i].Y)
			{
				returnValue = vertices[i].Y;
			}
		}
		return returnValue;
	}

	private float GetBottomMostCoord(Vertices vertices)
	{
		float returnValue = float.MinValue;
		for (int i = 0; i < vertices.Count; i++)
		{
			if (returnValue < vertices[i].Y)
			{
				returnValue = vertices[i].Y;
			}
		}
		return returnValue;
	}

	private List<float> SearchCrossingEdgesHoles(Vertices polygon, int y)
	{
		if (polygon == null)
		{
			throw new ArgumentNullException("polygon", "'polygon' can't be null.");
		}
		if (polygon.Count < 3)
		{
			throw new ArgumentException("'polygon.MainPolygon.Count' can't be less then 3.");
		}
		List<float> result = SearchCrossingEdges(polygon, y);
		if (polygon.Holes != null)
		{
			for (int i = 0; i < polygon.Holes.Count; i++)
			{
				result.AddRange(SearchCrossingEdges(polygon.Holes[i], y));
			}
		}
		result.Sort();
		return result;
	}

	/// <summary>
	/// Searches the polygon for the x coordinates of the edges that cross the specified y coordinate.
	/// </summary>
	/// <param name="polygon">Polygon to search in.</param>
	/// <param name="y">Y coordinate to check for edges.</param>
	/// <returns>Descending sorted list of x coordinates of edges that cross the specified y coordinate.</returns>
	private List<float> SearchCrossingEdges(Vertices polygon, int y)
	{
		List<float> edges = new List<float>();
		if (polygon.Count > 2)
		{
			System.Numerics.Vector2 vertex2 = polygon[polygon.Count - 1];
			for (int i = 0; i < polygon.Count; i++)
			{
				System.Numerics.Vector2 vertex3 = polygon[i];
				if (((vertex3.Y >= (float)y && vertex2.Y <= (float)y) || (vertex3.Y <= (float)y && vertex2.Y >= (float)y)) && vertex3.Y != vertex2.Y)
				{
					bool addFind = true;
					System.Numerics.Vector2 slope = vertex2 - vertex3;
					if (vertex3.Y == (float)y)
					{
						System.Numerics.Vector2 nextVertex = polygon[(i + 1) % polygon.Count];
						System.Numerics.Vector2 nextSlope = vertex3 - nextVertex;
						addFind = ((!(slope.Y > 0f)) ? (nextSlope.Y >= 0f) : (nextSlope.Y <= 0f));
					}
					if (addFind)
					{
						edges.Add(((float)y - vertex3.Y) / slope.Y * slope.X + vertex3.X);
					}
				}
				vertex2 = vertex3;
			}
		}
		edges.Sort();
		return edges;
	}

	private bool SplitPolygonEdge(Vertices polygon, System.Numerics.Vector2 coordInsideThePolygon, out int vertex1Index, out int vertex2Index)
	{
		int nearestEdgeVertex1Index = 0;
		int nearestEdgeVertex2Index = 0;
		bool edgeFound = false;
		float shortestDistance = float.MaxValue;
		bool edgeCoordFound = false;
		System.Numerics.Vector2 foundEdgeCoord = System.Numerics.Vector2.Zero;
		List<float> xCoords = SearchCrossingEdges(polygon, (int)coordInsideThePolygon.Y);
		vertex1Index = 0;
		vertex2Index = 0;
		foundEdgeCoord.Y = coordInsideThePolygon.Y;
		if (xCoords != null && xCoords.Count > 1 && xCoords.Count % 2 == 0)
		{
			for (int i = 0; i < xCoords.Count; i++)
			{
				if (xCoords[i] < coordInsideThePolygon.X)
				{
					float distance = coordInsideThePolygon.X - xCoords[i];
					if (distance < shortestDistance)
					{
						shortestDistance = distance;
						foundEdgeCoord.X = xCoords[i];
						edgeCoordFound = true;
					}
				}
			}
			if (edgeCoordFound)
			{
				shortestDistance = float.MaxValue;
				int edgeVertex2Index = polygon.Count - 1;
				for (int edgeVertex1Index = 0; edgeVertex1Index < polygon.Count; edgeVertex1Index++)
				{
					System.Numerics.Vector2 tempVector1 = polygon[edgeVertex1Index];
					System.Numerics.Vector2 tempVector2 = polygon[edgeVertex2Index];
					float distance = LineTools.DistanceBetweenPointAndLineSegment(ref foundEdgeCoord, ref tempVector1, ref tempVector2);
					if (distance < shortestDistance)
					{
						shortestDistance = distance;
						nearestEdgeVertex1Index = edgeVertex1Index;
						nearestEdgeVertex2Index = edgeVertex2Index;
						edgeFound = true;
					}
					edgeVertex2Index = edgeVertex1Index;
				}
				if (edgeFound)
				{
					System.Numerics.Vector2 slope = polygon[nearestEdgeVertex2Index] - polygon[nearestEdgeVertex1Index];
					slope = System.Numerics.Vector2.Normalize(slope);
					System.Numerics.Vector2 tempVector3 = polygon[nearestEdgeVertex1Index];
					float distance = System.Numerics.Vector2.Distance(tempVector3, foundEdgeCoord);
					vertex1Index = nearestEdgeVertex1Index;
					vertex2Index = nearestEdgeVertex1Index + 1;
					polygon.Insert(nearestEdgeVertex1Index, distance * slope + polygon[vertex1Index]);
					polygon.Insert(nearestEdgeVertex1Index, distance * slope + polygon[vertex2Index]);
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	///
	/// </summary>
	/// <param name="entrance"></param>
	/// <param name="last"></param>
	/// <returns></returns>
	private Vertices CreateSimplePolygon(System.Numerics.Vector2 entrance, System.Numerics.Vector2 last)
	{
		bool entranceFound = false;
		bool endOfHull = false;
		Vertices polygon = new Vertices(32);
		Vertices hullArea = new Vertices(32);
		Vertices endOfHullArea = new Vertices(32);
		System.Numerics.Vector2 current = System.Numerics.Vector2.Zero;
		if (entrance == System.Numerics.Vector2.Zero || !InBounds(ref entrance))
		{
			entranceFound = SearchHullEntrance(out entrance);
			if (entranceFound)
			{
				current = new System.Numerics.Vector2(entrance.X - 1f, entrance.Y);
			}
		}
		else if (IsSolid(ref entrance))
		{
			System.Numerics.Vector2 temp;
			if (IsNearPixel(ref entrance, ref last))
			{
				current = last;
				entranceFound = true;
			}
			else if (SearchNearPixels(searchingForSolidPixel: false, ref entrance, out temp))
			{
				current = temp;
				entranceFound = true;
			}
			else
			{
				entranceFound = false;
			}
		}
		if (entranceFound)
		{
			polygon.Add(entrance);
			hullArea.Add(entrance);
			System.Numerics.Vector2 next = entrance;
			while (true)
			{
				if (SearchForOutstandingVertex(hullArea, out var outstanding))
				{
					if (endOfHull)
					{
						if (endOfHullArea.Contains(outstanding))
						{
							polygon.Add(outstanding);
						}
						break;
					}
					polygon.Add(outstanding);
					hullArea.RemoveRange(0, hullArea.IndexOf(outstanding));
				}
				last = current;
				current = next;
				if (!GetNextHullPoint(ref last, ref current, out next))
				{
					break;
				}
				hullArea.Add(next);
				if (next == entrance && !endOfHull)
				{
					endOfHull = true;
					endOfHullArea.AddRange(hullArea);
					if (endOfHullArea.Contains(entrance))
					{
						endOfHullArea.Remove(entrance);
					}
				}
			}
		}
		return polygon;
	}

	private bool SearchNearPixels(bool searchingForSolidPixel, ref System.Numerics.Vector2 current, out System.Numerics.Vector2 foundPixel)
	{
		for (int i = 0; i < 8; i++)
		{
			int x = (int)current.X + _closePixels[i, 0];
			int y = (int)current.Y + _closePixels[i, 1];
			if (!searchingForSolidPixel ^ IsSolid(ref x, ref y))
			{
				foundPixel = new System.Numerics.Vector2(x, y);
				return true;
			}
		}
		foundPixel = System.Numerics.Vector2.Zero;
		return false;
	}

	private bool IsNearPixel(ref System.Numerics.Vector2 current, ref System.Numerics.Vector2 near)
	{
		for (int i = 0; i < 8; i++)
		{
			int x = (int)current.X + _closePixels[i, 0];
			int y = (int)current.Y + _closePixels[i, 1];
			if (x >= 0 && x <= _width && y >= 0 && y <= _height && x == (int)near.X && y == (int)near.Y)
			{
				return true;
			}
		}
		return false;
	}

	private bool SearchHullEntrance(out System.Numerics.Vector2 entrance)
	{
		for (int y = 0; y <= _height; y++)
		{
			for (int x = 0; x <= _width; x++)
			{
				if (IsSolid(ref x, ref y))
				{
					entrance = new System.Numerics.Vector2(x, y);
					return true;
				}
			}
		}
		entrance = System.Numerics.Vector2.Zero;
		return false;
	}

	/// <summary>
	/// Searches for the next shape.
	/// </summary>
	/// <param name="detectedPolygons">Already detected polygons.</param>
	/// <param name="start">Search start coordinate.</param>
	/// <param name="entrance">Returns the found entrance coordinate. Null if no other shapes found.</param>
	/// <returns>True if a new shape was found.</returns>
	private bool SearchNextHullEntrance(List<Vertices> detectedPolygons, System.Numerics.Vector2 start, out System.Numerics.Vector2? entrance)
	{
		bool foundTransparent = false;
		bool inPolygon = false;
		for (int i = (int)start.X + (int)start.Y * _width; i <= _dataLength; i++)
		{
			if (IsSolid(ref i))
			{
				if (!foundTransparent)
				{
					continue;
				}
				int x = i % _width;
				entrance = new System.Numerics.Vector2(x, (float)(i - x) / (float)_width);
				inPolygon = false;
				for (int polygonIdx = 0; polygonIdx < detectedPolygons.Count; polygonIdx++)
				{
					if (InPolygon(detectedPolygons[polygonIdx], entrance.Value))
					{
						inPolygon = true;
						break;
					}
				}
				if (!inPolygon)
				{
					return true;
				}
				foundTransparent = false;
			}
			else
			{
				foundTransparent = true;
			}
		}
		entrance = null;
		return false;
	}

	private bool GetNextHullPoint(ref System.Numerics.Vector2 last, ref System.Numerics.Vector2 current, out System.Numerics.Vector2 next)
	{
		int indexOfFirstPixelToCheck = GetIndexOfFirstPixelToCheck(ref last, ref current);
		for (int i = 0; i < 8; i++)
		{
			int indexOfPixelToCheck = (indexOfFirstPixelToCheck + i) % 8;
			int x = (int)current.X + _closePixels[indexOfPixelToCheck, 0];
			int y = (int)current.Y + _closePixels[indexOfPixelToCheck, 1];
			if (x >= 0 && x < _width && y >= 0 && y <= _height && IsSolid(ref x, ref y))
			{
				next = new System.Numerics.Vector2(x, y);
				return true;
			}
		}
		next = System.Numerics.Vector2.Zero;
		return false;
	}

	private bool SearchForOutstandingVertex(Vertices hullArea, out System.Numerics.Vector2 outstanding)
	{
		System.Numerics.Vector2 outstandingResult = System.Numerics.Vector2.Zero;
		bool found = false;
		if (hullArea.Count > 2)
		{
			int hullAreaLastPoint = hullArea.Count - 1;
			System.Numerics.Vector2 tempVector2 = hullArea[0];
			System.Numerics.Vector2 tempVector3 = hullArea[hullAreaLastPoint];
			for (int i = 1; i < hullAreaLastPoint; i++)
			{
				System.Numerics.Vector2 tempVector4 = hullArea[i];
				if (LineTools.DistanceBetweenPointAndLineSegment(ref tempVector4, ref tempVector2, ref tempVector3) >= _hullTolerance)
				{
					outstandingResult = hullArea[i];
					found = true;
					break;
				}
			}
		}
		outstanding = outstandingResult;
		return found;
	}

	private int GetIndexOfFirstPixelToCheck(ref System.Numerics.Vector2 last, ref System.Numerics.Vector2 current)
	{
		switch ((int)(current.X - last.X))
		{
		case 1:
			switch ((int)(current.Y - last.Y))
			{
			case 1:
				return 1;
			case 0:
				return 0;
			case -1:
				return 7;
			}
			break;
		case 0:
			switch ((int)(current.Y - last.Y))
			{
			case 1:
				return 2;
			case -1:
				return 6;
			}
			break;
		case -1:
			switch ((int)(current.Y - last.Y))
			{
			case 1:
				return 3;
			case 0:
				return 4;
			case -1:
				return 5;
			}
			break;
		}
		return 0;
	}
}
