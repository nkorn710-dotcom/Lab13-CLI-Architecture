# Практичне заняття 11: Впровадження поведінкових шаблонів проєктування

У межах рефакторингу ігрової системи з першого модуля впроваджено **4 поведінкові шаблони** зі збереженням усіх існуючих 18 тестів:

1. **Strategy (`Lab5.Core/Patterns/AttackStrategy.cs`)** — інкапсулює алгоритми розрахунку вихідної шкоди (`StandardAttackStrategy`, `CriticalAttackStrategy`, `ComboAttackStrategy`), дозволяючи змінювати бойову тактику під час виконання гри.
2. **Chain of Responsibility (`Lab5.Core/Patterns/DamageChain.cs`)** — організовує конвеєр обробки вхідної шкоди (`ResistanceReductionHandler` -> `ClampDamageHandler`) через передачу контексту `DamageContext`.
3. **Observer (`Lab5.Core/Patterns/GameObserver.cs`)** — реалізує підписку (`IGameObserver`, `GameEventPublisher`, `GameEventLoggerObserver`) на події зміни стану гри (`ATTACK`, `STRATEGY`, `MEMENTO_SAVE`, `MEMENTO_RESTORE`).
4. **Memento (`Lab5.Core/Patterns/GameMemento.cs`)** — інкапсулює знімки стану гри (`GameMemento`) через `GameService.CreateMemento()` / `RestoreMemento()` і керує історією сейвів через опікуна `GameSaveCaretaker`.
