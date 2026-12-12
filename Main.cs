using Godot;
using System;

public partial class Main : Node
{
	[Export] 
	public PackedScene MobScene {get; set; }

	private int _score;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
	public void NewGame()
		{
			_score = 0;
			var player = GetNode<Player>("Player");
			var startPosition = GetNode<Marker2D>("StartPosition");
			player.Start(startPosition.Position);

			GetTree().CallGroup("mobs", Node.MethodName.QueueFree);

			var hud = GetNode<HUD>("HUD");
			hud.UpdateScore(_score);
			hud.ShowMessage("准备好！");


			GetNode<Timer>("StartTimer").Start();
		}
	public void GameOver()
	{
		GetNode<HUD>("HUD").ShowGameOver();
		GetNode<Timer>("MobTimer").Stop();
		GetNode<Timer>("ScoreTimer").Stop();
	}

	private void OnStartTimerTimeout()
	{
		GetNode<Timer>("ScoreTimer").Start();
		GetNode<Timer>("MobTimer").Start();
	}
	private void OnScoreTimerTimeout()
	{
		_score++;
		GetNode<HUD>("HUD").UpdateScore(_score);
	}
	
	private void OnMobTimerTimeout()
	{
		var mob = (Mob)MobScene.Instantiate();

		var mobSpawnLocation = GetNode<PathFollow2D>("MobPath/MobSpawnLocation");
		mobSpawnLocation.ProgressRatio = GD.Randf();
		float direciton = mobSpawnLocation.Rotation + Mathf.Pi / 2 + (float)GD.RandRange(-Mathf.Pi / 4, Mathf.Pi / 4);
		var velocity = new Vector2((float)GD.RandRange(10.0, 2000.0), 0).Rotated(direciton);
		
		mob.Position = mobSpawnLocation.Position;
		mob.Rotation = direciton;
		mob.LinearVelocity = velocity;

		AddChild(mob);


	}
}
