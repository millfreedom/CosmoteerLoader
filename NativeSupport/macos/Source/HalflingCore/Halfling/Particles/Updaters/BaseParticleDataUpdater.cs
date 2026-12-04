using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// A convenient base class for classes that implement IParticleDataUpdater.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public abstract class BaseParticleDataUpdater : IParticleDataUpdater, IEditable
{
	/// <summary>
	/// The human-readable type name of this updater, if any.
	/// </summary>
	public virtual string TypeName => GetType().Name;

	/// <summary>
	/// Gets or sets the human-readable name of this object.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string Name { get; set; } = "";

	/// <summary>
	/// Gets or sets whether this particle updater is currently enabled.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Enabled { get; set; } = true;

	/// <summary>
	/// Gets whether this IParticleDataUpdater should be executed immediately after a new particle is initialized.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool UpdateAfterInit { get; set; }

	/// <summary>
	/// Gets whether this IParticleDataUpdater can be called on multiple threads at once for the same particle system.
	/// </summary>
	bool IParticleDataUpdater.AllowMultithreading => AllowMultithreading();

	/// <summary>
	/// Returns the name of this object.
	/// </summary>
	public override string ToString()
	{
		return (string.IsNullOrEmpty(Name) ? GetType().Name : Name) + " (" + TypeName + ")";
	}

	/// <summary>
	/// Returns whether this IParticleDataUpdater can be called on multiple threads at once for the same particle system.
	/// The default is true.
	/// </summary>
	protected virtual bool AllowMultithreading()
	{
		return true;
	}

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	void IParticleDataUpdater.UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		if (Enabled)
		{
			UpdateParticles(state, in dt, startIndex, count, rand);
		}
	}

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	protected abstract void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand);

	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return ef.GetEditorFormFactor(GetType(), member, this, curPath, flags);
	}

	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		CreateQuickGuiTypeNameLabel(gui);
		return ef.OnEditorGui(gui, GetType(), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
	}

	protected void CreateQuickGuiTypeNameLabel(QuickGui gui)
	{
		gui.Label(TypeName);
	}
}
