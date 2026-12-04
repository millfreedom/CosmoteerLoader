using System;
using System.Collections.Generic;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

internal abstract class BaseShipQuadEffect<T1, T2> : MediaEffect, IDisposable where T1 : unmanaged where T2 : unmanaged
{
	protected class ShipPrimitiveBatch : SceneComponent, IDisposable
	{
		private sealed class ModifiableEffectHandle(ShipPrimitiveBatch batch, BaseShipQuadEffect<T1, T2> effect) : ShipEffectHandle(batch, effect)
		{
			public int Index = -1;

			public IManagedPrimitive<T1, T2>? Primitive
			{
				get
				{
					return _primitive;
				}
				set
				{
					_primitive = value;
				}
			}

			public void OnBatchDisposed()
			{
				Batch = null;
				_primitive = null;
				Index = -1;
				Effect.OnBatchDisposing();
			}
		}

		private readonly PrimitiveManager<T1, T2> _primitives = new PrimitiveManager<T1, T2>(App.Graphics, PerformanceMode.Dynamic, PerformanceMode.Dynamic);

		private readonly List<ModifiableEffectHandle> _handles = new List<ModifiableEffectHandle>();

		public Ship? Ship { get; private set; }

		public BaseQuadEffectRules Rules { get; }

		public ShipPrimitiveBatch(Ship ship, BaseQuadEffectRules rules)
		{
			ShipPrimitiveBatch shipPrimitiveBatch = this;
			Ship = ship;
			Rules = rules;
			RenderBucket = Rules.Bucket.ToRenderBucket();
			RenderLayer = 8;
			UpdateBucket = 12;
			RenderingEnabled = false;
			UpdatingEnabled = false;
			ship.Sim.EnqueueNonDeterministic(() =>
			{
				shipPrimitiveBatch.Node = ship;
			});
		}

		public ShipEffectHandle RegisterEffect(BaseShipQuadEffect<T1, T2> effect)
		{
			ModifiableEffectHandle handle = new ModifiableEffectHandle(this, effect);
			handle.Index = _handles.Count;
			_handles.Add(handle);
			if (_handles.Count == 1)
			{
				UpdatingEnabled = true;
			}
			return handle;
		}

		public void DeregisterEffect(ShipEffectHandle effectHandle)
		{
			DeregisterEffect((ModifiableEffectHandle)effectHandle);
		}

		public void AddPrimitive(ShipEffectHandle effectHandle, in T1 p1, in T2 p2)
		{
			AddPrimitive((ModifiableEffectHandle)effectHandle, in p1, in p2);
		}

		public void DisposePrimitive(ShipEffectHandle handle)
		{
			DisposePrimitive((ModifiableEffectHandle)handle);
		}

		private void DeregisterEffect(ModifiableEffectHandle handle)
		{
			if (handle.Primitive != null)
			{
				DisposePrimitive(handle);
			}
			List<ModifiableEffectHandle> handles = _handles;
			ModifiableEffectHandle lastHandle = handles[handles.Count - 1];
			if (lastHandle == handle)
			{
				_handles.RemoveAt(handle.Index);
			}
			else
			{
				_handles[handle.Index] = lastHandle;
				lastHandle.Index = handle.Index;
				_handles.RemoveAt(_handles.Count - 1);
			}
			handle.Index = -1;
			if (_handles.Count == 0)
			{
				UpdatingEnabled = false;
			}
		}

		private void AddPrimitive(ModifiableEffectHandle handle, in T1 p1, in T2 p2)
		{
			handle.Primitive = _primitives.CreatePrimitive(in p1, in p2);
			if (_primitives.Count == 1)
			{
				RenderingEnabled = true;
			}
		}

		private void DisposePrimitive(ModifiableEffectHandle handle)
		{
			if (Ship != null)
			{
				handle.Primitive.Dispose();
				handle.Primitive = null;
				if (_primitives.Count == 0)
				{
					RenderingEnabled = false;
				}
			}
		}

		void IDisposable.Dispose()
		{
			_primitives.Dispose();
			foreach (ModifiableEffectHandle handle in _handles)
			{
				handle.OnBatchDisposed();
			}
			_handles.Clear();
			BaseShipQuadEffect<T1, T2>.s_batches.Remove(Ship);
			Ship = null;
		}

