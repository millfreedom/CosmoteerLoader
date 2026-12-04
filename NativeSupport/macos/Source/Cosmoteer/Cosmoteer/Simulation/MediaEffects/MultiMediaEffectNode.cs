using System;
using System.Collections.Generic;
using System.Text;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// A scene node that contains and manages multiple in-game effects.
/// </summary>
internal class MultiMediaEffectNode : SceneNode
{
	/// <summary>
	/// Anchors a media effect node to a game object.
	/// </summary>
	private class EffectAnchor : SceneComponent
	{
		private readonly MultiMediaEffectNode _node;

		private readonly Action _updateNodeAction;

		private WeakReference<IEffectAnchor?>? _anchor;

		private Func<IEffectAnchor, float>? _intensityFactor;

		private Func<IEffectAnchor, Color>? _color;

		private Vector2 _locOffset;

		private Angle _rotOffset;

		private bool _setLoc;

		private bool _setRot;

		private bool _setRoofOpacity;

		private float _baseIntensity;

		private Vector2 _newLoc;

		private Direction _newRot;

		private float _newIntensity;

		private Color _newColor;

		private bool _isUpdatingIntensity;

		/// <summary>
		/// Creates a new EffectAnchor for the specified effect node.
		/// </summary>
		public EffectAnchor(MultiMediaEffectNode node)
		{
			if (node == null)
			{
				throw new ArgumentNullException("node");
			}
			_node = node;
			_updateNodeAction = UpdateNode;
			UpdateBucket = 8;
		}

		/// <summary>
		/// Resets and initializes the state of this EffectAnchor.
		/// </summary>
		public void Reset(IEffectAnchor anchor, Vector2 locOffset = default(Vector2), Angle rotOffset = default(Angle), Func<IEffectAnchor, float>? intensityFactor = null, Func<IEffectAnchor, Color>? color = null, bool setLoc = true, bool setRot = true, bool setRoofOpacity = false)
		{
			if (anchor == null)
			{
				throw new ArgumentNullException("anchor");
			}
			_anchor = new WeakReference<IEffectAnchor>(anchor);
			_intensityFactor = intensityFactor;
			_color = color;
			_locOffset = locOffset;
			_rotOffset = rotOffset;
			_setLoc = setLoc;
			_setRot = setRot;
			_setRoofOpacity = setRoofOpacity;
		}

		/// <summary>
		/// Clears the state of this EffectAnchor.
		/// </summary>
		public void Clear()
		{
			_anchor?.SetTarget(null);
			_anchor = null;
			_intensityFactor = null;
			_color = null;
		}

		/// <summary>
		/// Called when this SceneComponent has been attached to a SceneNode.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentAttached(SceneNode node)
		{
			_baseIntensity = _node.Parameters.Intensity;
			_node.Parameters.IntensityChanged += delegate
			{
				if (!_isUpdatingIntensity)
				{
					_baseIntensity = _node.Parameters.Intensity;
				}
			};
			Update(RootNode);
		}

		/// <summary>
		/// Updates this component's logic. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's Updateables collection.
		/// </summary>
		protected override void Update(SceneRoot root)
		{
			if (!_anchor.TryGetTarget(out IEffectAnchor anchor) || !anchor.ExistsInScene(root))
			{
				return;
			}
			bool updateNode = false;
			if (_setLoc)
			{
				_newLoc = anchor.GetWorldLocation(_locOffset);
				if (_newLoc != _node.Location)
				{
					updateNode = true;
				}
			}
			else
			{
				_newLoc = _node.Location;
			}
			if (_setRot)
			{
				_newRot = anchor.GetWorldRotation(_rotOffset);
				if (_newRot != _node.Rotation)
				{
					updateNode = true;
				}
			}
			if (_setRoofOpacity)
			{
				float? roofOpacity = anchor.RoofOpacity;
				if (roofOpacity.HasValue)
				{
					float roofOpacity2 = roofOpacity.GetValueOrDefault();
					_node.Parameters.RoofOpacityOverride = roofOpacity2;
				}
			}
			float intensityFactor = _intensityFactor?.Invoke(anchor) ?? 1f;
			if ((double)intensityFactor < 0.025)
			{
				intensityFactor = 0f;
			}
			_newIntensity = _baseIntensity * intensityFactor * anchor.IntensityDampenFactor;
			if (!_newIntensity.Equals(_node.Parameters.Intensity))
			{
				updateNode = true;
			}
			_newColor = _color?.Invoke(anchor) ?? Color.White;
			if (!_newColor.Equals(_node.Parameters.Color))
			{
				updateNode = true;
			}
			_node.Parameters.FrameOfReference = anchor.GetLinearVelocityFromWorldPoint(_newLoc);
			_node.Parameters.WorldVelocity = _node.Parameters.FrameOfReference;
			if (updateNode)
			{
				_node.Sim.EnqueueNonDeterministic(_updateNodeAction);
			}
		}

