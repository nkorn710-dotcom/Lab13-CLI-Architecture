using Lab5.CLI.Architecture;
using Lab5.CLI.Rendering;
using Lab5.Core.Abstractions;
using Lab5.Core.Characters;
using Lab5.Core.Patterns;
using System.Text.Json;

namespace Lab5.CLI.Strategies;

public class CliGameSession(GameService game)
{
    public GameService Game { get; } = game;
    public Character? SelectedHero { get; set; }
    public Character? SelectedEnemy { get; set; }
    public bool IsMatchStarted { get; set; }
    public GameSaveCaretaker History { get; } = new();
}

public class InfoCommandStrategy : CommandStrategyBase
{
    private readonly CharacterRowRenderer _rowRenderer = new();
    private readonly CharacterCardRenderer _cardRenderer = new();

    public InfoCommandStrategy(CliFacade cli, CliGameSession session) : base("Інформація та каталог")
    {
        RegisterCommand("help", "help", "Показати список усіх доступних команд за категоріями", _ =>
        {
            CliGraphic.PrintBanner(cli.Display, "ДОВІДКА КОМАНДНОГО ІНТЕРФЕЙСУ", "Доступні команди за стратегіями:");
            foreach (var strat in cli.Strategies)
            {
                CliGraphic.PrintSection(cli.Display, strat.CategoryName);
                foreach (var cmd in strat.GetAllCommands())
                    cli.Display.WriteLine($"  {cmd.Usage,-34} — {cmd.Description}");
            }
        });

        RegisterCommand("list", "list", "Вивести список усіх доступних персонажів та посилання на їх графіку", _ =>
        {
            CliGraphic.PrintSection(cli.Display, $"КАТАЛОГ ПЕРСОНАЖІВ ({session.Game.Characters.Count})");
            if (session.Game.Characters.Count == 0)
            {
                cli.Display.WriteLine("  Список порожній. Використайте 'create' або 'seed'.");
                return;
            }
            foreach (var ch in session.Game.Characters)
                cli.DisplayItem(_rowRenderer, ch);
        });

        RegisterCommand("info", "info <ім'я_або_id>", "Детальна інформація про персонажа та його графіку", args =>
        {
            string key = args.GetPositional(0);
            var ch = session.Game.FindCharacter(key);
            if (ch is null) { CliGraphic.PrintStatus(cli.Display, "WARN", $"Персонажа '{key}' не знайдено."); return; }
            cli.DisplayItem(_cardRenderer, ch);
        });
    }
}

public class GameplayCommandStrategy : CommandStrategyBase
{
    public GameplayCommandStrategy(CliFacade cli, CliGameSession session) : base("Ігровий процес")
    {
        RegisterCommand("select", "select <герой> <суперник>", "Обрати персонажів для гри", args =>
        {
            var hero = session.Game.FindCharacter(args.GetPositional(0));
            var enemy = session.Game.FindCharacter(args.GetPositional(1));
            if (hero is null || enemy is null)
            {
                CliGraphic.PrintStatus(cli.Display, "WARN", "Вкажіть коректні імена або ID обох персонажів (див. 'list').");
                return;
            }
            session.SelectedHero = hero;
            session.SelectedEnemy = enemy;
            CliGraphic.PrintStatus(cli.Display, "GAME", $"Обрано: Герой '{hero.Name}' vs Суперник '{enemy.Name}'.");
        });

        RegisterCommand("start", "start", "Почати текстову гру з обраними персонажами", _ =>
        {
            if (session.SelectedHero is null || session.SelectedEnemy is null)
            {
                CliGraphic.PrintStatus(cli.Display, "WARN", "Спочатку оберіть персонажів командою: select <герой> <суперник>");
                return;
            }
            session.IsMatchStarted = true;
            session.History.Push(session.Game.CreateMemento("StartMatch"));
            CliGraphic.PrintBanner(cli.Display, "ГРУ РОЗПОЧАТО!", $"{session.SelectedHero.Name} (HP:{session.SelectedHero.Health}) проти {session.SelectedEnemy.Name} (HP:{session.SelectedEnemy.Health})");
        });

        RegisterCommand("attack", "attack", "Виконати атаку в основному циклі гри", _ =>
        {
            if (!EnsureMatchActive(cli.Display, session)) return;
            session.History.Push(session.Game.CreateMemento("BeforeAttack"));
            session.Game.Attack(session.SelectedHero!, session.SelectedEnemy!);
            if (session.SelectedEnemy!.IsAlive)
                session.Game.Attack(session.SelectedEnemy!, session.SelectedHero!);
            CheckMatchResult(cli.Display, session);
        });

        RegisterCommand("heal", "heal", "Відновити здоров'я обраного героя", _ =>
        {
            if (!EnsureMatchActive(cli.Display, session)) return;
            session.History.Push(session.Game.CreateMemento("BeforeHeal"));
            session.Game.Heal(session.SelectedHero!, session.SelectedHero!);
        });

        RegisterCommand("strategy", "strategy <std|crit|combo>", "Змінити тактику бою (патерн Strategy)", args =>
        {
            string mode = args.GetPositional(0, "std").ToLowerInvariant();
            IAttackStrategy strat = mode switch
            {
                "crit" => new CriticalAttackStrategy(),
                "combo" => new ComboAttackStrategy(),
                _ => new StandardAttackStrategy()
            };
            session.Game.SetAttackStrategy(strat);
            CliGraphic.PrintStatus(cli.Display, "STRATEGY", $"Активна стратегія: {strat.Name}");
        });
    }

