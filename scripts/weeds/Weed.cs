using Godot;
using System;

public partial class Weed : StaticBody3D
{
	[Export] public float MaxLife { get; set; } = 15;
	[Export] public float Reward { get; set; } = 0.10f;
	private float _currentLife;

	private bool _isPoisoned = false;
	private float _damagePerSecond = 0f;
	private float _poisonTimeRemaining = 0f;

	public override void _Ready()
	{
		_currentLife = MaxLife;
	}

	public void TakeDamage(int damage)
	{
		_currentLife -= damage;
		if (_currentLife <= 0)
		{
			EventBus.Instance.EmitSignal(EventBus.SignalName.WeedPicked);
			EventBus.Instance.EmitSignal(EventBus.SignalName.UpdateMoney, Reward);
			QueueFree();
		}
	}
	public void TakeDamageOverTime(float totalDamage, float duration = 5.0f)
	{
		if (_isPoisoned) return;

		_isPoisoned = true;
		_poisonTimeRemaining = duration;
		_damagePerSecond = totalDamage / duration;

	}

	public override void _Process(double delta)
	{
		if (!_isPoisoned) return;

		float dt = (float)delta;
		_poisonTimeRemaining -= dt;
		_currentLife -= _damagePerSecond * dt;

		if (_currentLife <= 0f)
		{
			EventBus.Instance.EmitSignal(EventBus.SignalName.WeedPicked);
			EventBus.Instance.EmitSignal(EventBus.SignalName.UpdateMoney, Reward);
			QueueFree();
			return;
		}

		if (_poisonTimeRemaining <= 0f)
		{
			_isPoisoned = false;
			_damagePerSecond = 0f;
		}
	}
}
