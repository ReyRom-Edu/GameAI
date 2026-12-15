using static MonoGameAiPatterns.GuardState;

namespace MonoGameAiPatterns;

public sealed class GuardBehavior : IEnemyBehavior
{
    // Вызывается один раз за кадр. Свойство CanSee уже вычислено для обоих охранников.
    public void UpdateAlarm(Player player, World world)
    {
        // TODO: Обновите world.Alarm (координаты игрока или null).
    }

    // Вызывается отдельно для каждого охранника. dt задано в секундах.
    public void Update(Enemy guard, Player player, World world, float dt)
    {
        // TODO: Реализуйте переходы между состояниями и вызовите нужное действие.
        // Investigate и Return возвращают true при достижении цели.
        // LookAround только поворачивает охранника.
        Actions.Patrol(guard, world, dt);
    }
}
