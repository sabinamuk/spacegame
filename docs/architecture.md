# Архитектура

## Слои

| Слой | Содержимое | Зависит от |
|---|---|---|
| Transport | `Endpoint`, JSON, `MessageRouter`, `ForwardCommand` | Application |
| Application | команды, политики, `CommandFactory`, шина событий | Domain |
| Domain | состояния матча, правила симуляции, value objects, интерфейсы-адаптеры | ничего |
| Read models | статус матча, состояние симуляции | Domain |
| Infrastructure | IoC, генераторы, репозитории, очереди, воркеры, планировщик, пул | всё |

Правило: домен не знает про IoC, JSON, потоки и очереди. Исключение — сгенерированные адаптеры и их шлюз `PropertyAccess`.

## Поток команды

```mermaid
flowchart LR
  CLI[CLI] -->|JSON| EP[Endpoint]
  EP --> CF[CommandFactory]
  CF --> MR[MessageRouter]
  MR -->|hash matchId| N{узел}
  N -->|локальный| IN[MatchWorker inbox]
  N -->|чужой| FW[ForwardCommand]
  IN --> SC[MatchScheduler]
  SC --> SL[MatchSlot: квант]
  SL --> CMD[Команда]
  CMD --> EV[IEventBus]
  EV --> POL[Политики]
  POL -->|новая команда| IN
  EV --> RM[Read models]
```

## Топология scope

```
RootScope
 ├── матчи, игроки, пул серверов, планировщик, часы
 ├── MatchScope[A]: объекты матча A, его read model, таймеры
 └── MatchScope[B]: объекты матча B, его read model, таймеры
```

Scope матча применяется на квант: слот хранит команду, разрешённую в scope матча, и переключает контекст один раз за квант. Это дешевле переключения на каждую команду и не даёт контексту протечь между матчами.

## Модули

```
SpaceBattle.Lib/
├── CodeGeneration/   AdapterGenerator, CommandRegistrationGenerator, PropertyAccess
├── Runtime/          CommandQueue, MatchSlot, MatchScheduler, MatchWorker, WorkerThread
├── Server/           Endpoint, MessageRouter, HashRing, ServerPool, ForwardCommand
├── Matches/          состояния, команды, события, политики подготовки матча
└── Simulation/       поле, корабли, тик, выстрел, столкновения
SpaceBattle.Host/     CLI
```

База остаётся в корне `SpaceBattle.Lib` без изменений; новые модули не пересекаются с ней по типам.

## Связанные страницы

- [codegen.md](codegen.md)
- [server.md](server.md)
- [routing.md](routing.md)
- [feature-match.md](feature-match.md)