		/// <summary>
		/// Called on the main thread to update the SceneNode's location and rotation.
		/// </summary>
		private void UpdateNode()
		{
			if (_setLoc)
			{
				_node.Location = _newLoc;
			}
			if (_setRot)
			{
				_node.Rotation = _newRot;
			}
			_node.Parameters.Color = _newColor;
			_isUpdatingIntensity = true;
			_node.Parameters.Intensity = _newIntensity;
			_isUpdatingIntensity = false;
		}
	}

	private readonly List<MediaEffect> _allEffects = new List<MediaEffect>();

	private readonly List<MediaEffect> _playingEffects = new List<MediaEffect>();

	private IMediaEffectCache? _cache;

	private EffectAnchor? _anchor;

	/// <summary>
	/// Gets the rules for this MultiMediaEffectNode.
	/// </summary>
	public MultiMediaEffectRules Rules { get; }

	/// <summary>
	/// Gets the simulation in which this MultiMediaEffectNode exists.
	/// </summary>
	public SimRoot? Sim => Root as SimRoot;

	/// <summary>
	/// Gets the object containing the dynamic parameters for multi-effects.
	/// </summary>
	public MediaEffectParams Parameters { get; } = new MediaEffectParams();

	/// <summary>
	/// Gets whether this MultiMediaEffectNode is currently playing a continuous effect.
	/// </summary>
	public bool IsPlayingContinuously { get; private set; }

	/// <summary>
	/// Invoked when all of the contained effects finish playing.
	/// </summary>
	public event EventHandler<EventArgs>? Finished;

	/// <summary>
	/// Creates a new MultiMediaEffectNode containing the specified effects.
	/// </summary>
	private MultiMediaEffectNode(MultiMediaEffectRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		EventHandler<EventArgs> finishedEventHandler = OnEffectFinished;
		for (int i = 0; i < rules.Effects.Length; i++)
		{
			MediaEffect effect = rules.Effects[i].CreateEffect(this, Parameters);
			effect.Finished += finishedEventHandler;
			_allEffects.Add(effect);
		}
		Deactivated += OnDeactivated;
	}

