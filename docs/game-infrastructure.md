# Игровая инфраструктура: сервера и миграция матчей

Соответствует диаграмме «Игровая инфраструктура (сервера, миграция матчей)».

## Пул и аллокация

Уже реализовано: `ServerPool`, `HashRing`, `LeastLoadedAllocationStrategy`, `ServerNode`, `Connection` через `MatchWorker`.

- матч создан → выделить сервер; нет свободного → отменить матч;
- сервер выделен → запомнить узел и воркер в директории кольца.

## Вывод сервера

| Команда | Что делает | Событие |
|---|---|---|
| `BeginServerDrainCommand` | узел перестаёт принимать новые матчи | `ServerDrainRequested` |
| `StopServerCommand` | узел освободился → остановить | `ServerStopped` |
| `MarkServerUnavailableCommand` | сервер не отвечает N секунд | `ServerUnavailable` |
| `StopServerImmediatelyCommand` | остановить немедленно по команде администратора | `ServerStopped` |

Политики:
- `ServerDrainRequested` → мигрировать каждый матч узла;
- `ServerUnavailable` → мигрировать матчи;
- `ServerStopped` → освободить узел и вернуть в пул, если в него можно.

## Снапшоты

| Команда | Что делает | Событие |
|---|---|---|
| `SaveMatchSnapshotCommand` | сохранить состояние матча | `MatchSnapshotSaved` |

Политика: каждые N секунд — сохранить снапшот каждого активного матча.

Состояние матча для снапшота — `MatchStateDto`: тик, корабли, снаряды, территории, источники дохода, балансы, оставшееся время. Это Memento: явный DTO, а не дамп словарей.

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
- `MigrationFailed` → вернуть матч на исходный сервер или прервать;
- `MatchAborted` → ELO не начисляется.

## Что переносится

Слот матча (очередь, scope, таймеры) как единый объект: приостановить квант, снять с исходного воркера, передать снапшот целевому узлу, восстановить, возобновить. Транспорт — в процессе.

## Ограничения

- Реальная сеть не реализуется: узлы живут в одном процессе.
- Прерывание матча в историю не попадает; ELO не начисляется.
- Порядок шагов фиксирован, повторный запуск миграции для того же матча — ошибка.
