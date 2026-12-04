using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Performs a simple value-diffusion operation for a single type of statuses on a ship.
/// </summary>
internal class StatusDiffuser
{
	private struct InputCell
	{
		public readonly StatusList<IntVector2>? List;

		public readonly Part? Part;

		public readonly AdjacencyFlags AllowedContiguity;

		public readonly StatusType.DiffusionSpeedFactors SpeedFactors;

		public readonly float Value;

		public readonly int? SourcePlayerIndex;

		public InputCell(StatusList<IntVector2>? list, Part? part, float basisValue, StatusType.DiffusionSpeedFactors speedFactors)
		{
			List = list;
			Part = part;
			AllowedContiguity = part?.Rules.GetAllowedContiguity(part.Rotation, part.FlipX) ?? AdjacencyFlags.Sides;
			SpeedFactors = speedFactors;
			Value = ((List != null && List.Count == 1) ? List[0].Value : basisValue);
			StatusList<IntVector2>? list2 = List;
			SourcePlayerIndex = ((list2 != null && list2.Count > 0) ? List[0].SourcePlayerIndex : ((int?)null));
		}
	}

	private record struct CellOutput(float Delta, int? SourcePlayerIndex);

	private const int CELL_COUNT = 5;

	private readonly IStatusStore<IntVector2> _statusStore;

	private readonly StatusBoundsTracker _boundsTracker;

	private InputCell[] _inputs = Array.Empty<InputCell>();

	private int _inputCount;

	private readonly List<CellOutput> _outputDeltas = new List<CellOutput>();

	private IntRect _lastBounds;

	public StatusType StatusType { get; }

	/// <summary>
	/// Invoked after application of diffusion values.
	/// </summary>
	public event EventHandler<StatusDiffusionArgs>? StatusesDiffused;

	public StatusDiffuser(StatusType statusType, IStatusStore<IntVector2> statusStore, StatusBoundsTracker boundsTracker)
	{
		StatusType = statusType;
		_statusStore = statusStore;
		_boundsTracker = boundsTracker;
	}

	/// <summary>
	/// Calculates and applies diffusion of status values for all of a ship's statuses of a single <see cref="P:Cosmoteer.Ships.Statuses.Subhandlers.StatusDiffuser.StatusType" />,
	/// according to its <see cref="T:Cosmoteer.Ships.Statuses.StatusType.DiffusionRules" />.
	/// </summary>
	public void PerformDiffusion()
	{
		if (_boundsTracker.Bounds.Area != 0)
		{
			PrepareLists();
			int totalCount = _inputCount;
			FastParallel.For(0, totalCount, _Diffuse, null, copyStackData: false, null, "PerformDiffusion");
			ApplyDiffusedValues();
		}
		void _Diffuse(int start, int end, object? _)
		{
			for (int i = start; i < end; i++)
			{
				DiffuseCell(i, _lastBounds.Width, _lastBounds.Height);
			}
		}
	}

	/// <summary>
	/// Calculate the output of diffusion for the cell at "<paramref name="index" />".
	/// </summary>
	private void DiffuseCell(int index, int boundsWidth, int boundsHeight)
	{
		IntVector2 index2D = SplitIndex(index);
		InputCell input = _inputs[index];
		if (input.Part != null)
		{
			float totalDelta = 0f;
			int? sourcePlayerIndex = input.SourcePlayerIndex;
			if (TryGetLeftNeighbour(index, index2D, out var leftIndex))
			{
				totalDelta += GetNeighbourDelta(in input, leftIndex, AdjacencyFlags.Left, AdjacencyFlags.Right, ref sourcePlayerIndex);
			}
			if (TryGetRightNeighbour(index, index2D, boundsWidth, out var rightIndex))
			{
				totalDelta += GetNeighbourDelta(in input, rightIndex, AdjacencyFlags.Right, AdjacencyFlags.Left, ref sourcePlayerIndex);
			}
			if (TryGetTopNeighbour(index, index2D, boundsWidth, out var topIndex))
			{
				totalDelta += GetNeighbourDelta(in input, topIndex, AdjacencyFlags.Top, AdjacencyFlags.Bottom, ref sourcePlayerIndex);
			}
			if (TryGetBottomNeighbour(index, index2D, boundsWidth, boundsHeight, out var bottomIndex))
			{
				totalDelta += GetNeighbourDelta(in input, bottomIndex, AdjacencyFlags.Bottom, AdjacencyFlags.Top, ref sourcePlayerIndex);
			}
			totalDelta += GetSelfOccupancyDelta(in input, index, ToLocation(index));
			_outputDeltas[index] = new CellOutput(totalDelta, sourcePlayerIndex);
		}
	}

