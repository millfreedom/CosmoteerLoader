using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Stores data for and creates <see cref="T:Halfling.Physics2D.Dynamics.Drag.ILinearDragSolver" /> instances.
/// </summary>
[SerialBaseType(Explicit = true, ValueFieldName = "")]
public interface ILinearDragSolverRules
{
	ILinearDragSolver CreateLinearDragSolver();
}
