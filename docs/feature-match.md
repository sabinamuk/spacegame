# Фича: подготовка матча

## Поток

```mermaid
flowchart LR
  CM[CreateMatch] --> MC[MatchCreated]
  MC --> RQ[RequestMatchConsent]
  RQ --> CR[MatchConsentRequested]
  CR --> ACC[AcceptMatch]
  ACC --> PA[PlayerAcceptedMatch]
  PA -->|все приняли| RD[PlayersReady]
  RD --> AL[AllocateServer]
  AL --> SA[ServerAllocated]
  SA --> ST[MatchStarted]
  CR -->|20 секунд| TO[ConsentTimedOut]
  TO --> CN[MatchCancelled]
  AL -->|нет сервера| CN
```

## Состояния

```
Created → ConsentRequested → Ready → Allocated → Started
ConsentRequested | Ready | Allocated → Cancelled
```

Переходы выполняет только `MatchStateMachine`. Недопустимый переход — исключение с текущим и желаемым состоянием.

## Команды

| Команда | Что делает | Guard |
|---|---|---|
| `CreateMatchCommand` | создаёт матч, scope и записи игроков | 2–8 игроков, уникальный `matchId` |
| `RequestMatchConsentCommand` | ставит `ConsentRequested` и таймер 20 с | состояние `Created` |
| `AcceptMatchCommand` | отмечает согласие | состояние `ConsentRequested`, игрок участник, ещё не принял |
| `CheckPlayersReadyCommand` | переводит в `Ready`, если приняли все | состояние `ConsentRequested` |
| `AllocateServerCommand` | берёт узел из пула | состояние `Ready` |
| `StartMatchCommand` | запускает слот матча | состояние `Allocated` |
| `CancelMatchCommand` | отменяет матч и освобождает ресурсы | состояние не `Started`/`Cancelled` |
| `TimeoutConsentCommand` | отменяет по истечении 20 с | состояние всё ещё `ConsentRequested` |

## События

`MatchCreated`, `MatchConsentRequested`, `PlayerAcceptedMatch`, `PlayersReady`, `ServerAllocated`, `MatchStarted`, `MatchCancelled`, `ConsentTimedOut`.

## Политики

| На событие | Реакция |
|---|---|
| `MatchCreated` | `RequestMatchConsentCommand` |
| `PlayerAcceptedMatch` | `CheckPlayersReadyCommand` |
| `PlayersReady` | `AllocateServerCommand` |
| `ServerAllocated` | `StartMatchCommand` |
| `ConsentTimedOut` | `CancelMatchCommand` |
| `MatchCancelled` | освободить таймер и сервер |

## Таймаут

Таймер не отменяет матч напрямую: он кладёт `TimeoutConsentCommand` в очередь матча. Поэтому согласия и таймаут обрабатываются строго по очереди, и гонки на уровне состояния нет.

Если последний игрок принял на 19.9 с, а таймаут сработал на 20.0 с, исход определяется тем, чья команда раньше попала в очередь. Второй вариант становится no-op.

## Идемпотентность

- Повторный `AcceptMatch` от того же игрока состояние не меняет.
- Повторная отмена не освобождает сервер дважды.
- `TimeoutConsentCommand` после перехода в `Ready` ничего не делает.

## Read model

`MatchStatusView`: состояние, число принявших, идентификатор сервера, причина отмены. Пересобирается из событий.

## Реализация

- `IMatchContext` / `MatchContext` — зависимости фичи: store, timer, allocator, events, factory, rules.
- `InMemoryMatchStore` — матчи, игроки и read model в property-bag; доступ через сгенерированные адаптеры `IMatch`, `IMatchPlayer`, `IMatchStatusView`; стратегии свойств регистрирует `MatchAdapters`.
- `MatchTimer` — обёртка над `IScheduler`: один таймер на матч, повторная постановка отменяет предыдущий.
- `ServerPoolMatchAllocator` — мост к `ServerPool`: создаёт слот матча, возвращает узел, освобождает матч.
- `EventBus` — подписка и публикация событий по типу.
- `MatchCommands.cs` — восемь команд.
- `MatchHandlers.cs` — шесть политик и `MatchStatusProjection`.
- Таймер согласия ставится в `RequestMatchConsentCommand`, гасится в `PlayersReadyHandler` и `MatchCancelledHandler`.
- `CancelMatchCommand` после `Started` бросает исключение; повторная отмена идемпотентна.

Сквозной сценарий проверяется через `Endpoint`, `MatchWorker` и квант: `MatchEndpointTests`.
