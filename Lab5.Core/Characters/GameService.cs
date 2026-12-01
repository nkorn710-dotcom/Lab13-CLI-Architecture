using System.Text.Json;
using Lab5.Core.Abstractions;
using Lab5.Core.Patterns;

namespace Lab5.Core.Characters;

public class Ability(int id, string name, string description, int damageMultiplier)
{
    public int Id { get; internal set; } = id;
    public string Name { get; } = name;
    public string Description { get; } = description;
    public int DamageMultiplier { get; } = damageMultiplier;

    public int Execute(Character caster, Character target) => target.TakeDamage(caster.Power * DamageMultiplier);
}

public class Item(int id, string name, int hpBoost = 0, int powerBoost = 0, double resBoost = 0)
{
    public int Id { get; } = id;
    public string Name { get; } = name;
    public int HpBoost { get; } = hpBoost;
    public int PowerBoost { get; } = powerBoost;
    public double ResBoost { get; } = resBoost;
}

public class Character(int id, string name, int health, int power, double resistance)
{
    public int Id { get; } = id;
    public string Name { get; } = name;
    public int Health { get; private set; } = Math.Max(0, health);
    public int Power { get; private set; } = power;
    public double Resistance { get; private set; } = Math.Clamp(resistance, 0.0, 1.0);
    public bool IsAlive => Health > 0;

    private readonly List<Item> _items = [];
    private readonly List<Ability> _abilities = [];

    public IReadOnlyList<Item> ActiveItems => _items.AsReadOnly();
    public IReadOnlyList<Ability> AvailableAbilities => _abilities.AsReadOnly();

    public int TakeDamage(int rawDamage)
    {
        int dmg = (int)Math.Floor((1 - Resistance) * rawDamage);
        Health = Math.Max(0, Health - dmg);
        return dmg;
    }

    public int TakeDamage(int rawDamage, DamageHandler pipeline, bool ignoreArmor = false)
    {
        var ctx = new DamageContext(rawDamage, Resistance, ignoreArmor);
        pipeline.Handle(ctx);
        Health = Math.Max(0, Health - ctx.FinalDamage);
        return ctx.FinalDamage;
    }

    public int Heal(int amount)
    {
        if (amount <= 0) return 0;
        Health += amount;
        return amount;
    }

    public void EquipItem(Item item, bool applyStats = true)
    {
        if (applyStats)
        {
            Health += item.HpBoost;
            Power += item.PowerBoost;
            Resistance = Math.Clamp(Resistance + item.ResBoost, 0.0, 1.0);
        }
        _items.Add(item);
    }

    public bool LearnAbility(Ability ability, int? customId = null)
    {
        if (customId.HasValue)
        {
            if (_abilities.Any(a => a.Id == customId.Value)) return false;
            ability.Id = customId.Value;
        }
        else if (_abilities.Any(a => a.Id == ability.Id))
        {
            return false;
        }
        _abilities.Add(ability);
        return true;
    }

    public Ability? FindAbility(string idOrName) =>
        int.TryParse(idOrName, out int id)
            ? _abilities.FirstOrDefault(a => a.Id == id)
            : _abilities.FirstOrDefault(a => a.Name.Equals(idOrName, StringComparison.OrdinalIgnoreCase));
}

public class GameService(IDisplay display)
{
    private readonly List<Character> _characters = [];
    private readonly List<Item> _items = [];
    private readonly List<Ability> _abilities = [];

    private int _nextCharId = 1;
    private int _nextItemId = 1;
    private int _nextAbilityId = 1;

    public IAttackStrategy AttackStrategy { get; private set; } = new StandardAttackStrategy();

    public void SetAttackStrategy(IAttackStrategy strategy)
    {
        AttackStrategy = strategy;
        Events.Notify("STRATEGY", $"Combat strategy switched to '{strategy.Name}'.");
    }

    public DamageHandler DamagePipeline { get; set; } = BuildDefaultDamagePipeline();

    public static DamageHandler BuildDefaultDamagePipeline(int minDamage = 0)
    {
        var resistanceStep = new ResistanceReductionHandler();
        var clampStep = new ClampDamageHandler(minDamage);
        resistanceStep.SetNext(clampStep);
        return resistanceStep;
    }

