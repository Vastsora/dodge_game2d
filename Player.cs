using Godot;  // 引入 Godot 引擎 API，提供 Area2D、Vector2、Input 等类型和功能。
using System; // 引入 .NET 基础库，这里主要使用 Math.Clamp()。

public partial class Player : Area2D
{
	// Don't forget to rebuild the project so the editor knows about the new signal.
	[Signal]
	public delegate void HitEventHandler();

	[Export] // 将属性暴露给 Godot Inspector，可以直接在编辑器中修改。
	public int Speed { get; set; } = 4000; // 玩家最大移动速度，单位是像素/秒。

	[Export] public float Acceleration { get; set; } = 3000f; // 起步加速度：很大，按下后几乎立刻达到全速。
	[Export] public float TurnAcceleration { get; set; } = 4500f; // 反向/转向时更大的加速度，避免转向发飘。
	[Export] public float Friction { get; set; } = 5f; // 松手后的衰减系数（指数衰减）：越小滑得越远、越平滑。

	public Vector2 ScreenSize; // 保存游戏视口的宽度和高度，用于限制玩家活动范围。

	private Vector2 _velocity = Vector2.Zero; // 当前速度，需要跨帧保留，惯性才有意义。
	private AnimatedSprite2D _sprite;         // 缓存动画节点，避免每帧 GetNode。

	// 节点进入场景树时调用，只执行一次。
	public override void _Ready()
	{
		_sprite = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		ScreenSize = GetViewportRect().Size; // 获取当前游戏视口的尺寸，例如 1280×720。
		Hide();
	}

	// 每帧调用一次；delta 是距离上一帧经过的时间（秒）。
	// 每帧调用一次；delta 是距离上一帧经过的时间（秒）。
	public override void _Process(double delta)
	{
		if (!Visible) return; // 玩家隐藏（未开始或已被击中）时不处理移动。

		float dt = (float)delta;

		// GetVector 读取输入方向，已自动归一化，斜向不会变快。
		Vector2 inputDir = Input.GetVector("move_left", "move_right", "move_up", "move_down");

		if (inputDir != Vector2.Zero)
		{
			Vector2 targetVelocity = inputDir * Speed;

			// 当前速度与输入方向点积为负，说明在反向或急转，用更大的加速度。
			float accel = _velocity.Dot(inputDir) < 0 ? TurnAcceleration : Acceleration;

			_velocity = _velocity.MoveToward(targetVelocity, accel * dt);
		}
		else
		{
			// 指数衰减：速度越大衰减越快，越接近 0 越柔和，与帧率无关。
			float t = 1f - Mathf.Exp(-Friction * dt);
			_velocity = _velocity.Lerp(Vector2.Zero, t);
		}

		// 只要还在运动（含滑行阶段）就播放动画，速度低于 5 像素/秒视为停止。
		if (_velocity.LengthSquared() > 25f)
		{
			_sprite.Play();
		}
		else
		{
			_velocity = Vector2.Zero; // 速度极小时直接归零，避免无限微小漂移。
			_sprite.Stop();
		}

		// 位移 = 速度 × 帧间隔，与帧率无关。
		Position += _velocity * dt;

		// 限制玩家位置在视口内。
		Vector2 clamped = new Vector2(
			Math.Clamp(Position.X, 0, ScreenSize.X),
			Math.Clamp(Position.Y, 0, ScreenSize.Y)
		);

		// 撞到边界时清掉对应轴的速度，避免贴墙积累惯性。
		if (clamped.X != Position.X) _velocity.X = 0;
		if (clamped.Y != Position.Y) _velocity.Y = 0;
		Position = clamped;

		// 根据实际速度选择动画，并复位另一个轴的翻转，避免精灵颠倒。
		if (_velocity.X != 0)
		{
			_sprite.Animation = "walk";
			_sprite.FlipH = _velocity.X < 0;
			_sprite.FlipV = false;
		}
		else if (_velocity.Y != 0)
		{
			_sprite.Animation = "up";
			_sprite.FlipV = _velocity.Y > 0;
			_sprite.FlipH = false;
		}
	}

	// We also specified this function name in PascalCase in the editor's connection window.
	private void OnBodyEntered(Node2D body)
	{
		Hide(); // Player disappears after being hit.
		EmitSignal(SignalName.Hit);
		// Must be deferred as we can't change physics properties on a physics callback.
		GetNode<CollisionShape2D>("CollisionShape2D").SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
	}

	public void Start(Vector2 position)
	{
		Position = position;
		_velocity = Vector2.Zero; // 重生时清掉残留的惯性。
		Show();
		GetNode<CollisionShape2D>("CollisionShape2D").Disabled = false;
	}
}