    private static bool EnsureMatchActive(IDisplay display, CliGameSession session)
    {
        if (!session.IsMatchStarted || session.SelectedHero is null || session.SelectedEnemy is null)
        {
            CliGraphic.PrintStatus(display, "WARN", "Гра ще не запущена. Виконайте 'select <герой> <суперник>' та 'start'.");
            return false;
        }
        return true;
    }

    private static void CheckMatchResult(IDisplay display, CliGameSession session)
    {
        if (!session.SelectedEnemy!.IsAlive)
        {
            session.IsMatchStarted = false;
            CliGraphic.PrintBanner(display, "ПЕРЕМОГА!", $"Переміг {session.SelectedHero!.Name}! Результат готовий до збереження ('save').");
        }
        else if (!session.SelectedHero!.IsAlive)
        {
            session.IsMatchStarted = false;
            CliGraphic.PrintBanner(display, "ПОРАЗКА", $"Персонаж {session.SelectedHero!.Name} зазнав поразки.");
        }
    }
}

public class InfrastructureCommandStrategy : CommandStrategyBase
{
    public InfrastructureCommandStrategy(CliFacade cli, CliGameSession session, string savePath) : base("Інфраструктура та збереження")
    {
        RegisterCommand("create", "create", "Створити нового персонажа через інтерактивний діалог", _ =>
        {
            cli.Display.Write("  Введіть ім'я персонажа: ");
            string name = (cli.Display.ReadLine() ?? "").Trim();
            if (string.IsNullOrEmpty(name)) { CliGraphic.PrintStatus(cli.Display, "WARN", "Створення скасовано (порожнє ім'я)."); return; }

            cli.Display.Write("  Введіть HP (напр. 150): ");
            int hp = int.TryParse(cli.Display.ReadLine(), out int parsedHp) && parsedHp > 0 ? parsedHp : 120;

            cli.Display.Write("  Введіть силу атаки PWR (напр. 30): ");
            int pwr = int.TryParse(cli.Display.ReadLine(), out int parsedPwr) && parsedPwr > 0 ? parsedPwr : 25;

            cli.Display.Write("  Введіть захист RES у % (0..80): ");
            double res = double.TryParse(cli.Display.ReadLine(), out double parsedRes) ? Math.Clamp(parsedRes / 100.0, 0.0, 0.8) : 0.1;

            var created = session.Game.CreateCharacter(name, hp, pwr, res);
            CliGraphic.PrintStatus(cli.Display, "OK", $"Створено персонажа '{created.Name}' [ID:{created.Id}].");
        });

        RegisterCommand("seed", "seed", "Додати стартовий набір персонажів до каталогу", _ =>
        {
            if (session.Game.Characters.Count > 0)
            {
                CliGraphic.PrintStatus(cli.Display, "INFO", "Каталог уже містить персонажів.");
                return;
            }
            var diluc = session.Game.CreateCharacter("Diluc", 180, 42, 0.15);
            var kaeya = session.Game.CreateCharacter("Kaeya", 150, 32, 0.20);
            var guard = session.Game.CreateCharacter("Ruin Guard", 220, 35, 0.25);
            var sword = session.Game.CreateItem("Wolf's Gravestone", 20, 12, 0.05);
            session.Game.GiveItem(diluc, sword);
            CliGraphic.PrintStatus(cli.Display, "OK", $"Завантажено {session.Game.Characters.Count} персонажів ({kaeya.Name}, {diluc.Name}, {guard.Name}).");
        });

        RegisterCommand("save", "save [файл]", "Зберегти стан каталогу та результати гри у JSON-файл", args =>
        {
            string target = args.GetPositional(0, savePath);
            string json = JsonSerializer.Serialize(session.Game.ExportState(), new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(target, json);
            CliGraphic.PrintStatus(cli.Display, "SAVE", $"Стан гри успішно збережено у '{target}'.");
        });

        RegisterCommand("load", "load [файл]", "Завантажити стан каталогу та персонажів із JSON-файлу", args =>
        {
            string target = args.GetPositional(0, savePath);
            if (!File.Exists(target)) { CliGraphic.PrintStatus(cli.Display, "WARN", $"Файл '{target}' не знайдено."); return; }
            var snap = JsonSerializer.Deserialize<GameSnapshot>(File.ReadAllText(target));
            if (snap is not null)
            {
                session.Game.ImportState(snap);
                CliGraphic.PrintStatus(cli.Display, "LOAD", $"Завантажено {session.Game.Characters.Count} персонажів із '{target}'.");
            }
        });

        RegisterCommand("undo", "undo", "Скасувати останній хід гри (патерн Memento)", _ =>
        {
            var prev = session.History.Pop();
            if (prev is null) { CliGraphic.PrintStatus(cli.Display, "INFO", "Немає ходів для скасування."); return; }
            session.Game.RestoreMemento(prev);
CliGraphic.PrintStatus(cli.Display, "UNDO", $"Відновлено стан '{prev.Label}'.");
});
}
}

