using Godot;
using System;

public partial class Weed : StaticBody3D
{
	[Export] public float MaxLife { get; set; } = 15f;
	[Export] public float Reward { get; set; } = 0.10f;

	[Export] private MultiMeshInstance3D mmWeeds;
	[Export] private MeshInstance3D weed;

	private float _currentLife;
	private bool _isPoisoned = false;
	private float _damagePerSecond = 0f;
	private float _poisonTimeRemaining = 0f;

	private Gradient _poisonGradient;
	private StandardMaterial3D _uniqueMaterial;

	public override void _Ready()
	{
		_currentLife = MaxLife;

		// 1. Build the gradient ONCE in _Ready() instead of every frame
		_poisonGradient = new Gradient();
		_poisonGradient.SetColor(0, Colors.ForestGreen);  // 0.0 = Healthy (Full Life)
		_poisonGradient.SetColor(1, Colors.DarkViolet);   // 1.0 = Dead (0 Life)
		//_poisonGradient.AddPoint(0.5f, Colors.LightGreen);

		// 2. Grab and DUPLICATE the material so each weed changes color independently
		SetupUniqueMaterial();
	}

	private void SetupUniqueMaterial()
	{
		if (weed != null)
		{
			if (weed.GetActiveMaterial(0) is StandardMaterial3D mat)
			{
				_uniqueMaterial = (StandardMaterial3D)mat.Duplicate();
				weed.SetSurfaceOverrideMaterial(0, _uniqueMaterial);
			}
		}
		else if (mmWeeds != null)
		{
			Material baseMat = mmWeeds.MaterialOverride ?? mmWeeds.Multimesh?.Mesh?.SurfaceGetMaterial(0);
			if (baseMat is StandardMaterial3D mat)
			{
				_uniqueMaterial = (StandardMaterial3D)mat.Duplicate();
				mmWeeds.MaterialOverride = _uniqueMaterial;
			}
		}
        else
        {
            return;
        }
		_uniqueMaterial.AlbedoColor = Colors.ForestGreen;
	}

	public void TakeDamage(int damage)
	{
		_currentLife -= damage;
		if (_currentLife <= 0f)
		{
			Die();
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

		
		float poisonProgress = Mathf.Clamp(Mathf.InverseLerp(MaxLife, 0f, _currentLife), 0f, 1f);
		
		Color plantDeathinessColor = _poisonGradient.Sample(Mathf.Clamp(poisonProgress, 0f, 0.75f));
		

		if (_uniqueMaterial != null)
		{
			_uniqueMaterial.AlbedoColor = plantDeathinessColor;
		}

		if (_currentLife <= 0f)
		{
			Die();
			return;
		}

		if (_poisonTimeRemaining <= 0f)
		{
			_isPoisoned = false;
			_damagePerSecond = 0f;
		}
	}

	private void Die()
	{
		EventBus.Instance.EmitSignal(EventBus.SignalName.WeedPicked);
		EventBus.Instance.EmitSignal(EventBus.SignalName.UpdateMoney, Reward);
		QueueFree();
	}
}
