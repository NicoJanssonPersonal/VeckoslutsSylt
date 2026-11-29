using System;
using Godot;

public partial class BajsKastarn : Node3D
{
	[Export] private Area3D poopTargetArea;
	[Export] private MeshInstance3D[] poops;
	[Export] private float throwDuration = 1.0f;
	[Export] private float arcHeight = 4.0f;
    [Export] private int minWaitTime = 10;
    [Export] private int maxWaitTime = 60;

	public override void _Ready()
	{
		RandomlyExecuteLoop();
	}

	private async void RandomlyExecuteLoop()
	{
		while (IsInsideTree())
		{
			float waitTime = (float)GD.RandRange(minWaitTime, maxWaitTime);
			await ToSignal(GetTree().CreateTimer(waitTime), SceneTreeTimer.SignalName.Timeout);

			if (!IsInsideTree()) return;

			ThrowPoop();
		}
	}

	private void ThrowPoop()
	{
		if (poops == null || poops.Length == 0 || poopTargetArea == null) return;

		int randomPoopIndex = GD.RandRange(0, poops.Length - 1);
		MeshInstance3D template = poops[randomPoopIndex];
		MeshInstance3D projectile = (MeshInstance3D)template.Duplicate();

		GetTree().CurrentScene.AddChild(projectile);
		projectile.Visible = true;
		projectile.GlobalPosition = GlobalPosition;

		Vector3 startPos = GlobalPosition;
		Vector3 targetPos = GetRandomPointInArea(poopTargetArea);
		targetPos.Y = 0f;

		Tween tween = CreateTween();

		tween.TweenMethod(
			Callable.From<float>(t => AnimateThrowArc(projectile, startPos, targetPos, t)),
			0.0f,
			1.0f,
			throwDuration
		);

		tween.Parallel().TweenProperty(
			projectile,
			"rotation_degrees",
			new Vector3(GD.RandRange(360, 720), GD.RandRange(360, 720), 0),
			throwDuration
		);

		tween.Finished += () => OnPoopLanded(projectile, randomPoopIndex);
	}

	private void AnimateThrowArc(Node3D projectile, Vector3 start, Vector3 end, float t)
	{
		Vector3 currentPos = start.Lerp(end, t);

		currentPos.Y += arcHeight * 4.0f * t * (1.0f - t);

		projectile.GlobalPosition = currentPos;
	}

	private Vector3 GetRandomPointInArea(Area3D area)
	{
		CollisionShape3D colShape = area.GetNodeOrNull<CollisionShape3D>("CollisionShape3D");
		if (colShape == null) return area.GlobalPosition;

		Vector3 localOffset = Vector3.Zero;

		if (colShape.Shape is BoxShape3D box)
		{
			Vector3 halfSize = box.Size * 0.5f;
			localOffset = new Vector3(
				(float)GD.RandRange(-halfSize.X, halfSize.X),
				0f, // Land on the surface height of the area
				(float)GD.RandRange(-halfSize.Z, halfSize.Z)
			);
		}
		else if (colShape.Shape is CylinderShape3D cylinder)
		{
			float angle = (float)GD.RandRange(0, Mathf.Tau);
			float radius = cylinder.Radius * Mathf.Sqrt((float)GD.RandRange(0.0, 1.0));
			localOffset = new Vector3(
				Mathf.Cos(angle) * radius,
				0f,
				Mathf.Sin(angle) * radius
			);
		}

		return colShape.ToGlobal(localOffset);
	}

	private async void OnPoopLanded(MeshInstance3D projectile, int PoopIndex)
	{


		float Fertilazation = PoopIndex + 1;
		EventBus.Instance.EmitSignal(EventBus.SignalName.PoopLanded, projectile.GlobalPosition, Fertilazation);

		await ToSignal(GetTree().CreateTimer(2.0f), SceneTreeTimer.SignalName.Timeout);
		if (GodotObject.IsInstanceValid(projectile))
		{
			projectile.QueueFree();
		}
	}
}
