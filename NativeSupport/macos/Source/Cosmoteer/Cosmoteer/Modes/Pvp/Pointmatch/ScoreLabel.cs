using System;
using Halfling;
using Halfling.Audio;
using Halfling.Gui;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch;

/// <summary>
/// Displays and keeps up-to-date a label containing the player's current points.
/// </summary>
internal class ScoreLabel : Label, IDisposable
{
	private const float LERP_DURATION = 0.5f;

	private readonly PointmatchGameModeManager _mode;

	private int? _prevPoints;

	private int _newPoints;

	private Time _prevPointsTime = Time.MinValue;

	private Time _lerpDuration;

	private SoundInstance? _tickUpSound;

	private SoundInstance? _tickDownSound;

	/// <summary>
	/// Gets or sets whether this label should be updated to match the current score.
	/// </summary>
	public bool UpdatingEnabled { get; set; } = true;

	/// <summary>
	/// Creates a new ScoreLabel that always displays the amount of points earned by the local player.
	/// </summary>
	public ScoreLabel(PointmatchGameModeManager mode)
	{
		if (mode == null)
		{
			throw new ArgumentNullException("mode");
		}
		_mode = mode;
		BeforeFrameDraw += OnBeforeFrameDraw;
		Deactivated += OnDeactivated;
	}

	/// <summary>
	/// Stops the point tick sounds from playing, if any.
	/// </summary>
	public void Dispose()
	{
		StopTickSounds();
	}

	/// <summary>
	/// Called every frame before the GUI is rendered.
	/// </summary>
	private void OnBeforeFrameDraw(object? sender, EventArgs e)
	{
		if (UpdatingEnabled)
		{
			double t = Mathx.InverseLerp(_prevPointsTime, _prevPointsTime + _lerpDuration, App.Clock.Time);
			int points = Mathx.Lerp(_prevPoints ?? _newPoints, _newPoints, t);
			if (_mode.SimMode.LocalTeamScore != _newPoints)
			{
				_prevPoints = points;
				_prevPointsTime = App.Clock.Time;
				int pointDelta = _mode.SimMode.LocalTeamScore - _newPoints;
				_lerpDuration = Mathx.Min(0.5f, (pointDelta <= 0) ? ((((float)(-pointDelta) - 0.5f) * (float?)_mode.Rules.PointsTickDownSound.Sounds?[0].Duration) ?? ((float)Time.MaxValue)) : ((((float)pointDelta - 0.5f) * (float?)_mode.Rules.PointsTickUpSound.Sounds?[0].Duration) ?? ((float)Time.MaxValue)));
				_newPoints = _mode.SimMode.LocalTeamScore;
			}
			Text = points.ToString("n0");
			if (_mode.SimMode.LocalTeamScore > points)
			{
				PlayTickUpSound();
			}
			else if (_mode.SimMode.LocalTeamScore < points)
			{
				PlayTickDownSound();
			}
			else
			{
				StopTickSounds();
			}
		}
	}

	/// <summary>
	/// Called when this label is deactivated.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		StopTickSounds();
	}

	/// <summary>
	/// Starts playing the "money tick up" sound if it is not already playing.
	/// Stops playing the "money tick down" sound if it is playing.
	/// </summary>
	private async void PlayTickUpSound()
	{
		if (_tickDownSound != null)
		{
			_tickDownSound.Loop = false;
		}
		if (_tickUpSound == null)
		{
			_tickUpSound = App.Audio.Play(_mode.Rules.PointsTickUpSound, _mode.Game.Gui.InterfaceAudioGroup, loop: true);
			if (_tickUpSound != null)
			{
				await _tickUpSound.UntilStopped();
			}
			_tickUpSound = null;
		}
	}

	/// <summary>
	/// Starts playing the "money tick down" sound if it is not already playing.
	/// Stops playing the "money tick up" sound if it is playing.
	/// </summary>
	private async void PlayTickDownSound()
	{
		if (_tickUpSound != null)
		{
			_tickUpSound.Loop = false;
		}
		if (_tickDownSound == null)
		{
			_tickDownSound = App.Audio.Play(_mode.Rules.PointsTickDownSound, AudioGroups.Interface, loop: true);
			if (_tickDownSound != null)
			{
				await _tickDownSound.UntilStopped();
			}
			_tickDownSound = null;
		}
	}

	/// <summary>
	/// Stops the money tick sounds from playing if they are playing.
	/// </summary>
	private void StopTickSounds()
	{
		if (_tickDownSound != null)
		{
			_tickDownSound.Loop = false;
		}
		if (_tickUpSound != null)
		{
			_tickUpSound.Loop = false;
		}
	}
}
