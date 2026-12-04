# Трассируемость

Таблица связывает карточку из event storming с классом и тестом. Заполняется по мере реализации; строка без класса — не сделано.

## Подготовка матча

| Карточка | Класс | Тест | Статус |
|---|---|---|---|
| Создать матч (команда) | `CreateMatchCommand` | `CreateMatchTests` | план |
| Матч создан (событие) | `MatchCreated` | `MatchFlowTests` | план |
| Запросить согласие (команда) | `RequestMatchConsentCommand` | `ConsentTests` | план |
| Согласие запрошено (событие) | `MatchConsentRequested` | `ConsentTests` | план |
| Принять матч (команда) | `AcceptMatchCommand` | `AcceptMatchTests` | план |
| Игрок принял матч (событие) | `PlayerAcceptedMatch` | `AcceptMatchTests` | план |
| Проверить готовность (команда) | `CheckPlayersReadyCommand` | `ReadyTests` | план |
| Игроки готовы (событие) | `PlayersReady` | `ReadyTests` | план |
| Выделить сервер (команда) | `AllocateServerCommand` | `AllocationTests` | план |
| Сервер выделен (событие) | `ServerAllocated` | `AllocationTests` | план |
| Начать матч (команда) | `StartMatchCommand` | `StartMatchTests` | план |
| Матч начат (событие) | `MatchStarted` | `StartMatchTests` | план |
| Отменить матч (команда) | `CancelMatchCommand` | `CancelTests` | план |
| Матч отменён (событие) | `MatchCancelled` | `CancelTests` | план |
| 20 секунд — отменить (политика) | `TimeoutConsentCommand` | `TimeoutTests` | план |
| Время согласия истекло (событие) | `ConsentTimedOut` | `TimeoutTests` | план |
| Нет свободного сервера (политика) | `NoFreeServerPolicy` | `AllocationTests` | план |

## Симуляция

| Карточка | Класс | Тест | Статус |
|---|---|---|---|
| Создать корабль | `SpawnShipCommand` | `SpawnShipTests` | план |
| Повернуть корабль | `TurnShipCommand` | `TurnShipTests` | план |
| Шаг симуляции | `TickCommand` | `TickTests` | план |
| Корабль переместился | `ShipMoved` | `TickTests` | план |
| Столкновение кораблей | `ShipsCollided` | `CollisionTests` | план |
| Выстрел по курсу (без цели) | `FireCommand` | `FireTests` | план |
| Снаряд создан | `ShotFired` | `FireTests` | план |
| Снаряд летит | `ProjectileMoved` | `ProjectileTests` | план |
| Попадание снаряда | `ProjectileHit` | `ProjectileTests` | план |
| Снаряд истёк | `ProjectileExpired` | `ProjectileTests` | план |
| Урон | `ApplyDamageCommand` | `DamageTests` | план |
| Корабль уничтожен | `DestroyShipCommand` | `DestroyTests` | план |

## Инфраструктура

| Требование | Класс | Тест | Статус |
|---|---|---|---|
| Генерация адаптера | `AdapterGenerator` | `AdapterGeneratorTests` | план |
| Генерация регистраций | `CommandRegistrationGenerator` | `RegistrationTests` | план |
| Очередь SPSC | `CommandQueue` | `CommandQueueTests` | план |
| Квант | `MatchSlot` | `QuantumTests` | план |
| Маршрутизация | `MessageRouter` | `RouterTests` | план |
| Пул и аллокация | `ServerPool` | `AllocationTests` | план |
| Мягкая остановка | `WorkerThread` | `SoftStopTests` | план |
| Жёсткая остановка | `WorkerThread` | `HardStopTests` | план |

## Правило

Если карточка не имеет класса и теста, она не считается сделанной. Строки обновляются в том же PR, что и код.
