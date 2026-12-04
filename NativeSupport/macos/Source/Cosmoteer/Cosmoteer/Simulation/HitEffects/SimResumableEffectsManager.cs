using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Halfling.Logging;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Manages serialization and resumption of ongoing <see cref="T:Cosmoteer.Simulation.HitEffects.ResumableHitEffectRules`1" />.
/// </summary>
internal class SimResumableEffectsManager : SimComponent
{
	/// <summary>
	/// Stores information for retrieval of a registered resumable hit effect's resume data.
	/// </summary>
	public struct EffectSerializationDataAccessor(IResumableHitEffectRules rules, Func<EffectResumeData> getResumeData)
	{
		public readonly IResumableHitEffectRules Rules = rules;

		public readonly Func<EffectResumeData> GetResumeData = getResumeData;
	}

	private interface IEffectSaveHandle
	{
		EffectSerializationData GetSerializationData();
	}

	/// <summary>
	/// A disposable handle representing a resumable hit effect's registration with the <see cref="T:Cosmoteer.Simulation.HitEffects.SimResumableEffectsManager" />.
	/// </summary>
	public class EffectSaveHandle(SimResumableEffectsManager resumableEffectsManager, EffectSerializationDataAccessor dataAccessor) : IEffectSaveHandle, IDisposable
	{
		private readonly SimResumableEffectsManager _resumableEffectsManager = resumableEffectsManager;

		private readonly EffectSerializationDataAccessor _dataAccessor = dataAccessor;

		EffectSerializationData IEffectSaveHandle.GetSerializationData()
		{
			return new EffectSerializationData(_dataAccessor.Rules.ID, _dataAccessor.GetResumeData());
		}

		/// <summary>
		/// Dispose of the handle and deregister from the <see cref="T:Cosmoteer.Simulation.HitEffects.SimResumableEffectsManager" />.
		/// </summary>
		public void Dispose()
		{
			_resumableEffectsManager._effectSaveHandles.Remove(this);
		}
	}

	private readonly record struct EffectSerializationData(int RulesID, EffectResumeData Data);

	private readonly List<IEffectSaveHandle> _effectSaveHandles = new List<IEffectSaveHandle>();

	public SimResumableEffectsManager(SimRoot sim)
		: base(sim)
	{
		sim.Components.Add(this);
	}

	/// <summary>
	/// Register a running instance of <paramref name="rules" /> for serialisation in the event of a game save until the returned <see cref="T:Cosmoteer.Simulation.HitEffects.SimResumableEffectsManager.EffectSaveHandle" /> is disposed.
	/// </summary>
	/// <param name="getResumeData">The delegate returning the resume data to be serialised.</param>
	public EffectSaveHandle RegisterResumableEffect(IResumableHitEffectRules rules, Func<EffectResumeData> getResumeData)
	{
		EffectSaveHandle handle = new EffectSaveHandle(this, new EffectSerializationDataAccessor(rules, getResumeData));
		_effectSaveHandles.Add(handle);
		return handle;
	}

	public void WriteTo(GenericSerialWriter writer)
	{
		EffectSerializationData[] data = _effectSaveHandles.Select((IEffectSaveHandle h) => h.GetSerializationData()).ToArray();
		writer.WriteToPath("ResumableEffects", data);
	}

	public void ReadFrom(GenericSerialReader reader)
	{
		EffectSerializationData[] data = reader.ReadFromPath<EffectSerializationData[]>("ResumableEffects");
		EffectSerializationData[] array = data;
		foreach (EffectSerializationData resumeData in array)
		{
			ResumeEffect(resumeData);
		}
	}

	private void ResumeEffect(EffectSerializationData data)
	{
		if (!GameApp.Rules.TryGetHitEffectRules(data.RulesID, out HitEffectRules rules))
		{
			Logger.Log($"Missing entry for ID: ignoring serialised resumable hit effect data of type {data.Data.GetType()}");
			Debugger.Break();
			return;
		}
		IResumableHitEffectRules resumable = rules as IResumableHitEffectRules;
		if (resumable == null)
		{
			throw new InvalidOperationException($"Hit effect type {rules.GetType()} does not implement {"IResumableHitEffectRules"}");
		}
		Sim.EnqueueDeterministic(data.Data.EffectParams.SourceShip.UniqueID, () =>
		{
			resumable.ResumeEffect(data.Data);
		});
	}
}
