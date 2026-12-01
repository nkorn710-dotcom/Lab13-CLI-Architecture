namespace Lab5.Core.Patterns;

/// <summary>
/// Поведінковий шаблон Strategy (Стратегія):
/// інкапсулює алгоритм розрахунку вихідної атаки персонажа,
/// дозволяючи динамічно змінювати бойову тактику під час виконання гри.
/// </summary>
public interface IAttackStrategy
{
    string Name { get; }
    int CalculateRawDamage(int attackerPower);
}

/// <summary>
/// Стандартна атака: використовує 100% базової сили (PWR) персонажа.
/// </summary>
public class StandardAttackStrategy : IAttackStrategy
{
    public string Name => "Standard";
    public int CalculateRawDamage(int attackerPower) => attackerPower;
}

/// <summary>
/// Посилена (критична) атака: завдає 150% шкоди від базової сили (PWR).
/// </summary>
public class CriticalAttackStrategy : IAttackStrategy
{
    public string Name => "Critical Strike";
    public int CalculateRawDamage(int attackerPower) => (int)Math.Round(attackerPower * 1.5);
}

/// <summary>
/// Швидка комбо-атака: два удари по 65% базової сили (130% сумарно).
/// </summary>
public class ComboAttackStrategy : IAttackStrategy
{
    public string Name => "Combo Strike";
    public int CalculateRawDamage(int attackerPower) => (int)Math.Round(attackerPower * 0.65) * 2;
}