	/// <summary>
	/// Allocates and returns a MultiMediaEffectNode for the specified effect rules and parent node.
	/// </summary>
	public static MultiMediaEffectNode Alloc(MultiMediaEffectRules rules, SceneNode parent, Vector2 loc, Direction rot = default(Direction), float scale = 1f, bool disableCaching = false)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (parent == null)
		{
			throw new ArgumentNullException("parent");
		}
		MultiMediaEffectNode ret;
		if (!disableCaching && parent is IMediaEffectCache cache)
		{
			ret = cache.Alloc(rules);
			ret._cache = cache;
		}
		else
		{
			ret = new MultiMediaEffectNode(rules);
			ret.Parent = parent;
		}
		ret.Location = loc;
		ret.Rotation = rot;
		ret.UniformScale = scale;
		return ret;
	}

	/// <summary>
	/// Plays one iteration of the contained effects and then removes itself from the scene.
	/// </summary>
	/// <returns>True if one or more contained effects are now playing; false if they are all already finished.</returns>
	public bool PlayOneShot()
	{
		for (int i = 0; i < _allEffects.Count; i++)
		{
			MediaEffect effect = _allEffects[i];
			if (effect.PlayOneShot())
			{
				_playingEffects.Add(effect);
			}
			else if (_cache == null)
			{
				(effect as IDisposable)?.Dispose();
			}
		}
		if (_playingEffects.Count == 0)
		{
			Reset();
			if (_cache == null)
			{
				Parent = null;
			}
			else
			{
				_cache.Recycle(this);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Continuously plays the contained effects until EndContinuous() is called.
	/// </summary>
	public void PlayContinuous(bool immediate = false)
	{
		_playingEffects.AddRange(_allEffects);
		for (int i = 0; i < _allEffects.Count; i++)
		{
			MediaEffect effect = _allEffects[i];
			effect.PlayContinuous(immediate);
		}
		IsPlayingContinuously = _playingEffects.Count > 0;
	}

	public void PlayContinuous(Time playingSince)
	{
		_playingEffects.AddRange(_allEffects);
		for (int i = 0; i < _allEffects.Count; i++)
		{
			MediaEffect effect = _allEffects[i];
			effect.PlayContinuous(playingSince);
		}
		IsPlayingContinuously = _playingEffects.Count > 0;
	}

	/// <summary>
	/// Stops playing the contained effects at the ends of their current iterations.
	/// </summary>
	public void EndContinuous(bool immediate = false)
	{
		if (IsPlayingContinuously)
		{
			int i;
			for (i = 0; i < _playingEffects.Count; i++)
			{
				int startCount = _playingEffects.Count;
				_playingEffects[i].EndContinuous(immediate);
				int endCount = _playingEffects.Count;
				i -= startCount - endCount;
			}
			IsPlayingContinuously = false;
		}
	}

	/// <summary>
	/// Anchors this MultiMediaEffectNode to a PartComponent.
	/// </summary>
	public void SetAnchor(IEffectAnchor anchor, Vector2 locOffset = default(Vector2), Angle rotOffset = default(Angle), Func<IEffectAnchor, float>? intensityFactor = null, Func<IEffectAnchor, Color>? color = null, bool setLoc = true, bool setRot = true, bool overrideRoofOpacity = false)
	{
		if (anchor == null)
		{
			throw new ArgumentNullException("anchor");
		}
		if (_anchor == null)
		{
			_anchor = new EffectAnchor(this);
		}
		_anchor.Reset(anchor, locOffset, rotOffset, intensityFactor, color, setLoc, setRot, overrideRoofOpacity);
		_anchor.Node = this;
	}

	/// <summary>
	/// Removes all data from this MultiMediaEffectNode and reverts it to its initial state.
	/// </summary>
	public void Reset()
	{
		if (_anchor?.Node != null)
		{
			_anchor.Node = null;
			_anchor.Clear();
		}
		Parameters.ResetToDefault();
		IsPlayingContinuously = false;
		Finished = null;
	}

	/// <summary>
	/// Returns the debug text for this MultiMediaEffectNode.
	/// </summary>
	public override string ToString()
	{
		StringBuilder sb = new StringBuilder("*");
		for (int i = 0; i < _playingEffects.Count; i++)
		{
			sb.Append("\n" + _playingEffects[i]);
		}
		return sb.ToString();
	}

	/// <summary>
	/// Called when this node is deactivated.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		if (IsPlayingContinuously)
		{
			EndContinuous(immediate: true);
		}
	}

	/// <summary>
	/// Called when a contained effect has finished playing.
	/// </summary>
	private void OnEffectFinished(object? sender, EventArgs e)
	{
		MediaEffect effect = (MediaEffect)sender;
		effect.Sim.EnqueueNonDeterministic(() =>
		{
			_playingEffects.Remove(effect);
			if (_cache == null)
			{
				(effect as IDisposable)?.Dispose();
			}
			if (_playingEffects.Count == 0)
			{
				Reset();
				if (_cache == null)
				{
					if (IsActive)
					{
						Parent = null;
					}
				}
				else
				{
					_cache.Recycle(this);
				}
				Finished?.Invoke(this, EventArgs.Empty);
			}
		}, force: true);
	}
}
