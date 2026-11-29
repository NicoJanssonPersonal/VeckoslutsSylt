using Godot;
using System;

public partial class WeedWhacker : Tools
{
	[Export] private Node3D _spinyBlade, _idleState, _useState;
	[Export] private float _spinUpTime = 0.4f;
	[Export] private float _spinDownTime = 0.8f;
	[Export] private float _hitInterval = 0.1f; // Deals damage 4 times per second while held
	[Export] private AudioStreamPlayer3D _idleSound;
	[Export] private Area3D _bladeArea;

	private bool _inUse = false;
	private float _useSpeed = 20f, _idleSpeed = 0.5f;
	private float _currentSpeed;
	private float _hitTimer = 0f;
	private Tween _speedTween;

	public override void _Ready()
	{
		base._Ready();
		_currentSpeed = _idleSpeed;
		ChangeStateOfWhacker();
	}

	public override void useTool()
	{
		base.useTool();
		// Since your player script likely calls useTool() continuously while holding the button,
		// this guard starts the spin-up once and lets _PhysicsProcess handle the continuous damage.
		if (_inUse) return;

		_inUse = true;
		_hitTimer = 0f; // Ensures the very first hit triggers immediately on click

		_animPlayer.SpeedScale = 1f;
		_animPlayer.Play("use");
		_idleSound.Stop();
		_audioStreamPlayer3D.Play();

		ChangeStateOfWhacker();
		TweenSpeed(_useSpeed, _spinUpTime);
	}

	public override void stopUsingTool()
	{
		if (!_inUse) return;

		_inUse = false;
		_audioStreamPlayer3D.Stop();
		_idleSound.Play();

		ChangeStateOfWhacker();
		TweenSpeed(_idleSpeed, _spinDownTime);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_inUse) return;

		_hitTimer -= (float)delta;
		if (_hitTimer <= 0f)
		{
			ApplyAreaDamage();
			_hitTimer = _hitInterval; // Reset cooldown for the next tick
		}
	}

	private void ApplyAreaDamage()
	{
		// Loops through every Weed or Enemy currently inside the spinning blade's Area3D
		foreach (Node3D body in _bladeArea.GetOverlappingBodies())
		{
			if (body is Weed weed)
			{
				weed.TakeDamage(_damage); // Uses your inherited _damage variable from Tools
			}
		}
	}

	public override void _Process(double delta)
	{
		_spinyBlade.RotateY((_currentSpeed * Mathf.Tau) * (float)delta);
	}

	private void TweenSpeed(float targetSpeed, float duration)
	{
		_speedTween?.Kill();
		_speedTween = CreateTween();
		_speedTween.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
		_speedTween.TweenProperty(this, nameof(_currentSpeed), targetSpeed, duration);
	}

	private void ChangeStateOfWhacker()
	{
		_idleState.Visible = !_inUse;
		_useState.Visible = _inUse;
	}
}