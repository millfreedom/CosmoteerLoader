using System;
using System.Threading.Tasks;
using Halfling;
using Halfling.Application;
using Halfling.Logging;
using Halfling.Timing;

namespace Cosmoteer.Game;

internal class AutoSaver
{
	private static Time MAXIMUM_INACTIVITY_TIME = Time.FromSeconds(30.0);

	private readonly GameRoot _game;

	private readonly GameSaveHandler _saveHandler;

	private readonly Clock _clock;

	private Time _lastUpdateTime;

	public AutoSaver(GameRoot game, GameSaveHandler saveHandler)
	{
		_game = game;
		_saveHandler = saveHandler;
		_clock = new Clock();
		_game.ActivatingDelayed += OnGameRootActivated;
		saveHandler.LastSaveTimeChanged += OnLastSaveTimeChanged;
	}

	public async void Update()
	{
		if (_game.MapDisplayFactor > 0f)
		{
			return;
		}
		if (!Settings.AutoSave || !_game.NetManager.IsHost || !_game.NetManager.AllowAutoSave)
		{
			_clock.SetTime(0f);
		}
		else if (!_game.Sim.IsPaused.Confirmed || _IsWithinInactivityTime())
		{
			_clock.Advance(App.Clock.Time - _lastUpdateTime);
			if (_AutoSaveIntervalElapsed() && _CanSave() && !_game.NetManager.IsViewingReplay)
			{
				await AutoSave();
			}
		}
		_lastUpdateTime = App.Clock.Time;
		bool _AutoSaveIntervalElapsed()
		{
			return _clock.Time > Settings.AutoSaveInterval;
		}
		bool _CanSave()
		{
			if (!_saveHandler.IsGameSavingBlocked)
			{
				return _game.Mode.AllowSaveGame;
			}
			return false;
		}
		bool _IsWithinInactivityTime()
		{
			return MAXIMUM_INACTIVITY_TIME >= _game.NetManager.TimeSinceLastProcessedInput;
		}
	}

	/// <summary>
	/// Saves the game without being requested by the player.
	/// </summary>
	public async Task AutoSave()
	{
		if (_game.Mode.IsIronmanModeEnabled)
		{
			await _game.TrySaveIfIronmanAsync(exitingGame: false);
		}
		else
		{
			string saveGameName = $"Auto-Save {DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
			string filepath = Paths.AutoSavesFolder / (saveGameName + ".savedgame");
			await _saveHandler.TrySaveAsAsync(filepath, showSavingDialog: true, showErrorDialog: true, "LoadSaveGame/AutoSaving");
			try
			{
				GameApp.RemoveOldFiles(Paths.AutoSavesFolder, ".savedgame", Mathx.Max(Settings.AutoSavesToKeep, 1));
			}
			catch (Exception e)
			{
				Logger.Log("Attempted to save to: " + filepath);
				ErrorReporter.OnException(e);
			}
		}
		App.Clock.ResetThisFrameElapsedTime();
	}

	private void OnGameRootActivated(object? sender, EventArgs args)
	{
		if (!((IAppState)_game).AlwaysUpdate)
		{
			_lastUpdateTime = App.Clock.Time;
		}
	}

	private void OnLastSaveTimeChanged(object? sender, EventArgs args)
	{
		_clock.SetTime(App.Clock.Time - _saveHandler.LastSaveTime);
		_lastUpdateTime = App.Clock.Time;
	}
}