    public GameEventPublisher Events { get; } = new();

    public GameMemento CreateMemento(string label = "QuickSave")
    {
        string json = JsonSerializer.Serialize(ExportState());
        Events.Notify("MEMENTO_SAVE", $"Saved snapshot '{label}'.");
        return new GameMemento(json, label);
    }

    public void RestoreMemento(GameMemento memento)
    {
        var snapshot = JsonSerializer.Deserialize<GameSnapshot>(memento.SerializedState)
            ?? throw new InvalidOperationException("Corrupted memento state.");
        ImportState(snapshot);
        Events.Notify("MEMENTO_RESTORE", $"Restored snapshot '{memento.Label}'.");
    }

    public IReadOnlyList<Character> Characters => _characters.AsReadOnly();
    public IReadOnlyList<Item> Items => _items.AsReadOnly();
    public IReadOnlyList<Ability> Abilities => _abilities.AsReadOnly();

    public Character CreateCharacter(string name, int hp, int power, double res)
    {
        var ch = new Character(_nextCharId++, name, hp, power, res);
        _characters.Add(ch);
        display.WriteLine($"[LOG]: Created Character [ID:{ch.Id}] '{ch.Name}' (HP:{ch.Health}, PWR:{ch.Power}, RES:{ch.Resistance:P0})");
        return ch;
    }

    public Item CreateItem(string name, int hpBoost, int powerBoost, double resBoost)
    {
        var item = new Item(_nextItemId++, name, hpBoost, powerBoost, resBoost);
        _items.Add(item);
        display.WriteLine($"[LOG]: Created Item [ID:{item.Id}] '{item.Name}'");
        return item;
    }

    public Ability CreateAbility(string name, string desc, int multiplier = 2)
    {
        var ab = new Ability(_nextAbilityId++, name, desc, multiplier);
        _abilities.Add(ab);
        display.WriteLine($"[LOG]: Created Ability [ID:{ab.Id}] '{ab.Name}'");
        return ab;
    }

    public Character? FindCharacter(string key) =>
        int.TryParse(key, out int id)
            ? _characters.FirstOrDefault(c => c.Id == id)
            : _characters.FirstOrDefault(c => c.Name.Equals(key, StringComparison.OrdinalIgnoreCase));

    public Item? FindItem(string key) =>
        int.TryParse(key, out int id)
            ? _items.FirstOrDefault(i => i.Id == id)
            : _items.FirstOrDefault(i => i.Name.Equals(key, StringComparison.OrdinalIgnoreCase));

    public Ability? FindAbility(string key) =>
        int.TryParse(key, out int id)
            ? _abilities.FirstOrDefault(a => a.Id == id)
            : _abilities.FirstOrDefault(a => a.Name.Equals(key, StringComparison.OrdinalIgnoreCase));

    public void GiveItem(Character ch, Item item)
    {
        ch.EquipItem(item);
        display.WriteLine($"[LOG]: {ch.Name} equipped '{item.Name}'.");
    }

    public bool GrantAbility(Character ch, Ability ab, int? customId = null)
    {
        bool ok = ch.LearnAbility(ab, customId);
        display.WriteLine(ok
            ? $"[LOG]: {ch.Name} learned '{ab.Name}' [ID:{ab.Id}]."
            : $"[LOG]: Failed to add ability (ID conflict or duplicate).");
        return ok;
    }

    public void Attack(Character actor, Character target, bool ignoreArmor = false)
    {
        if (!actor.IsAlive) { display.WriteLine($"[LOG]: {actor.Name} is defeated."); return; }
        int rawDamage = AttackStrategy.CalculateRawDamage(actor.Power);
        int dmg = target.TakeDamage(rawDamage, DamagePipeline, ignoreArmor);
                display.WriteLine($"[LOG]: {actor.Name} attacked {target.Name} for {dmg} dmg (HP: {target.Health}).");
        Events.Notify("ATTACK", $"{actor.Name} attacked {target.Name} [{AttackStrategy.Name}] for {dmg} dmg (HP: {target.Health}).");

    }

