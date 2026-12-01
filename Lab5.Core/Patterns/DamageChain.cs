namespace Lab5.Core.Patterns;

/// <summary>
/// Контекст запиту на отримання шкоди, який проходить через ланцюжок обробників.
/// </summary>
public class DamageContext(int rawDamage, double targetResistance, bool ignoreArmor = false)
{
    public int RawDamage { get; } = rawDamage;
    public double TargetResistance { get; } = targetResistance;
    public bool IgnoreArmor { get; } = ignoreArmor;
    public int FinalDamage { get; set; } = rawDamage;
    public List<string> ProcessingSteps { get; } = [];
}

/// <summary>
/// Поведінковий шаблон Chain of Responsibility (Ланцюжок обов'язків):
/// базовий клас обробника етапів розрахунку вхідної шкоди.
/// </summary>
public abstract class DamageHandler
{
    private DamageHandler? _next;

    public DamageHandler SetNext(DamageHandler next)
    {
        _next = next;
        return next;
    }

    public virtual void Handle(DamageContext context)
    {
        _next?.Handle(context);
    }
}

/// <summary>
/// Етап 1: Зменшення шкоди за рахунок опору (Resistance) цілі.
/// </summary>
public class ResistanceReductionHandler : DamageHandler
{
    public override void Handle(DamageContext context)
    {
        if (context.IgnoreArmor)
        {
            context.ProcessingSteps.Add($"Armor ignored: {context.FinalDamage}");
        }
        else
        {
            context.FinalDamage = (int)Math.Floor((1.0 - context.TargetResistance) * context.FinalDamage);
            context.ProcessingSteps.Add($"After {context.TargetResistance:P0} RES: {context.FinalDamage}");
        }

        base.Handle(context);
    }
}

/// <summary>
/// Етап 2: Захист від від'ємної шкоди та опціональне гарантування мінімальної шкоди.
/// </summary>
public class ClampDamageHandler(int minDamage = 0) : DamageHandler
{
    public override void Handle(DamageContext context)
    {
        if (context.RawDamage > 0 && context.FinalDamage < minDamage)
        {
            context.FinalDamage = minDamage;
            context.ProcessingSteps.Add($"Clamped to min {minDamage} DMG");
        }
        else
        {
            context.FinalDamage = Math.Max(0, context.FinalDamage);
        }

        base.Handle(context);
    }
}
