using Godot;
using System;

public partial class PoisonGun : Tools
{
	[Export] private float _hitInterval = 0.05f;
	[Export] private float _sprayRadius = 1.5f;
	[Export] private GpuParticles3D _sprayParticles;
	private bool _inUse = false;
	private float _hitTimer = 0f;
	private SphereShape3D _sprayShape;
	private PhysicsShapeQueryParameters3D _sprayQuery;

	public override void _Ready()
	{
		base._Ready();

		// Pre-allocate the physics query once instead of every 0.05 seconds
		_sprayShape = new SphereShape3D { Radius = _sprayRadius };
		_sprayQuery = new PhysicsShapeQueryParameters3D
		{
			Shape = _sprayShape,
			CollideWithBodies = true,
			CollideWithAreas = true // Enable in case Weed uses an Area3D hitbox
		};
	}

	public override void useTool()
	{
		base.useTool();
		if (_inUse) return;

		_inUse = true;
		_hitTimer = 0f;

		if (_sprayParticles != null) _sprayParticles.Emitting = true;

		_animPlayer.SpeedScale = 1f;
		_animPlayer.Play("use");
		_audioStreamPlayer3D.Play();
	}

	public override void stopUsingTool()
	{
		if (!_inUse) return;

		_inUse = false;
		if (_sprayParticles != null) _sprayParticles.Emitting = false;

		_animPlayer.Stop();
		_audioStreamPlayer3D.Stop();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_inUse) return;

		if (!_animPlayer.IsPlaying()) _animPlayer.Play("use");
		if (!_audioStreamPlayer3D.Playing) _audioStreamPlayer3D.Play();

		_hitTimer -= (float)delta;
		if (_hitTimer <= 0f)
		{
			ApplyPoisonSpray();
			_hitTimer = _hitInterval;
		}
	}

	private void ApplyPoisonSpray()
	{
		if (!_raycast.IsColliding()) return;

		// Works whether the ray hits a Weed directly OR hits the ground next to weeds
		Vector3 hitPoint = _raycast.GetCollisionPoint();
		_sprayQuery.Transform = new Transform3D(Basis.Identity, hitPoint);

		var spaceState = GetWorld3D().DirectSpaceState;
		var results = spaceState.IntersectShape(_sprayQuery, 32);

		foreach (var result in results)
		{
			if (result["collider"].AsGodotObject() is Weed nearbyWeed)
			{
				nearbyWeed.TakeDamageOverTime(_damage);
			}
		}
	}
}