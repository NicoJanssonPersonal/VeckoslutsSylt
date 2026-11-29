using Godot;
using System;

public partial class Endscreen : Control
{
	[Export] private Label weedsCleared, cashEarned;
	[Export] private Button quitButton, keepPlayingButton, restartButton;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		quitButton.Pressed += OnQuitButtonPressed;
		keepPlayingButton.Pressed += OnKeepPlayingPressed;
		restartButton.Pressed += OnRestartButtonPressed;
		EventBus.Instance.TotalMoneyEarntAndWeedsCut += populateLabels;
	}
	private void populateLabels(float money, int weeds)
	{
		weedsCleared.Text = "Total weeds cleared | " + weeds.ToString();
		cashEarned.Text = "Total money earnt | " + money.ToString();
	}
	public override void _ExitTree()
	{
		if (EventBus.Instance != null)
		{
			EventBus.Instance.TotalMoneyEarntAndWeedsCut -= populateLabels;
		}
	}

	private void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
	private void OnRestartButtonPressed()
    {
		Gamemanager.ResetSaveData();
		GetTree().Paused = false;
		GetTree().ReloadCurrentScene();
		this.Visible = false;
		Input.MouseMode = Input.MouseModeEnum.Captured;
    }
	private void OnKeepPlayingPressed()
    {
		GetTree().Paused = false;
		this.Visible = false;
		Input.MouseMode = Input.MouseModeEnum.Captured;
		EnviromentAndPoisonController.keepPlaying = true;
    }
}
