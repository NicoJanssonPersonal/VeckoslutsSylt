using Godot;
using System;

public partial class Settings : CanvasLayer
{
	[Export] private Button _applyButton;
	[Export] private LineEdit _sensitivtyInput, _volumeInput;
	[Export] private HSlider _volumeSlider;

	public const string SavePath = "user://settings.cfg";
	public static float MouseSensitivity { get; private set; } = 0.0001f;
	public static float Volume { get; private set; } = 50f;

	public override void _Ready()
	{
		if (_applyButton != null)
		{
			_applyButton.Pressed += ApplySettings;
		}
		if (_volumeSlider != null)
		{
			_volumeSlider.MinValue = 0;
			_volumeSlider.MaxValue = 100;
			_volumeSlider.ValueChanged += OnVolumeSliderChanged;
		}
		if (_volumeInput != null)
		{
			_volumeInput.TextSubmitted += OnVolumeTextSubmitted;
		}

		LoadData();

		if (_sensitivtyInput != null)
		{
			_sensitivtyInput.Text = (MouseSensitivity * 1000f).ToString();
		}
		if (_volumeInput != null)
		{
			_volumeInput.Text = Volume.ToString("0");
		}
		if (_volumeSlider != null)
		{
			_volumeSlider.SetValueNoSignal(Volume);
		}
	}

	private void OnVolumeSliderChanged(double newValue)
	{
		float clamped = Mathf.Clamp((float)newValue, 0f, 100f);
		if (_volumeInput != null)
		{
			_volumeInput.Text = clamped.ToString("0");
		}

		ApplyAudioVolume(clamped);
	}

	private void OnVolumeTextSubmitted(string newText)
	{
		if (float.TryParse(newText, out float parsed))
		{
			parsed = Mathf.Clamp(parsed, 0f, 100f);
			_volumeSlider.Value = parsed;
		}
	}

	private void ApplySettings()
	{
		if (!float.TryParse(_sensitivtyInput.Text, out float parsedSens))
		{
			GD.PushWarning("Invalid sensitivity input, reverting to default.");
			parsedSens = 1f;
		}
		if (!float.TryParse(_volumeInput.Text, out float parsedVolume))
		{
			GD.PushWarning("Invalid volume input, reverting to default.");
			parsedVolume = 50f;
		}

		parsedVolume = Mathf.Clamp(parsedVolume, 0f, 100f);
		MouseSensitivity = parsedSens / 1000f;
		Volume = parsedVolume;

		if (_volumeSlider != null)
		{
			_volumeSlider.SetValueNoSignal(Volume);
		}
		ApplyAudioVolume(Volume);

		var config = new ConfigFile();
		config.SetValue("Settings", "Sens", MouseSensitivity);
		config.SetValue("Settings", "volume", Volume);

		Error err = config.Save(SavePath);
		if (err != Error.Ok)
		{
			GD.PrintErr($"Failed to save config: {err}");
		}

		GetTree().Paused = false;
		EventBus.Instance.EmitSignal(EventBus.SignalName.ReOpenMainMenu);
		this.Visible = false;
	}

	public static void LoadData()
	{
		var config = new ConfigFile();
		Error err = config.Load(SavePath);
		if (err != Error.Ok)
		{
			MouseSensitivity = 0.05f;
			Volume = 50f;
			ApplyAudioVolume(Volume);
			return;
		}

		MouseSensitivity = (float)config.GetValue("Settings", "Sens", 1f / 1000f);
		Volume = (float)config.GetValue("Settings", "volume", 50f);
		ApplyAudioVolume(Volume);
	}

	private static void ApplyAudioVolume(float volumePercent)
	{
		int masterBusIndex = AudioServer.GetBusIndex("Master");
		
		float linear = Mathf.Clamp(volumePercent / 100f, 0.0001f, 1f);
		float db = volumePercent <= 0f ? -80f : Mathf.LinearToDb(linear);
		
		AudioServer.SetBusVolumeDb(masterBusIndex, db);
		AudioServer.SetBusMute(masterBusIndex, volumePercent <= 0f);
	}
}