    public void Heal(Character actor, Character target)
    {
        if (!actor.IsAlive) { display.WriteLine($"[LOG]: {actor.Name} is defeated."); return; }
        int healed = target.Heal(actor.Power);
        display.WriteLine($"[LOG]: {actor.Name} healed {target.Name} for {healed} HP (HP: {target.Health}).");
    }

    public void UseAbility(Character actor, string abKey, Character target)
    {
        if (!actor.IsAlive) { display.WriteLine($"[LOG]: {actor.Name} is defeated."); return; }
        var ab = actor.FindAbility(abKey);
        if (ab is null) { display.WriteLine($"[LOG]: Ability '{abKey}' not found on {actor.Name}."); return; }
        int dmg = ab.Execute(actor, target);
        display.WriteLine($"[LOG]: {actor.Name} used '{ab.Name}' on {target.Name} for {dmg} dmg (HP: {target.Health}).");
    }

    public GameSnapshot ExportState() => new()
    {
        Items = _items.Select(i => new ItemModel { Id = i.Id, Name = i.Name, HpBoost = i.HpBoost, PowerBoost = i.PowerBoost, ResBoost = i.ResBoost }).ToList(),
        Abilities = _abilities.Select(a => new AbilityModel { Id = a.Id, Name = a.Name, Description = a.Description, DamageMultiplier = a.DamageMultiplier }).ToList(),
        Characters = _characters.Select(c => new CharacterModel
        {
            Id = c.Id,
            Name = c.Name,
            Health = c.Health,
            Power = c.Power,
            Resistance = c.Resistance,
            ItemIds = c.ActiveItems.Select(i => i.Id).ToList(),
            AbilityIds = c.AvailableAbilities.Select(a => a.Id).ToList()
        }).ToList()
    };

    public Character ImportCharacterFromExternal(ExternalCharacterData data, Random? rng = null)
    {
        rng ??= Random.Shared;
        int baseHp = data.Rarity >= 5 ? rng.Next(130, 161) : rng.Next(95, 126);
        int basePwr = data.Rarity >= 5 ? rng.Next(22, 31) : rng.Next(14, 22);
        double baseRes = Math.Round(rng.NextDouble() * 0.25 + 0.05, 2);

        var character = CreateCharacter(data.Name, baseHp, basePwr, baseRes);
        foreach (var (skillName, skillDesc) in data.Skills)
        {
            var ab = CreateAbility(skillName, skillDesc, multiplier: data.Rarity >= 5 ? 3 : 2);
            GrantAbility(character, ab);
        }
        return character;
    }

    public Item ImportWeaponFromExternal(ExternalWeaponData data)
    {
        int pwrBoost = Math.Max(5, data.BaseAttack / 3);
        int hpBoost = data.Rarity >= 5 ? 25 : 10;
        double resBoost = data.Rarity >= 5 ? 0.05 : 0.02;
        return CreateItem(data.Name, hpBoost, pwrBoost, resBoost);
    }

    public void ImportState(GameSnapshot snap)
    {
        _characters.Clear();
        _items.Clear();
        _abilities.Clear();

        foreach (var im in snap.Items)
            _items.Add(new Item(im.Id, im.Name, im.HpBoost, im.PowerBoost, im.ResBoost));

        foreach (var am in snap.Abilities)
            _abilities.Add(new Ability(am.Id, am.Name, am.Description, am.DamageMultiplier));

        foreach (var cm in snap.Characters)
        {
            var ch = new Character(cm.Id, cm.Name, cm.Health, cm.Power, cm.Resistance);
            foreach (int itemId in cm.ItemIds)
            {
                var foundItem = _items.FirstOrDefault(i => i.Id == itemId);
                if (foundItem is not null) ch.EquipItem(foundItem, applyStats: false);
            }
            foreach (int abId in cm.AbilityIds)
            {
                var foundAb = _abilities.FirstOrDefault(a => a.Id == abId);
                if (foundAb is not null) ch.LearnAbility(foundAb);
            }
            _characters.Add(ch);
        }

        _nextCharId = (_characters.Count > 0 ? _characters.Max(c => c.Id) : 0) + 1;
        _nextItemId = (_items.Count > 0 ? _items.Max(i => i.Id) : 0) + 1;
        _nextAbilityId = (_abilities.Count > 0 ? _abilities.Max(a => a.Id) : 0) + 1;
    }
}
