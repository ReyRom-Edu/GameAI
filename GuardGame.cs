using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace MonoGameAiPatterns;

public sealed class GuardGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch spriteBatch = null!;
    private Texture2D pixel = null!;
    private readonly Player player = new(new Vector2(450, 455));

    private readonly World world = new();

    private readonly GuardBehavior behavior = new GuardBehavior();

    public GuardGame()
    {
        graphics = new GraphicsDeviceManager(this);
        graphics.PreferredBackBufferWidth = 900;
        graphics.PreferredBackBufferHeight = 520;
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void LoadContent()
    {
        spriteBatch = new SpriteBatch(GraphicsDevice);
        pixel = new Texture2D(GraphicsDevice, 1, 1);
        pixel.SetData(new[] { Color.White });
    }

    protected override void Update(GameTime gameTime)
    {
        if (Keyboard.GetState().IsKeyDown(Keys.Escape)) Exit();
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        player.Update(world, dt);
        foreach (Enemy guard in world.Guards)
            guard.CanSee = EnemyVision.CanSee(guard, player, world);

        behavior.UpdateAlarm(player, world);
        foreach (Enemy guard in world.Guards)
            behavior.Update(guard, player, world, dt);

        Window.Title = $"Красный — {world.Guards[0].State}     Фиолетовый — {world.Guards[1].State}";
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.White);
        spriteBatch.Begin();
        foreach (Enemy guard in world.Guards)
        {
            DrawVision(guard);
            foreach (Vector2 p in guard.PatrolPoints)
                DrawRect(new Rectangle((int)p.X - 3, (int)p.Y - 3, 6, 6), guard.Tint);
        }
        foreach (Rectangle wall in world.Walls) DrawRect(wall, Color.LightGray);
        DrawRect(new Rectangle((int)player.Position.X - 12, (int)player.Position.Y - 12, 24, 24), Color.DodgerBlue);
        foreach (Enemy enemy in world.Guards)
            DrawRect(new Rectangle((int)enemy.Position.X - 14, (int)enemy.Position.Y - 14, 28, 28), enemy.Tint);
        spriteBatch.End();
        base.Draw(gameTime);
    }

    private void DrawVision(Enemy enemy)
    {
        Color color = EnemyVision.CanSee(enemy, player, world) ? Color.ForestGreen : Color.Goldenrod;
        Vector2 previous = enemy.Position;
        for (int i = 0; i <= 32; i++)
        {
            float angle = enemy.FacingAngle - EnemyVision.FieldOfView / 2f
                + EnemyVision.FieldOfView * i / 32f;
            Vector2 point = enemy.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * EnemyVision.Range;
            DrawLine(previous, point, color);
            previous = point;
        }
        DrawLine(previous, enemy.Position, color);
        DrawLine(enemy.Position, enemy.Position + new Vector2(MathF.Cos(enemy.FacingAngle),
            MathF.Sin(enemy.FacingAngle)) * 30f, Color.DarkRed);
    }

    private void DrawLine(Vector2 from, Vector2 to, Color color)
    {
        Vector2 delta = to - from;
        spriteBatch.Draw(pixel, from, null, color, MathF.Atan2(delta.Y, delta.X),
            Vector2.Zero, new Vector2(delta.Length(), 2f), SpriteEffects.None, 0f);
    }
    private void DrawRect(Rectangle rectangle, Color color) => spriteBatch.Draw(pixel, rectangle, color);
}

public sealed class Player(Vector2 position)
{
    public Vector2 Position { get; private set; } = position;
    public Vector2 Velocity { get; private set; }

    public void Update(World world, float dt)
    {
        KeyboardState keyboard = Keyboard.GetState();
        Vector2 direction = Vector2.Zero;
        if (keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A)) direction.X--;
        if (keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D)) direction.X++;
        if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W)) direction.Y--;
        if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S)) direction.Y++;
        if (direction != Vector2.Zero) direction.Normalize();
        Velocity = direction * 180f;
        Vector2 next = Position + Velocity * dt;
        if (!world.IsBlocked(next, 16f)) Position = Vector2.Clamp(next, new Vector2(16), new Vector2(884, 504));
    }
}

public enum GuardState { Patrol, Chase, Assist, Investigate, Search, Return }

public sealed class Enemy(Color tint, Vector2[] route)
{
    public Color Tint { get; } = tint;
    public Vector2[] PatrolPoints { get; } = route;
    public Vector2 Position { get; set; } = route[^1];
    public int TargetIndex { get; set; }
    public float FacingAngle { get; set; } = -MathHelper.PiOver2;
    public float Speed { get; set; } = 120f;
    public bool CanSee { get; set; }
    public GuardState State { get; set; } = GuardState.Patrol;
    public float SearchTimer { get; set; }
    public Vector2 LastKnownPosition { get; set; }
}

public sealed class World
{
    public Enemy[] Guards { get; } =
    [
        new(Color.IndianRed, [new(110,100), new(310,100), new(310,420), new(110,420)]),
        new(Color.MediumPurple, [new(590,100), new(790,100), new(790,420), new(590,420)])
    ];
    public Vector2? Alarm { get; set; }
    public Rectangle[] Walls { get; } = [new(410, 145, 80, 230)];

    public bool IsBlocked(Vector2 position, float radius = 0f) => Walls.Any(w =>
        position.X >= w.Left - radius && position.X <= w.Right + radius &&
        position.Y >= w.Top - radius && position.Y <= w.Bottom + radius);
}
