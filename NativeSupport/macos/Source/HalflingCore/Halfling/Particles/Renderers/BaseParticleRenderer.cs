using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Halfling.Particles.Renderers;

/// <summary>
/// A convenient base class for classes that implement IParticleRenderer.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public abstract class BaseParticleRenderer<TGeometry> : IParticleRenderer where TGeometry : notnull
{
	/// <summary>
	/// Gets or sets the human-readable name of this object.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string Name { get; set; } = "";

	/// <summary>
	/// Gets whether this IParticleRenderer can be called on multiple threads at once for the same particle system.
	/// </summary>
	bool IParticleRenderer.AllowMultithreading => AllowMultithreading();

	/// <summary>
	/// Returns the name of this object.
	/// </summary>
	public override string ToString()
	{
		if (string.IsNullOrEmpty(Name))
		{
			return GetType().Name;
		}
		return Name;
	}

	/// <summary>
	/// Returns whether this IParticleRenderer can be called on multiple threads at once for the same particle system.
	/// The default is true.
	/// </summary>
	protected virtual bool AllowMultithreading()
	{
		return true;
	}

	/// <summary>
	/// Will be called when an object that stores and rendered particle geometry needs to be created.
	/// </summary>
	/// <param name="count">The initial number of particles needing geometry.</param>
	object IParticleRenderer.CreateGeometry(GraphicsManager gfx, int count)
	{
		return CreateGeometry(gfx, count);
	}

	/// <summary>
	/// Will be called when an object that stores and rendered particle geometry needs to be created.
	/// </summary>
	/// <param name="count">The initial number of particles needing geometry.</param>
	protected abstract TGeometry CreateGeometry(GraphicsManager gfx, int count);

	/// <summary>
	/// Will be called when new particles have been allocated and particle geometry should be created for them.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles that were allocated. The particle data will have been appended to the end of the data arrays.</param>
	void IParticleRenderer.AllocateGeometry(object geometry, int count)
	{
		AllocateGeometry((TGeometry)geometry, count);
	}

	/// <summary>
	/// Will be called when new particles have been allocated and particle geometry should be created for them.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles that were allocated. The particle data will have been appended to the end of the data arrays.</param>
	protected abstract void AllocateGeometry(TGeometry geometry, int count);

	/// <summary>
	/// Will be called when existing particles have been deallocated and their particle geometry should be deleted.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle that was deleted.</param>
	/// <param name="count">The number of particles that were deleted.</param>
	/// <param name="deleteMode">The method that was used to delete the particles.</param>
	void IParticleRenderer.DeleteGeometry(object geometry, int startIndex, int count, ParticleDeleteMode deleteMode)
	{
		DeleteGeometry((TGeometry)geometry, startIndex, count, deleteMode);
	}

	/// <summary>
	/// Will be called when existing particles have been deallocated and their particle geometry should be deleted.
	/// </summary>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle that was deleted.</param>
	/// <param name="count">The number of particles that were deleted.</param>
	/// <param name="deleteMode">The method that was used to delete the particles.</param>
	protected abstract void DeleteGeometry(TGeometry geometry, int startIndex, int count, ParticleDeleteMode deleteMode);

	/// <summary>
	/// Will be called before the particle geometry is updated. Unlike UpdateGeometry(),
	/// PreUpdateGeometry() will not be multithreaded.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	void IParticleRenderer.PreUpdateGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry)
	{
		PreUpdateGeometry(gfx, state, (TGeometry)geometry);
	}

	/// <summary>
	/// Will be called before the particle geometry is updated. Unlike UpdateGeometry(),
	/// PreUpdateGeometry() will not be multithreaded.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	protected virtual void PreUpdateGeometry(GraphicsManager gfx, ParticleSystemState state, TGeometry geometry)
	{
	}

	/// <summary>
	/// Will be called when the particle geometry should be updated.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle geometry to update.</param>
	/// <param name="count">The number of particles geometries to update.</param>
	void IParticleRenderer.UpdateGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry, int startIndex, int count)
	{
		UpdateGeometry(gfx, state, (TGeometry)geometry, startIndex, count);
	}

	/// <summary>
	/// Will be called when the particle geometry should be updated.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="startIndex">The index of the first particle geometry to update.</param>
	/// <param name="count">The number of particles geometries to update.</param>
	protected abstract void UpdateGeometry(GraphicsManager gfx, ParticleSystemState state, TGeometry geometry, int startIndex, int count);

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	void IParticleRenderer.DrawGeometry(GraphicsManager gfx, ParticleSystemState state, object geometry, int count)
	{
		DrawGeometry(gfx, state, (TGeometry)geometry, count);
	}

	/// <summary>
	/// Will be called when the particle geometry should be rendered.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data.</param>
	/// <param name="geometry">The object that stores and renders the particle geometry.</param>
	/// <param name="count">The number of particles in the system to be rendered.</param>
	protected abstract void DrawGeometry(GraphicsManager gfx, ParticleSystemState state, TGeometry geometry, int count);

	/// <summary>
	/// Will be called to calculate the bounding rectangle around the specified range of particles.
	/// </summary>
	Rect IParticleRenderer.CalculateBoundingRect(ParticleSystemState state, int startIndex, int count)
	{
		return CalculateBoundingRect(state, startIndex, count);
	}

	/// <summary>
	/// Will be called to calculate the bounding rectangle around the specified range of particles.
	/// </summary>
	protected abstract Rect CalculateBoundingRect(ParticleSystemState state, int startIndex, int count);
}
