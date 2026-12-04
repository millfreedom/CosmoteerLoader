using Halfling.Serialization;

namespace Halfling.Physics2D.Dynamics.Drag;

/// <summary>
/// Stores data for and creates <see cref="T:Halfling.Physics2D.Dynamics.Drag.IAngularDragSolver" /> instances.
/// </summary>
[SerialBaseType(Explicit = true, ValueFieldName = "")]
public interface IAngularDragSolverRules
{
	IAngularDragSolver CreateAngularDragSolver();
}
