using Halfling;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Graphics;

/// <summary>
/// Scales a bullet's size as its penetration is reduced.
/// </summary>
internal class BulletSpriteScaler : SceneComponent
{
	private readonly IBulletComponentFactor? _factorFrom;

	private readonly float _factorFromExponent;

	private readonly Vector2? _lerpScaleFrom;

	private readonly Time _lerpTime;

	private readonly Vector2 _baseOffset;

	private Time _lifetime;

	/// <summary>
	/// Creates a new BulletSpriteScaler.
	/// </summary>
	public BulletSpriteScaler(IBulletComponentFactor? factorFrom, float factorFromExponent, Vector2? lerpScaleFrom, Time lerpTime, Vector2 baseOffset)
	{
		_factorFrom = factorFrom;
		_factorFromExponent = factorFromExponent;
		_lerpScaleFrom = lerpScaleFrom;
		_lerpTime = lerpTime;
		_baseOffset = baseOffset;
		UpdateBucket = 17;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
		Vector2 scale = Vector2.One;
		if (_lerpScaleFrom.HasValue)
		{
			float t = Mathx.InverseLerp(0f, _lerpTime, _lifetime);
			scale = Vector2.Lerp(_lerpScaleFrom.Value, in scale, t);
		}
		if (_factorFrom != null)
		{
			scale *= Mathx.Pow(_factorFrom.Factor, _factorFromExponent);
		}
		Node.Scale = scale;
		Node.Location = scale * _baseOffset;
		_lifetime += root.Clock.DeltaTime;
	}
}
