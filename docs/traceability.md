# Трассируемость

Таблица связывает карточку из event storming с классом и тестом. Статусы: «план» — ещё не реализовано, «сделано» — есть класс и тест.

## Подготовка матча (сделано)

| Карточка | Класс | Тест | Статус |
|---|---|---|---|
| Создать матч | `CreateMatchCommand` | `MatchFlowTests` | сделано |
| Матч создан | `MatchCreated` | `MatchFlowTests` | сделано |
| Запросить согласие | `RequestMatchConsentCommand` | `MatchFlowTests` | сделано |
| Согласие запрошено | `MatchConsentRequested` | `MatchFlowTests` | сделано |
| Принять матч | `AcceptMatchCommand` | `MatchFlowTests` | сделано |
| Игрок принял матч | `PlayerAcceptedMatch` | `MatchFlowTests` | сделано |
| Проверить готовность | `CheckPlayersReadyCommand` | `MatchFlowTests` | сделано |
| Игроки готовы | `PlayersReady` | `MatchFlowTests` | сделано |
| Выделить сервер | `AllocateServerCommand` | `MatchFlowTests` | сделано |
| Сервер выделен | `ServerAllocated` | `MatchFlowTests` | сделано |
| Начать матч | `StartMatchCommand` | `MatchFlowTests` | сделано |
| Матч начат | `MatchStarted` | `MatchFlowTests` | сделано |
| Отменить матч | `CancelMatchCommand` | `MatchFlowTests` | сделано |
| Матч отменён | `MatchCancelled` | `MatchFlowTests` | сделано |
| 20 секунд — отменить | `TimeoutConsentCommand` | `MatchFlowTests` | сделано |
| Время согласия истекло | `ConsentTimedOut` | `MatchFlowTests` | сделано |
| Нет свободного сервера | `Allocation` в `MatchFlowTests` | `MatchFlowTests` | сделано |

## Игровой процесс (M7–M8 сделано)

| Карточка | Класс | Тест | Статус |
|---|---|---|---|
| Подготовить поле | `PrepareGameFieldCommand` | `GameplayFlowTests` | сделано |
| Игровое поле подготовлено | `FieldPrepared` | `GameplayFlowTests` | сделано |
| Купить корабль | `BuyShipCommand` | `ShipCombatTests` | сделано |
| Средства списаны | `FundsWithdrawn` | `ShipCombatTests` | сделано |
| Покупка отклонена | `PurchaseRejected` | `ShipCombatTests` | сделано |
| Заспавнить корабль | `SpawnShipCommand` | `ShipCombatTests` | сделано |
| Корабль заспавнен | `ShipSpawned` | `ShipCombatTests` | сделано |
| Повернуть корабль | `TurnShipCommand` | `ShipCombatTests` | сделано |
| Выстрелить | `FireCommand` | `ShipCombatTests` | сделано |
| Выстрел произведён | `ShotFired` | `ShipCombatTests` | сделано |
| Отказано: перезарядка или патроны | `ShotRejected` | `ShipCombatTests` | сделано |
| Нанести урон | `ApplyDamageCommand` | `ShipCombatTests` | сделано |
| Корабль получил урон | `DamageApplied` | `ShipCombatTests` | сделано |
| Корабль уничтожен | `DestroyShipCommand` | `ShipCombatTests` | сделано |
| Произвести доход | `ProduceIncomeCommand` | `GameplayFlowTests` | сделано |
| Источник произвёл доход | `IncomeProduced` | `GameplayFlowTests` | сделано |
| Зачислить доход | `AccreditIncomeCommand` | `GameplayFlowTests` | сделано |
| Средства зачислены | `IncomeAccredited` | `GameplayFlowTests` | сделано |
| Захватить территорию | `CaptureTerritoryCommand` | `GameplayFlowTests` | сделано |
| Территория захвачена | `TerritoryCaptured` | `GameplayFlowTests` | сделано |
| Игрок потерял территорию | `TerritoryLost` | `GameplayFlowTests` | сделано |
| Сменить владельца источника | `ChangeIncomeSourceOwnerCommand` | `GameplayFlowTests` | сделано |
| Владелец источника сменился | `IncomeSourceOwnerChanged` | `GameplayFlowTests` | сделано |
| Исключить игрока | `EliminatePlayerCommand` | `EliminationAndFinishTests` | сделано |
| Игрок выбыл из матча | `PlayerEliminated` | `EliminationAndFinishTests` | сделано |
| Остался последний игрок | `FinishMatchCommand` | `EliminationAndFinishTests` | сделано |
| Завершить матч | `FinishMatchCommand` | `EliminationAndFinishTests` | сделано |
| Матч завершён | `MatchFinished` | `EliminationAndFinishTests` | сделано |
| Через N минут — завершить матч | `FinishMatchCommand` | `EliminationAndFinishTests` | сделано |

