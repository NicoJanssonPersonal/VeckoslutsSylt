using Godot;
using System;

public partial class OldMan : StaticBody3D
{
    [Export] private AnimationPlayer _animPlayer;

	public override void _Ready()
	{
        Animation idleAnim = _animPlayer.GetAnimation("idle");
        idleAnim.LoopMode = Animation.LoopModeEnum.Linear;
        _animPlayer.Play("idle");

        EventBus.Instance.ToolPurchased += backflip;
	}

    public void backflip(int toolIndex)
    {
        Animation flipAnim = _animPlayer.GetAnimation("flip");
        flipAnim.LoopMode = Animation.LoopModeEnum.None;
        _animPlayer.Play("flip", customBlend: 0.2);
        _animPlayer.Queue("idle");
    }

    public override void _ExitTree()
    {
       	if (EventBus.Instance != null)
		{
			EventBus.Instance.ToolPurchased -= backflip;
		} 
    }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
