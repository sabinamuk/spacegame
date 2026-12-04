# Как добавить команду

## 1. Класс

Команда реализует `ICommand`, все зависимости приходят в конструктор. Внутри `Execute` — проверка состояния, изменение через адаптер, публикация события.

```csharp
public sealed class AcceptMatchCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchPlayer _player;
    private readonly IEventBus _events;

    public AcceptMatchCommand(IMatch match, IMatchPlayer player, IEventBus events)
    {
        _match = match;
        _player = player;
        _events = events;
    }

    public void Execute()
    {
        if (_match.State != MatchState.ConsentRequested)
            throw new InvalidMatchStateException(_match.State, MatchState.ConsentRequested);

        if (_player.Accepted)
            return;

        _player.Accepted = true;
        _events.Publish(new PlayerAcceptedMatch(_match.Id, _player.PlayerId));
    }
}
```

## 2. Регистрация

Ничего писать не нужно: генератор найдёт класс по суффиксу `Command` и конструктору с интерфейсами и зарегистрирует `Commands.SpaceBattle_Lib_Matches_AcceptMatchCommand` плюс короткий алиас `Commands.AcceptMatch`.

Требования к конструктору:

- ровно один публичный конструктор;
- все параметры — интерфейсы;
- без `params`, `ref`, `out`.

## 3. Событие

Событие — неизменяемый тип с данными. Политика — отдельный класс, который подписан на событие и создаёт следующую команду.

## 4. Тест

Минимум три сценария:

- успешное выполнение меняет состояние и публикует событие;
- запрещённое состояние — исключение;
- повторное выполнение ничего не ломает.

## 5. Документация

- добавить строку в [traceability.md](traceability.md);
- если решение спорное — ADR;
- если появилось новое свойство адаптера — ключ `Properties.{ПолноеИмя}.{Свойство}`.

## Чего не делать

- Не вызывать `IoC.Resolve` внутри `Execute`.
- Не создавать зависимости через `new`.
- Не глотать исключения: отказ оформляется событием, а не пустым `catch`.
- Не добавлять `Thread.Sleep` и `DateTime.Now`.
