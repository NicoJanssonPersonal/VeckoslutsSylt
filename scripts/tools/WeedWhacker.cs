using Godot;
using System;

public partial class WeedWhacker : Tools
{
	[Export] private Node3D _spinyBlade, _idleState, _useState;
	
	private bool _inUse = false;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		base._Ready();
	}
	public override void useTool()
	{
		_inUse = true;
	}

	public override void stopUsingTool()
	{
		_inUse = false;
	}
	public override void _Process(double delta)
	{
		_spinyBlade.RotateY((20 * Mathf.Tau) * (float)delta);
	}
	private void ChangeStateOfWhacker()
	{
		if (_inUse)
		{
			_idleState.Visible = false;
			_useState.Visible = true;
		}else
		{
			_useState.Visible = false;
			_idleState.Visible = true;
		}
	}
}