		protected override void Update(SceneRoot root)
		{
			if (!Rules.IsIncompatibleWithSettings(Ship.Sim))
			{
				SetNeedsReBoundThreadSafe();
				FastParallel.For(0, _handles.Count, _UpdateEffects, null, copyStackData: false, null, "Update");
			}
			void _UpdateEffects(int from, int to, object? data)
			{
				for (int i = from; i < to; i++)
				{
					_handles[i].Effect.UpdateEffect(root);
				}
			}
		}

		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			return Ship.WorldBoundingCircle.BoundingRect;
		}

		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			if (Rules.IsIncompatibleWithSettings(Ship.Sim))
			{
				return;
			}
			float? hiddenAlpha = Ship.Renderer.HiddenAlpha;
			bool flag;
			if (hiddenAlpha.HasValue)
			{
				float valueOrDefault = hiddenAlpha.GetValueOrDefault();
				if (!(valueOrDefault <= 0f))
				{
					flag = false;
					goto IL_004d;
				}
			}
			flag = true;
			goto IL_004d;
			IL_004d:
			if (flag)
			{
				return;
			}
			GraphicsManager graphics = App.Graphics;
			Color color = App.Graphics.Color;
			color.A = App.Graphics.Color.A * Ship.Renderer.HiddenAlpha.Value;
			graphics.Color = color;
			if (Rules.CaptureBackBuffer)
			{
				App.Graphics.SetTexture(ShaderConstantIDs.CapturedBackBuffer, BackBuffer.Capture(RenderBucket, Ship.Sim.Rendering.IsRenderingMiniview));
			}
			using (App.Graphics.PushTransformMultiply(Ship.WorldTransform))
			{
				Direction cameraRot = (Ship.Sim.Rendering.IsRenderingMiniview ? Ship.Game.Gui.Miniview.CameraRotation : Ship.Sim.Camera.Rotation);
				App.Graphics.SetMatrix(ShaderConstantIDs.InvShipRotMatrix, Matrix.RotationZ(0f - (float)Ship.Rotation + cameraRot));
				App.Graphics.SetFloat(ShaderConstantIDs.RoofOpacity, Ship.Renderer.RoofOpacity);
				using (Rules.IsLight ? App.Graphics.PushRenderTarget(Ship.Sim.Rendering.LightBuffer) : null)
				{
					App.Graphics.SetToMaterial(Rules.Sprite);
					_primitives.Draw(App.Graphics);
				}
			}
		}
	}

	protected abstract class ShipEffectHandle(ShipPrimitiveBatch batch, BaseShipQuadEffect<T1, T2> effect) : IDisposable
	{
		protected IManagedPrimitive<T1, T2>? _primitive;

		public bool HasPrimitive => _primitive != null;

		public ShipPrimitiveBatch? Batch { get; protected set; } = batch;

		public BaseShipQuadEffect<T1, T2> Effect { get; } = effect;

		public T1 Data1
		{
			get
			{
				return _primitive.Data1;
			}
			set
			{
				_primitive.Data1 = value;
			}
		}

		public T2 Data2
		{
			get
			{
				return _primitive.Data2;
			}
			set
			{
				_primitive.Data2 = value;
			}
		}

		public void Dispose()
		{
			if (Batch != null)
			{
				Batch.DeregisterEffect(this);
				Batch = null;
			}
		}
	}

	private static readonly Dictionary<Ship, Dictionary<BaseQuadEffectRules, ShipPrimitiveBatch>> s_batches = new Dictionary<Ship, Dictionary<BaseQuadEffectRules, ShipPrimitiveBatch>>();

	protected Ship? _cachedShip;

	protected ShipEffectHandle? _effectHandle;

	protected Time? _playingSince;

	protected Time? _fadingOutSince;

	protected float _smoothedIntensity;

	protected bool _fadeValuesDirty;

	protected bool _shouldUpdate;

	public BaseQuadEffectRules Rules { get; }

	protected BaseShipQuadEffect(BaseQuadEffectRules rules, MediaEffectParams parameters)
		: base(parameters)
	{
		ArgumentNullException.ThrowIfNull(rules, "rules");
		Rules = rules;
		_shouldUpdate = false;
	}

	public override bool PlayOneShot(bool suppressDelay = false)
	{
		if (Rules.IsIncompatibleWithSettings(Sim))
		{
			return false;
		}
		if (ConfigureOneShotDelay(Rules.Delay.GetValue(Parameters), suppressDelay))
		{
			return true;
		}
		SetValuesOnOneShot();
		Sim.EnqueueNonDeterministic(RegisterPrimitiveInitial);
		_shouldUpdate = true;
		return true;
	}

	public override void PlayContinuous(bool immediate)
	{
		PlayContinuous(immediate ? Time.MinValue : RootNode.Clock.Time);
	}

	public override void PlayContinuous(Time playingSince)
	{
		SetValuesOnContinuous(playingSince);
		Sim.EnqueueNonDeterministic(RegisterPrimitiveInitial);
		if (Parameters.Intensity > Rules.MinIntensity)
		{
			_shouldUpdate = true;
		}
		else
		{
			Parameters.IntensityChanged += OnIntensityChanged;
		}
	}

	public override void EndContinuous(bool immediate)
	{
		if (_smoothedIntensity > Rules.MinIntensity)
		{
			_fadingOutSince = (immediate ? Time.MinValue : RootNode.Clock.Time);
			_fadeValuesDirty = true;
		}
		else
		{
			OnFinished();
		}
	}

	public void UpdateEffect(SceneRoot root)
	{
		if (!_shouldUpdate)
		{
			return;
		}
		float time = root.Clock.Time;
		Time endTime = _fadingOutSince.Value + Rules.FadeOutTime;
		if (time >= endTime)
		{
			OnFinished();
			return;
		}
		Time deltaTime = root.Clock.DeltaTime;
		float desiredIntensity = GetDesiredIntensity();
		UpdateSmoothedIntensity(desiredIntensity, deltaTime);
		UpdateValues(deltaTime);
		if (_smoothedIntensity > Rules.MinIntensity)
		{
			if (!_effectHandle.HasPrimitive)
			{
				Sim.EnqueueNonDeterministic(RegisterPrimitive);
				return;
			}
			Time lastTime = time - deltaTime;
			_fadeValuesDirty |= _IsFadeOutDirty(lastTime) || _IsFadeInDirty(lastTime);
			FinaliseValues(deltaTime);
			return;
		}
		if (_effectHandle.HasPrimitive)
		{
			Sim.EnqueueNonDeterministic(DisposePrimitive);
		}
		if (desiredIntensity <= Rules.MinIntensity && _fadingOutSince.Value.Equals(Time.MaxValue))
		{
			_shouldUpdate = false;
			Parameters.IntensityChanged += OnIntensityChanged;
		}
		bool _IsFadeInDirty(Time value)
		{
			Time? time2 = _playingSince + Rules.FadeInTime;
			return value <= time2;
		}
		bool _IsFadeOutDirty(Time time2)
		{
			return time >= _fadingOutSince.Value;
		}
	}

	public override string? ToString()
	{
		return Rules.DebugName ?? base.ToString();
	}

	/// <summary>
	/// Update any relevant fields aside from <see cref="F:Cosmoteer.Simulation.MediaEffects.BaseShipQuadEffect`2._smoothedIntensity" />.
	/// </summary>
	protected virtual void UpdateValues(float deltaTime)
	{
	}

	/// <summary>
	/// Finalise any relevant fields. Runs when <see cref="P:Halfling.Scene2D.SceneComponent.RenderingEnabled" /> is true for this update and <see cref="F:Cosmoteer.Simulation.MediaEffects.BaseShipQuadEffect`2._effectHandle" /> is non-null.
	/// </summary>
	protected virtual void FinaliseValues(float deltaTime)
	{
	}

	protected abstract void GeneratePrimitives(out T1 p1, out T2 p2);

	private void RegisterPrimitive()
	{
		GeneratePrimitives(out var p1, out var p2);
		_effectHandle.Batch.AddPrimitive(_effectHandle, in p1, in p2);
	}

	private void RegisterPrimitiveInitial()
	{
		_effectHandle = GetOrCreateBatch().RegisterEffect(this);
		RegisterPrimitive();
	}

	protected void DisposePrimitive()
	{
		_effectHandle.Batch.DisposePrimitive(_effectHandle);
	}

	protected void DisposePrimitiveFinal()
	{
		_effectHandle.Dispose();
		_effectHandle = null;
	}

	private void UpdateSmoothedIntensity(float desiredIntensity, float deltaTime)
	{
		float? intensitySmoothSpeed = Rules.IntensitySmoothSpeed;
		if (intensitySmoothSpeed.HasValue)
		{
			float intensitySmoothSpeed2 = intensitySmoothSpeed.GetValueOrDefault();
			float lastSmoothedIntensity = _smoothedIntensity;
			_smoothedIntensity = Mathx.Lerp(_smoothedIntensity, desiredIntensity, intensitySmoothSpeed2 * deltaTime);
			_smoothedIntensity = (lastSmoothedIntensity.Equals(_smoothedIntensity) ? desiredIntensity : _smoothedIntensity);
		}
		else
		{
			_smoothedIntensity = desiredIntensity;
		}
	}

	private ShipPrimitiveBatch GetOrCreateBatch()
	{
		Ship ship = UpdateCachedShip();
		if (!s_batches.TryGetValue(ship, out Dictionary<BaseQuadEffectRules, ShipPrimitiveBatch> ruleBatches))
		{
			ruleBatches = new Dictionary<BaseQuadEffectRules, ShipPrimitiveBatch>();
			s_batches.Add(ship, ruleBatches);
		}
		if (!ruleBatches.TryGetValue(Rules, out var batch))
		{
			batch = new ShipPrimitiveBatch(ship, Rules);
			ruleBatches.Add(Rules, batch);
		}
		return batch;
	}

	private Ship UpdateCachedShip()
	{
		_cachedShip = Parameters.HitPart?.Ship ?? Parameters.HitShip ?? _cachedShip;
		if (_cachedShip == null)
		{
			throw new InvalidOperationException("No hit or cached ship was found");
		}
		return _cachedShip;
	}

	protected override void OnFinished()
	{
		_playingSince = null;
		_fadingOutSince = null;
		_shouldUpdate = false;
		if (Parameters.Intensity <= Rules.MinIntensity)
		{
			Parameters.IntensityChanged -= OnIntensityChanged;
		}
		if (_effectHandle != null)
		{
			Sim.EnqueueNonDeterministic(DisposePrimitiveFinal, force: true);
		}
		base.OnFinished();
	}

	protected void OnBatchDisposing()
	{
		Time? playingSince = _playingSince;
		if (playingSince.HasValue)
		{
			_playingSince = null;
			_fadingOutSince = null;
			_shouldUpdate = false;
			if (Parameters.Intensity <= Rules.MinIntensity)
			{
				Parameters.IntensityChanged -= OnIntensityChanged;
			}
			_effectHandle = null;
			base.OnFinished();
		}
	}

	protected virtual void OnIntensityChanged(object? sender, EventArgs e)
	{
		if (!(GetDesiredIntensity() <= Rules.MinIntensity))
		{
			_shouldUpdate = true;
			Parameters.IntensityChanged -= OnIntensityChanged;
		}
	}

	protected virtual float GetDesiredIntensity()
	{
		return Parameters.Intensity;
	}

	protected virtual void SetValuesOnOneShot()
	{
		_playingSince = RootNode.Clock.Time;
		_fadingOutSince = RootNode.Clock.Time + Rules.FadeInTime + Rules.HoldTime;
		_smoothedIntensity = 0f;
		_fadeValuesDirty = true;
	}

	protected virtual void SetValuesOnContinuous(Time playingSince)
	{
		_playingSince = playingSince;
		_fadingOutSince = Time.MaxValue;
		_smoothedIntensity = 0f;
		_fadeValuesDirty = true;
	}

	protected float GetFadeTValue(float time)
	{
		if (!(time > _fadingOutSince.Value))
		{
			return _GetFadeInT();
		}
		return _GetFadeOutT();
		float _GetFadeInT()
		{
			if (Rules.FadeInTime <= 0f)
			{
				return (time >= _playingSince.Value) ? 1 : 0;
			}
			return Mathx.InverseLerp(_playingSince.Value, _playingSince.Value + Rules.FadeInTime, time);
		}
		float _GetFadeOutT()
		{
			return Mathx.InverseLerp(_fadingOutSince.Value + Rules.FadeOutTime, _fadingOutSince.Value, time);
		}
	}

	void IDisposable.Dispose()
	{
		if (_effectHandle?.Batch != null)
		{
			DisposePrimitiveFinal();
		}
	}
}
