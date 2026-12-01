using Lab5.Core.Abstractions;
using Lab5.Core.Characters;
using Lab5.Core.Patterns;
using Xunit;

namespace Lab5.Tests.Patterns;

public class BehavioralPatternsTests
{
    private sealed class DummyDisplay : IDisplay
    {
        public void WriteLine(string text) { }
        public void Write(string text) { }
        public string? ReadLine() => null;
    }

    [Fact]
    public void Strategy_ShouldChangeAttackDamageCalculation()
    {
        var game = new GameService(new DummyDisplay());
        var attacker = game.CreateCharacter("Diluc", 200, 40, 0.0);
        var target = game.CreateCharacter("Slime", 200, 10, 0.0);

        game.SetAttackStrategy(new StandardAttackStrategy());
        game.Attack(attacker, target);
        Assert.Equal(160, target.Health);

        game.SetAttackStrategy(new CriticalAttackStrategy());
        game.Attack(attacker, target);
        Assert.Equal(100, target.Health);
    }

    [Fact]
    public void ChainOfResponsibility_ShouldApplyResistanceAndMinimumDamage()
    {
        var game = new GameService(new DummyDisplay());
        game.DamagePipeline = GameService.BuildDefaultDamagePipeline(minDamage: 5);

        var attacker = game.CreateCharacter("Amber", 100, 10, 0.0);
        var tank = game.CreateCharacter("Zhongli", 200, 20, 0.9);

        game.Attack(attacker, tank);
        Assert.Equal(195, tank.Health);
    }

    [Fact]
    public void Observer_ShouldReceiveGameEventsOnAttackAndStrategyChange()
    {
        var game = new GameService(new DummyDisplay());
        var logger = new GameEventLoggerObserver();
        game.Events.Subscribe(logger);

        var hero = game.CreateCharacter("Kaeya", 150, 30, 0.1);
        var enemy = game.CreateCharacter("Hilichurl", 100, 10, 0.0);

        game.SetAttackStrategy(new ComboAttackStrategy());
        game.Attack(hero, enemy);

        Assert.Equal(2, logger.Entries.Count);
        Assert.Contains(logger.Entries, e => e.StartsWith("[STRATEGY]"));
        Assert.Contains(logger.Entries, e => e.StartsWith("[ATTACK]"));
    }

    [Fact]
    public void Memento_ShouldSaveAndRestoreGameStateThroughCaretaker()
    {
        var game = new GameService(new DummyDisplay());
        var caretaker = new GameSaveCaretaker();

        var hero = game.CreateCharacter("Albedo", 180, 35, 0.2);
        var boss = game.CreateCharacter("Ruin Guard", 300, 50, 0.1);

        caretaker.Push(game.CreateMemento("Before Boss Fight"));

        game.Attack(boss, hero);
        Assert.True(hero.Health < 180);

        var saved = caretaker.Pop();
        Assert.NotNull(saved);
        game.RestoreMemento(saved);

        var restoredHero = game.FindCharacter("Albedo");
        Assert.NotNull(restoredHero);
        Assert.Equal(180, restoredHero.Health);
    }
}
