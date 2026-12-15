using Microsoft.Xna.Framework;

namespace MonoGameAiPatterns;

public interface IEnemyBehavior
{
    void Update(Enemy enemy, Player player, World world, float dt);
}

public static class BehaviorMath
{
    public static Vector2 StepTowards(Vector2 position, Vector2 target, float speed, float dt)
    {
        Vector2 delta = target - position;
        float distance = delta.Length();
        if (distance == 0f) return position;
        return position + delta / distance * MathF.Min(speed * dt, distance);
    }

    public static Vector2 SafeNormalize(Vector2 vector) => vector == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(vector);
}

public static class EnemyVision
{
    public const float Range = 190f;
    public const float FieldOfView = MathHelper.PiOver2;

    public static bool InSector(Vector2 origin, float facing, Vector2 target)
    {
        Vector2 delta = target - origin;
        if (delta.LengthSquared() > Range * Range) return false;
        if (delta == Vector2.Zero) return true;
        float targetAngle = MathF.Atan2(delta.Y, delta.X);
        float difference = MathHelper.WrapAngle(targetAngle - facing);
        return MathF.Abs(difference) <= FieldOfView / 2f;
    }

    public static bool CanSee(Enemy enemy, Player player, World world)
    {
        if (!InSector(enemy.Position, enemy.FacingAngle, player.Position)) return false;
        foreach (Rectangle wall in world.Walls)
            if (IntersectsWall(enemy.Position, player.Position, wall)) return false;
        return true;
    }

    public static bool IntersectsWall(Vector2 from, Vector2 to, Rectangle wall)
    {
        Vector2 delta = to - from;
        float enter = 0f, exit = 1f;
        return Clip(from.X, delta.X, wall.Left, wall.Right, ref enter, ref exit)
            && Clip(from.Y, delta.Y, wall.Top, wall.Bottom, ref enter, ref exit);
    }

    private static bool Clip(float origin, float delta, float min, float max,
                             ref float enter, ref float exit)
    {
        if (delta == 0f) return origin >= min && origin <= max;
        float a = (min - origin) / delta, b = (max - origin) / delta;
        if (a > b) (a, b) = (b, a);
        enter = MathF.Max(enter, a);
        exit = MathF.Min(exit, b);
        return enter <= exit;
    }
}
public static class Actions
{
    public static void Patrol(Enemy guard, World world, float dt)
    {
        if (Return(guard, world, dt))
            guard.TargetIndex = (guard.TargetIndex + 1) % guard.PatrolPoints.Length;
    }

    public static bool Return(Enemy guard, World world, float dt) =>
        Move(guard, guard.PatrolPoints[guard.TargetIndex], world, dt, 0f);

    public static void Chase(Enemy guard, Player player, World world, float dt) =>
        Move(guard, player.Position, world, dt, 30f);

    public static void Assist(Enemy guard, World world, float dt) =>
        Move(guard, guard.LastKnownPosition, world, dt, 90f);

    public static bool Investigate(Enemy guard, World world, float dt) =>
        Move(guard, guard.LastKnownPosition, world, dt, guard == world.Guards[0] ? 8f : 52f);

    public static void LookAround(Enemy guard, float dt) =>
        guard.FacingAngle = MathHelper.WrapAngle(guard.FacingAngle + MathHelper.TwoPi * dt / 3f);

    // Возвращает true, как только охранник подошел на нужное расстояние.
    private static bool Move(Enemy guard, Vector2 goal, World world, float dt, float stop)
    {
        Vector2 next = Waypoint(guard.Position, goal, world.Walls[0]);
        Vector2 delta = next - guard.Position;
        if (delta != Vector2.Zero)
            guard.FacingAngle = MathF.Atan2(delta.Y, delta.X);
        float remaining = delta.Length() - (next == goal ? stop : 0f);
        if (remaining <= 0.01f) return next == goal;
        float step = MathF.Min(guard.Speed * dt, remaining);
        guard.Position = BehaviorMath.StepTowards(guard.Position, next, step, 1f);
        return next == goal && step >= remaining;
    }

    // Кратчайший путь вокруг прямоугольной стены через один или два угла.
    private static Vector2 Waypoint(Vector2 start, Vector2 goal, Rectangle wall)
    {
        wall.Inflate(14, 14);
        bool Clear(Vector2 a, Vector2 b) => !EnemyVision.IntersectsWall(a, b, wall);
        if (Clear(start, goal)) return goal;
        wall.Inflate(1, 1);
        Vector2[] corners = [new(wall.Left, wall.Top), new(wall.Right, wall.Top),
            new(wall.Right, wall.Bottom), new(wall.Left, wall.Bottom)];
        wall.Inflate(-1, -1);
        float best = float.MaxValue;
        Vector2 next = start;
        foreach (var a in corners)
        foreach (var b in corners)
        {
            if (Vector2.Distance(start, a) < 0.001f || !Clear(start,a) || !Clear(a,b) || !Clear(b,goal)) continue;
            float length = Vector2.Distance(start,a) + Vector2.Distance(a,b) + Vector2.Distance(b,goal);
            if (length < best) { best = length; next = a; }
        }
        return next;
    }
}
