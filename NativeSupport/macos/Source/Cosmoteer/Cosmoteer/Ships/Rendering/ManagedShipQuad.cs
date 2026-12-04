using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Pairs an AtlasSprite with a managed quad primitive.
/// </summary>
internal class ManagedShipQuad
{
	private readonly int _uvRotFlip;

	private readonly AtlasQuadManager _manager;

	private AtlasSprite? _sprite;

	private Vector2 _location;

	private readonly Vector2 _offset;

	private Direction _rotation;

	private readonly float _shipScale;

	private float _inflation;

	private Color _color;

	private Time _animationStartTime;

	private float _animationSpeedFactor;

	private ManagedAtlasQuad? _quad;

	/// <summary>
	/// Gets or sets the current sprite to the specified AtlasSprite.
	/// Set to null to disable rendering.
	/// </summary>
	public AtlasSprite? Sprite
	{
		get
		{
			return _sprite;
		}
		set
		{
			if (value == _sprite)
			{
				return;
			}
			if (value != null)
			{
				if (_sprite != null && _sprite.SubLayerIndex == value.SubLayerIndex)
				{
					_quad.Data = MakeQuad(value);
				}
				else
				{
					_quad?.Dispose();
					_quad = _manager.CreateQuad(MakeQuad(value), value.SubLayerIndex);
				}
			}
			else
			{
				_quad?.Dispose();
				_quad = null;
			}
			_sprite = value;
		}
	}

	/// <summary>
	/// Gets or sets the ship-relative location of the sprite.
	/// </summary>
	public Vector2 Location
	{
		get
		{
			return _location;
		}
		set
		{
			if (_location != value)
			{
				_location = value;
				UpdateQuad();
			}
		}
	}

	/// <summary>
	/// Gets or sets the ship-relative offset to be added to the Location.
	/// Rotation happens around the Location, not the Location+Offset.
	/// </summary>
	public Vector2 Offset => _offset;

	/// <summary>
	/// Gets or sets the ship-relative rotation of the sprite.
	/// </summary>
	public Direction Rotation
	{
		get
		{
			return _rotation;
		}
		set
		{
			if (_rotation != value)
			{
				_rotation = value;
				UpdateQuad();
			}
		}
	}

	/// <summary>
	/// Gets or sets the vertex color of the sprite.
	/// </summary>
	public Color Color
	{
		get
		{
			return _color;
		}
		set
		{
			if (_color != value)
			{
				_color = value;
				UpdateQuad();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount to inflate the sprite.
	/// </summary>
	public float Inflation
	{
		get
		{
			return _inflation;
		}
		set
		{
			if (!_inflation.Equals(value))
			{
				_inflation = value;
				UpdateQuad();
			}
		}
	}

	/// <summary>
	/// Gets or sets the start time of the quad's animation.
	/// </summary>
	public Time AnimationStartTime
	{
		get
		{
			return _animationStartTime;
		}
		set
		{
			if (!_animationStartTime.Equals(value))
			{
				_animationStartTime = value;
				if (_sprite != null && _sprite.IsAnimated)
				{
					UpdateQuad();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the factor by which the animation's speed should be multiplied.
	/// </summary>
	public float AnimationSpeedFactor => _animationSpeedFactor;

	/// <summary>
	/// Creates a new ManagedShipQuad.
	/// </summary>
	public ManagedShipQuad(AtlasQuadManager manager, AtlasSprite? sprite, int extraUVRot, bool flipU, Vector2 location, Vector2 offset, Direction rotation, float shipScale, Color color, float inflation, float animSpeedFactor, Clock? gameClock)
	{
		if (manager == null)
		{
			throw new ArgumentNullException("manager");
		}
		_manager = manager;
		_uvRotFlip = (extraUVRot & 3) | (flipU ? 4 : 0);
		_location = location;
		_offset = offset;
		if (flipU)
		{
			_offset.X = 0f - _offset.X;
		}
		_rotation = rotation;
		_shipScale = shipScale;
		_inflation = inflation;
		_color = color;
		_animationSpeedFactor = animSpeedFactor;
		SetSprite(sprite, gameClock);
	}

	/// <summary>
	/// Sets the sprite and updates the AnimationStartTime according to the new sprite, if it has changed.
	/// </summary>
	public void SetSprite(AtlasSprite? sprite, Clock? clockForAnimStartTime)
	{
		if (sprite == Sprite)
		{
			return;
		}
		if (sprite != null)
		{
			if (_animationSpeedFactor.Equals(0f))
			{
				_animationStartTime = ((clockForAnimStartTime?.Time ?? ((Time)0f)) - sprite.GetAnimationStartTime(clockForAnimStartTime)) / sprite.AnimationInterval;
			}
			else
			{
				_animationStartTime = sprite.GetAnimationStartTime(clockForAnimStartTime);
			}
		}
		Sprite = sprite;
	}

	/// <summary>
	/// Updates the animation speed factor without causing any hitches in the animation.
	/// </summary>
	public void UpdateAnimationSpeedFactor(float animSpeedFactor, Clock? clockForAnimStartTime)
	{
		if (_animationSpeedFactor.Equals(animSpeedFactor))
		{
			return;
		}
		if (_sprite != null && _sprite.IsAnimated)
		{
			if (_quad != null && clockForAnimStartTime != null)
			{
				float unfactoredElapsedTime = ((!_animationSpeedFactor.Equals(0f)) ? ((float)(clockForAnimStartTime.Time - _animationStartTime) * _animationSpeedFactor) : ((float)_animationStartTime * (float)Sprite.AnimationInterval));
				if (animSpeedFactor.Equals(0f))
				{
					_animationStartTime = unfactoredElapsedTime / Sprite.AnimationInterval;
				}
				else
				{
					_animationStartTime = clockForAnimStartTime.Time - unfactoredElapsedTime / animSpeedFactor;
				}
			}
			_animationSpeedFactor = animSpeedFactor;
			UpdateQuad();
		}
		else
		{
			_animationSpeedFactor = animSpeedFactor;
		}
	}

	/// <summary>
	/// Updates the quad based on current sprite, location, and rotation.
	/// </summary>
	private void UpdateQuad()
	{
		if (_quad != null)
		{
			_quad.Data = MakeQuad(_sprite);
		}
	}

	/// <summary>
	/// Returns the current quad for this sprite.
	/// </summary>
	private AtlasQuad MakeQuad(AtlasSprite sprite)
	{
		Vector2 size = sprite.Size;
		Vector2 spriteOffset = sprite.Offset;
		if ((_uvRotFlip & 4) != 0)
		{
			spriteOffset.X = 0f - spriteOffset.X;
		}
		Rect rect = new Rect(Location - size / 2f + Offset + spriteOffset, in size).Inflate(_inflation, _inflation);
		AtlasQuad quad = new AtlasQuad(rect, _color, _animationStartTime, _animationSpeedFactor, sprite, _shipScale, _uvRotFlip & 3, (_uvRotFlip & 4) != 0);
		quad.RotateAround(Location, Rotation);
		return quad;
	}
}