	private bool CanSkipContiguityCheck(in InputCell a, in InputCell b)
	{
		if (StatusType.Diffusion.UseContiguity && a.Part != null && b.Part != null)
		{
			return a.Part == b.Part;
		}
		return true;
	}

	private static bool AreContiguous(in InputCell a, in InputCell b, AdjacencyFlags direction, AdjacencyFlags antiDirection)
	{
		if ((a.AllowedContiguity & direction) != 0)
		{
			return (b.AllowedContiguity & antiDirection) != 0;
		}
		return false;
	}

	/// <summary>
	/// Returns any additional 'dissipation' delta for cells with fractional part occupancy.
	/// </summary>
	private float GetSelfOccupancyDelta(in InputCell input, int index, IntVector2 cellLocation)
	{
		float occupancy = input.Part?.Rules.GetPhysicalOccupancyInCell(cellLocation, input.Part.Location, input.Part.Rotation, input.Part.FlipX) ?? 0f;
		if (occupancy <= 0f)
		{
			return 0f;
		}
		float inverseOccupancy = 1f - occupancy;
		float basis = StatusType.Diffusion.Basis;
		float factor = StatusType.Diffusion.EmptyCellSpeedFactor * inverseOccupancy;
		float maxDelta = (basis - input.Value) / 5f;
		return maxDelta * factor;
	}

	private float GetNeighbourDelta(in InputCell input, int neighbourIndex, AdjacencyFlags direction, AdjacencyFlags antiDirection, ref int? sourcePlayerIndex)
	{
		InputCell neighbour = _inputs[neighbourIndex];
		if (!CanSkipContiguityCheck(in input, in neighbour) && !AreContiguous(in input, in neighbour, direction, antiDirection))
		{
			return 0f;
		}
		float maxDelta = (neighbour.Value - input.Value) / 5f;
		float minDelta;
		float factor;
		if (neighbour.Part == null)
		{
			factor = StatusType.Diffusion.EmptyCellSpeedFactor * input.SpeedFactors.Empty;
			minDelta = 0f;
		}
		else
		{
			factor = StatusType.Diffusion.SpeedFactor;
			float averageFactor = (input.SpeedFactors.Occupied + neighbour.SpeedFactors.Occupied) / 2f;
			factor *= averageFactor;
			minDelta = StatusType.Diffusion.MinDeltaThreshold;
		}
		float scaledDelta = maxDelta * Mathx.Clamp01(factor);
		float delta = ((Mathx.Abs(scaledDelta) < minDelta) ? 0f : scaledDelta);
		int? num = sourcePlayerIndex;
		if (!num.HasValue)
		{
			sourcePlayerIndex = ((delta > 0f) ? neighbour.SourcePlayerIndex : ((int?)null));
		}
		return delta;
	}

	private static bool TryGetLeftNeighbour(int index, IntVector2 index2D, out int neighbourIndex)
	{
		neighbourIndex = index - 1;
		return index2D.X > 0;
	}

	private static bool TryGetRightNeighbour(int index, IntVector2 index2D, int width, out int neighbourIndex)
	{
		neighbourIndex = index + 1;
		return index2D.X < width - 1;
	}

	private static bool TryGetTopNeighbour(int index, IntVector2 index2D, int width, out int neighbourIndex)
	{
		neighbourIndex = index - width;
		return index2D.Y > 0;
	}

	private static bool TryGetBottomNeighbour(int index, IntVector2 index2D, int width, int height, out int neighbourIndex)
	{
		neighbourIndex = index + width;
		return index2D.Y < height - 1;
	}

