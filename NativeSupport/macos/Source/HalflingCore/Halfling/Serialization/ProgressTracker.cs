using System;
using System.Collections.Generic;
using System.Text;
using Halfling.Pooling;

namespace Halfling.Serialization;

/// <summary>
/// Tracks the total progress of an operation, including any sub-operations it may have.
/// </summary>
public sealed class ProgressTracker : IDisposable
{
	/// <summary>
	/// An object that, when disposed, causes its ProgressTracker's EndOperation() method to be called.
	/// </summary>
	public sealed class SubOperationEnder : IDisposable
	{
		private readonly ProgressTracker _pt;

		public SubOperationEnder(ProgressTracker? pt)
		{
			if (pt == null)
			{
				throw new ArgumentNullException("pt");
			}
			_pt = pt;
		}

		public void Dispose()
		{
			_pt.EndSubOperation();
		}
	}

	/// <summary>
	/// Tracks the progress of a single sub-operation.
	/// </summary>
	private class SubOperation : IDisposable
	{
		public string? Name;

		public float StepsInParent;

		public float MaxSteps;

		public float CurSteps;

		static SubOperation()
		{
			ObjectPool<SubOperation>.Allocator = () => new SubOperation();
			ObjectPool<SubOperation>.NewBatchCount = 32;
		}

		private SubOperation()
		{
		}

		public static SubOperation Alloc(float steps, float stepsInParent, string? name)
		{
			SubOperation ret = ObjectPool<SubOperation>.Alloc();
			ret.StepsInParent = stepsInParent;
			ret.MaxSteps = steps;
			ret.Name = name;
			ret.CurSteps = 0f;
			return ret;
		}

		public void Dispose()
		{
			ObjectPool<SubOperation>.Recycle(this);
		}
	}

	private readonly List<SubOperation> _operationStack = new List<SubOperation>();

	private readonly SubOperationEnder _subOpEnder;

	/// <summary>
	/// Gets the current progress of the operation as a value between 0 and 1.
	/// </summary>
	public float CurrentProgress
	{
		get
		{
			lock (_operationStack)
			{
				if (_operationStack.Count == 0)
				{
					return 1f;
				}
				float curFactor = 1f;
				float curProgress = 0f;
				for (int i = 0; i < _operationStack.Count; i++)
				{
					SubOperation subOp = _operationStack[i];
					curFactor *= subOp.StepsInParent;
					curProgress += subOp.CurSteps / subOp.MaxSteps * curFactor;
					curFactor /= subOp.MaxSteps;
				}
				return curProgress;
			}
		}
	}

	/// <summary>
	/// Returns the name of the current sub-operation, or null if it does not have a name.
	/// </summary>
	public string? CurrentSubOperationName
	{
		get
		{
			lock (_operationStack)
			{
				List<SubOperation> operationStack = _operationStack;
				return operationStack[operationStack.Count - 1].Name;
			}
		}
	}

	/// <summary>
	/// Returns a string naming the current stack of sub-operations.
	/// </summary>
	public string CurrentSubOperationNameStack
	{
		get
		{
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				lock (_operationStack)
				{
					for (int i = 0; i < _operationStack.Count; i++)
					{
						SubOperation subOp = _operationStack[i];
						if (!string.IsNullOrEmpty(subOp.Name))
						{
							if (sb.Length > 0)
							{
								sb.Append(" / ");
							}
							sb.Append(subOp.Name);
						}
					}
				}
				return sb.ToString();
			}
		}
	}

	/// <summary>
	/// Creates a new ProgressTracker? that tracks the progress of a single operation.
	/// </summary>
	/// <param name="operationSteps">The number of "steps" it takes to complete the operation.</param>
	/// <param name="operationName">The name of the overall operation, or null if it does not have a name.</param>
	public ProgressTracker(float operationSteps = 1f, string? operationName = null)
	{
		_subOpEnder = new SubOperationEnder(this);
		_operationStack.Add(SubOperation.Alloc(operationSteps, 1f, operationName));
	}

	/// <summary>
	/// Increases the progress of the current operation or sub-operation by the specified number of steps.
	/// </summary>
	public void IncreaseProgress(float steps)
	{
		if (steps < 0f || float.IsNaN(steps) || float.IsInfinity(steps))
		{
			throw new ArgumentOutOfRangeException("steps");
		}
		lock (_operationStack)
		{
			if (_operationStack.Count == 0)
			{
				throw new InvalidOperationException("The root operation has been completed and can no longer be progressed.");
			}
			List<SubOperation> operationStack = _operationStack;
			SubOperation subOp = operationStack[operationStack.Count - 1];
			subOp.CurSteps = Mathx.Clamp(subOp.CurSteps + steps, 0f, subOp.MaxSteps);
		}
	}

	/// <summary>
	/// Sets the progress of the current operation or sub-operation to the specified number of steps.
	/// </summary>
	public void SetProgress(float steps)
	{
		if (steps < 0f || float.IsNaN(steps) || float.IsInfinity(steps))
		{
			throw new ArgumentOutOfRangeException("steps");
		}
		lock (_operationStack)
		{
			if (_operationStack.Count == 0)
			{
				throw new InvalidOperationException("The root operation has been completed and can no longer be progressed.");
			}
			List<SubOperation> operationStack = _operationStack;
			SubOperation subOp = operationStack[operationStack.Count - 1];
			subOp.CurSteps = Mathx.Clamp(steps, 0f, subOp.MaxSteps);
		}
	}

	/// <summary>
	/// Begins a new sub-operation that uses a potentially-different step scale from the parent or root operation.
	/// </summary>
	/// <param name="steps">The number of steps it takes to complete the sub-operation.</param>
	/// <param name="name">The name used to describe the sub-operation, or null if it does not have name.</param>
	/// <param name="stepsInParent">The number of steps the sub-operation contributes to the parent operation.</param>
	/// <returns>An object that, if disposed, ends the current sub-operation.</returns>
	public SubOperationEnder BeginSubOperation(float steps, string? name = null, float stepsInParent = 1f)
	{
		if (steps < 0f || float.IsNaN(steps) || float.IsInfinity(steps))
		{
			throw new ArgumentOutOfRangeException("steps");
		}
		if (stepsInParent < 0f || float.IsNaN(stepsInParent) || float.IsInfinity(stepsInParent))
		{
			throw new ArgumentOutOfRangeException("stepsInParent");
		}
		lock (_operationStack)
		{
			if (_operationStack.Count == 0)
			{
				throw new InvalidOperationException("The root operation has been completed and so no sub-operations can begin.");
			}
			_operationStack.Add(SubOperation.Alloc(steps, stepsInParent, name));
		}
		return _subOpEnder;
	}

	/// <summary>
	/// Ends the current sub-operation and increases the parent operations progress according to
	/// the number of steps that the sub-operation contributes to the parent.
	/// </summary>
	public void EndSubOperation()
	{
		lock (_operationStack)
		{
			if (_operationStack.Count == 0)
			{
				throw new InvalidOperationException("Too many calls to EndSubOperation().");
			}
			int index = _operationStack.Count - 1;
			SubOperation subOp = _operationStack[index];
			_operationStack.RemoveAt(index);
			if (_operationStack.Count > 0)
			{
				IncreaseProgress(subOp.StepsInParent);
			}
			subOp.Dispose();
		}
	}

	/// <summary>
	/// Calls EndSubOperation().
	/// </summary>
	void IDisposable.Dispose()
	{
		EndSubOperation();
	}
}