## Игровая инфраструктура

| Карточка | Класс | Тест | Статус |
|---|---|---|---|
| Выделить сервер | `ServerPool` | `ServerAllocationTests` | сделано |
| Нет свободных серверов | `ServerPool` | `ServerAllocationTests` | сделано |
| Когда нет свободных серверов — отменить матч | `AllocateServerCommand` | `MatchFlowTests` | сделано |
| Начать вывод сервера | `BeginServerDrainCommand` | `ServerDrainTests` | сделано |
| Сервер в режиме вывода | `ServerDrainRequested` | `ServerDrainTests` | сделано |
| Снять матч с сервера | `PauseMatchCommand` | `MigrationTests` | сделано |
| Когда сервер освободился — остановить сервер | `StopServerCommand` | `ServerDrainTests` | сделано |
| Сервер остановлен | `ServerStopped` | `ServerDrainTests` | сделано |
| Сервер недоступен | `MarkServerUnavailableCommand` | `ServerDrainTests` | сделано |
| Принять сервер недоступным | `ServerUnavailable` | `ServerDrainTests` | сделано |
| Остановить немедленно | `StopServerImmediatelyCommand` | `ServerDrainTests` | сделано |
| Немедленно прервать активный матч | `AbortMatchCommand` | `ServerDrainTests` | сделано |
| Сохранить снапшот матча | `SaveMatchSnapshotCommand` | `MatchSnapshotTests` | сделано |
| Снапшот матча сохранён | `MatchSnapshotSaved` | `MatchSnapshotTests` | сделано |
| Начать миграцию матча | `BeginMigrationCommand` | `MigrationTests` | сделано |
| Миграция начата | `MigrationStarted` | `MigrationTests` | сделано |
| Приостановить матч | `PauseMatchCommand` | `MigrationTests` | сделано |
| Матч приостановлен | `MatchPaused` | `MigrationTests` | сделано |
| Выделить целевой сервер | `AllocateTargetServerCommand` | `MigrationTests` | сделано |
| Целевой сервер выделен | `TargetServerAllocated` | `MigrationTests` | сделано |
| Восстановить матч из снапшота | `RestoreMatchCommand` | `MigrationTests` | сделано |
| Матч восстановлен | `MatchRestored` | `MigrationTests` | сделано |
| Возобновить матч | `ResumeMatchCommand` | `MigrationTests` | сделано |
| Матч возобновлён | `MatchResumed` | `MigrationTests` | сделано |
| Завершить миграцию | `FinishMigrationCommand` | `MigrationTests` | сделано |
| Миграция завершена | `MigrationFinished` | `MigrationTests` | сделано |
| Восстановление не удалось | `FailMigrationCommand` | `MigrationTests` | сделано |
| Нет свободного сервера или восстановление не удалось | `MigrationFailed` | `MigrationTests` | сделано |
| Прервать матч | `AbortMatchCommand` | `MigrationTests` | сделано |
| Матч прерван | `MatchAborted` | `MigrationTests` | сделано |

## Рейтинг

| Карточка | Класс | Тест | Статус |
|---|---|---|---|
| Создать профиль | `CreateProfileCommand`, `ProfileCreated` | `RatingTests` | сделано |
| Определить исход и места по территориям | `MatchStandings`, `MatchFinished` | `RatingTests` | сделано |
| Сохранить результат матча | `SaveMatchResultCommand` | `RatingTests` | сделано |
| Результат матча сохранён | `MatchResultSaved` | `RatingTests` | сделано |
| История матчей | `InMemoryRatingStore.History` | `RatingTests` | сделано |
| Рассчитать изменение ELO игрока | `RecalculateEloCommand`, `EloCalculator` | `RatingTests`, `EloTests` | сделано |
| Ничья без начислений | `MatchOutcome.Draw` | `EloTests`, `RatingTests` | сделано |
| Прерванный матч не засчитан | `SaveMatchResultCommand` | `RatingTests` | сделано |
| ELO профиля изменён | `UpdateProfileEloCommand`, `EloChanged` | `RatingTests` | сделано |
| Лидерборд | `LeaderboardProjection` | `LeaderboardTests` | сделано |
| Все игроки могут просмотреть лидерборд | `LeaderboardProjection` | `LeaderboardTests` | сделано |

## Правило

Если карточка не имеет класса и теста, она не считается сделанной. Строки обновляются в том же PR, что и код.