	/// <summary>
	/// Apply the calculated diffusion values to the ship, creating or modifying statuses as necessary.
	/// </summary>
	private void ApplyDiffusedValues()
	{
		TempList<StatusDiffusionArgs.ModifiedStatus> modifiedValues = TempList<StatusDiffusionArgs.ModifiedStatus>.Alloc();
		TempList<StatusDiffusionArgs.CreatedStatus> createdStatuses;
		try
		{
			createdStatuses = TempList<StatusDiffusionArgs.CreatedStatus>.Alloc();
			try
			{
				for (int i = 0; i < _outputDeltas.Count; i++)
				{
					CellOutput output = _outputDeltas[i];
					if (output.Delta.Equals(0f))
					{
						continue;
					}
					InputCell input = _inputs[i];
					IntVector2 cell = ToLocation(i);
					if (_TryGetOrCreateStatusList(in input, cell, out var statusList, out var listCreated))
					{
						float newValue = input.Value + output.Delta;
						if (statusList.Count == 0)
						{
							_CreateStatusIfValid(statusList, cell, newValue, listCreated, output.SourcePlayerIndex);
						}
						else
						{
							_ModifyStatus(statusList, newValue, output);
						}
					}
				}
				StatusesDiffused?.Invoke(this, new StatusDiffusionArgs(modifiedValues, createdStatuses));
			}
			finally
			{
				if (createdStatuses != null)
				{
					((IDisposable)createdStatuses).Dispose();
				}
			}
		}
		finally
		{
			if (modifiedValues != null)
			{
				((IDisposable)modifiedValues).Dispose();
			}
		}
		void _CreateStatusIfValid(StatusList<IntVector2> statusList2, IntVector2 location, float value, bool statusListConstructed, int? sourcePlayerIndex)
		{
			if (!StatusType.RemoveAtMinValue || !value.Equals(StatusType.ValueClampRange.Min))
			{
				Status<IntVector2> createdStatus = new Status<IntVector2>(location, _boundsTracker.Ship.Sim.LogicalTime, -1f, value)
				{
					SourcePlayerIndex = sourcePlayerIndex
				};
				statusList2.Add(createdStatus);
				createdStatuses.Add(new StatusDiffusionArgs.CreatedStatus(statusList2, createdStatus, statusListConstructed));
			}
		}
		void _ModifyStatus(StatusList<IntVector2> statusList2, float value, CellOutput cellOutput)
		{
			Status<IntVector2> status = statusList2[0];
			float oldValue = status.Value;
			status.Value = value;
			if (cellOutput.SourcePlayerIndex.HasValue && (!status.SourcePlayerIndex.HasValue || Mathx.Abs(cellOutput.Delta) > oldValue))
			{
				status.SourcePlayerIndex = cellOutput.SourcePlayerIndex;
			}
			modifiedValues.Add(new StatusDiffusionArgs.ModifiedStatus(statusList2, status, oldValue));
		}
		bool _TryGetOrCreateStatusList(in InputCell reference, IntVector2 intVector, [NotNullWhen(true)] out StatusList<IntVector2>? reference2, out bool created)
		{
			created = reference.List == null;
			reference2 = null;
			if (created && !StatusType.Filter.Validate(_boundsTracker.Ship, intVector, reference.Part))
			{
				return false;
			}
			reference2 = reference.List ?? _statusStore.GetOrCreateStatusList(intVector);
			return true;
		}
	}

	private void PrepareLists()
	{
		_lastBounds = _boundsTracker.Bounds.Inflate(1);
		int count = (_inputCount = _lastBounds.Area);
		_EnsureInputCapacity(count);
		_outputDeltas.Clear();
		_outputDeltas.EnsureCapacity(count);
		_outputDeltas.AddRange(Enumerable.Repeat(new CellOutput(0f, null), count));
		FastParallel.For(0, count, _SetupIndices, null, copyStackData: false, null, "PrepareLists");
		void _EnsureInputCapacity(int capacity)
		{
			if (_inputs.Length < capacity)
			{
				int newCapacity = ((_inputs.Length != 0) ? (_inputs.Length * 2) : 32);
				if (newCapacity < capacity)
				{
					newCapacity = capacity;
				}
				_inputs = new InputCell[newCapacity];
			}
		}
		void _SetupIndices(int start, int end, object? _)
		{
			for (int i = start; i < end; i++)
			{
				IntVector2 cell = ToLocation(i);
				Part part = _boundsTracker.Ship.Parts[cell];
				if (part == null || !StatusType.Diffusion.PartSpeedFactors.TryGetValue(part.Rules.ID, out var speedFactors))
				{
					speedFactors = Cosmoteer.Ships.Statuses.StatusType.DiffusionSpeedFactors.Default;
				}
				_inputs[i] = new InputCell(_statusStore.GetStatusList(cell), part, StatusType.Diffusion.Basis, speedFactors);
			}
		}
	}

	/// <summary>
	/// Returns the ship-relative location of an index.
	/// </summary>
	/// <param name="index"></param>
	/// <returns></returns>
	private IntVector2 ToLocation(int index)
	{
		return SplitIndex(index) + _lastBounds.Location;
	}

	/// <summary>
	/// Returns the 2D form of a 1D index.
	/// </summary>
	private IntVector2 SplitIndex(int index)
	{
		return new IntVector2(index % _lastBounds.Width, index / _lastBounds.Width);
	}
}
