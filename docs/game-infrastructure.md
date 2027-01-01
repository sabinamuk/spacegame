# Игровая инфраструктура: сервера и миграция матчей

Соответствует диаграмме «Игровая инфраструктура (сервера, миграция матчей)».

## Пул и аллокация

Уже реализовано: `ServerPool`, `HashRing`, `LeastLoadedAllocationStrategy`, `ServerNode`, `Connection` через `MatchWorker`.

- матч создан → выделить сервер; нет свободного → отменить матч;
- сервер выделен → запомнить узел и воркер в директории кольца.

## Вывод сервера

| Команда | Что делает | Событие |
|---|---|---|
| `BeginServerDrainCommand` | переводит узел в `Draining`, запрещая новые размещения; повторный вызов не меняет состояние | `ServerDrainRequested` |
| `StopServerCommand` | мягко останавливает workers, переносит каждый слот на доступный узел со снимком M9 и помечает исходный узел остановленным | `ServerStopped` |
| `MarkServerUnavailableCommand` | переводит узел в `Unavailable`, останавливает workers и переносит матчи; таймаут задаётся при создании lifecycle-контекста | `ServerUnavailable` |
| `StopServerImmediatelyCommand` | жёстко останавливает workers, прерывает матчи, отменяет их таймеры и освобождает слоты | `ServerStopped` |

Политики:
- `ServerDrainRequested` исключает узел из аллокации новых матчей и запускает таймер недоступности;
- обычная остановка и недоступность сохраняют снимок `Started`-матча через `SaveMatchSnapshotCommand`, затем восстанавливают его через `RestoreMatchSnapshotCommand` и перемещают исходный `MatchSlot`;
- `ServerStopped` и `ServerUnavailable` отменяют ожидающий таймер недоступности;
- немедленная остановка переводит матч в `Aborted`, что отменяет его игровые таймеры; незавершённые команды намеренно теряются.

## Снапшоты

| Команда | Что делает | Событие |
|---|---|---|
| `SaveMatchSnapshotCommand` | сохранить состояние матча | `MatchSnapshotSaved` |

Политика: каждые N секунд — сохранить снапшот каждого активного матча.

Состояние матча для снапшота — `MatchStateDto`: тик, корабли, снаряды, территории, источники дохода, балансы, выбытие и его порядок, стартовый ELO игроков, оставшееся время. Это Memento: явный DTO, а не дамп словарей.

## Миграция матча

| Команда | Что делает | Событие |
|---|---|---|
| `BeginMigrationCommand` | начать перенос матча | `MigrationStarted` |
| `PauseMatchCommand` | приостановить квант матча | `MatchPaused` |
| `AllocateTargetServerCommand` | выделить целевой сервер | `TargetServerAllocated` |
| `RestoreMatchCommand` | восстановить матч из снапшота на целевом узле | `MatchRestored` |
| `ResumeMatchCommand` | возобновить матч | `MatchResumed` |
| `FinishMigrationCommand` | завершить миграцию, освободить исходный сервер | `MigrationFinished` |
| `FailMigrationCommand` | восстановление не удалось | `MigrationFailed` |
| `AbortMatchCommand` | прервать матч | `MatchAborted` |

Политики:
- `MigrationStarted` → приостановить матч;
- `MatchPaused` → выделить целевой сервер;
- `TargetServerAllocated` → восстановить матч;
- `MatchRestored` → возобновить матч;
- `MatchResumed` → завершить миграцию;
- `MigrationFailed` → освободить резерв и прервать матч;
- `MatchAborted` → ELO не начисляется.

## Вызов и результат M11

```csharp
// Один раз в IoC scope управляющего потока после регистрации Simulation
MigrationModule.Register();
var migrator = new SnapshotServerMatchMigrator(gameplayContext);
var moved = server.Lifecycle.MigrateMatch(matchId, "A", migrator);
```

[MigrationModule](../SpaceBattle.Lib/Server/MigrationModule.cs) регистрирует команды генератором M3 и записывает порядок шагов в `Specs.MatchMigration`. Для каждой операции `CreateMacroCommandStrategy` собирает свежие команды с общим `IMigrationContext`. Фабрика разрешает `Commands.FailMigrationCommand` отдельно, только при сбое.

Вызов идёт из управляющего потока. Тот же сценарий выполняют `Stop` и `MarkUnavailable` для каждого матча. `true` означает, что слот принят новым узлом. При устаревшем источнике, отсутствующем слоте или повторном запросе во время переноса возвращается `false` без побочных эффектов. При ошибке переноса возвращается `false`, а причина попадает в `MigrationFailed` и статус матча.

1. После текущего кванта воркер отделяет слот вместе с уже принятыми командами. Порядок исполнения сохраняется. В паузе отправителю возвращается `QueueFull` для повторной отправки.
2. Для `Started` сохраняется снимок и отменяются четыре игровых таймера. До старта переносится только размещение, таймер согласия продолжает работать.
3. Пул резервирует место на другом доступном узле и восстанавливает состояние. У таймера конца игры сохраняется остаток времени. Тик, доход и сохранение заново получают свои интервалы.
4. При возобновлении меняются каталог и владелец слота. `MatchServerChanged` обновляет представление матча. Запрос через старый узел пересылается новому.
5. При нехватке места или сбое восстановления освобождаются резерв и исходный слот. Матч переходит в `Aborted` без `MatchFinished` и начисления ELO.

[Команды](../SpaceBattle.Lib/Server/MigrationCommands.cs) · [Пул](../SpaceBattle.Lib/Server/ServerPool.Migration.cs) · [Адаптер к M9](../SpaceBattle.Lib/Simulation/SnapshotServerMatchMigrator.cs) · [ADR-0011](adr/0011-match-migration.md) · [Тесты](../SpaceBattle.Tests/Server/MigrationTests.cs)
