using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Halfling.Particles;

/// <summary>
/// Must be implemented by objects that can render particles.
/// </summary>
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
[EditorInstantiateSubclasses]
public interface IParticleRenderer
{
	/// <summary>
	/// Gets whether this IParticleRenderer can be called on multiple threads at once for the same particle system.
	/// </summary>
	bool AllowMultithreading { get; }

	/// <summary>
	/// Will be called when an object that stores and rendered particle geometry needs to be created.
	/// </summary>
	/// <param name="count">The initial number of particles needing geometry.</param>
	object CreateGeometry(GraphicsManager gfx, int count);

	/// <summary>
	/// Will be called when new particles have been allocated and particle geometry should be created for them.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles that were allocated. The particle data will have been appended to the end of the data arrays.</param>
	void AllocateGeometry(object geometry, int count);

	/// <summary>
	/// Will be called when existing particles have been deallocated and their particle geometry should be deleted.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle that was deleted.</param>
	/// <param name="count">The number of particles that were deleted.</param>
	/// <param name="deleteMode">The method that was used to delete the particles.</param>
	void DeleteGeometry(object geometry, int startIndex, int count, ParticleDeleteMode deleteMode);

	/// <summary>
	/// Will be called before the particle geometry is updated. Unlike UpdateGeometry(),
	/// PreUpdateGeometry() will not be multithreaded.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	void PreUpdateGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry);

	/// <summary>
	/// Will be called when the particle geometry should be updated.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle geometry to update.</param>
	/// <param name="count">The number of particles geometries to update.</param>
	void UpdateGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry, int startIndex, int count);

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	void DrawGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry, int count);

	/// <summary>
	/// Will be called to calculate the bounding rectangle around the specified range of particles.
	/// </summary>
	Rect CalculateBoundingRect(ParticleSystemState state, int startIndex, int count);
}
