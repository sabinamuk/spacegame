# SpaceBattle

Учебный проект по объектно-ориентированному анализу и проектированию: **сервер матчей**, **кодогенерация** и одна доменная фича — **подготовка матча** с минимальной симуляцией.

База — репозиторий прошлого семестра: команды, IoC, геометрия, репозиторий объектов, игровой цикл, авторизация и коллизии. База не переписывается: новые модули добавляются рядом, в своих namespace и папках.

## Статус

Документация и план готовы, реализация в работе. Порядок этапов — в [docs/plan.md](docs/plan.md).

## Что уже есть

- **Команды**: `ICommand`, `EmptyCommand`, `MacroCommand`, `MacroCommandStrategy`, `SendCommand`, `CommandInjectableCommand`, `Actions.Start/Stop`.
- **Геометрия**: `Vector`, `Angle`.
- **Объекты**: `GameObjectRepository`, `MovingObjectAdapter`, `ShootCommand`.
- **Игровой цикл**: `Game` — очередь команд и `Update`.
- **Авторизация**: `CheckAuthorizationCommand`, `IAuthorizationService`.
- **Коллизии**: `CollisionMap`, `CollisionDetector`, `SweptCollisionDetector`, `SpatialHash`, `CheckCollisionCommand`.
- **IoC**: `App.Ioc` и `App.Scopes` из `Common/`.
- **Тесты**: xUnit + Moq, 35 файлов.

## Что добавляется

| Модуль | Содержимое |
|---|---|
| `CodeGeneration` | генерация адаптеров и регистраций команд через Reflection.Emit |
| `Runtime` | SPSC-очередь, слоты матчей, планировщик, кванты, scope |
| `Server` | endpoint, hash-маршрутизация, пул серверов, аллокация |
| `Matches` | подготовка матча: согласие 20 с, готовность, сервер, старт или отмена |
| `Simulation` | поле, корабли с курсом, снаряды, столкновения |
| `SpaceBattle.Host` | CLI: текстовые команды, сценарии, два режима времени |

## Стек

- .NET 9 (C#), nullable, implicit usings;
- xUnit, Moq, coverlet;
- IoC-контейнер `App.Ioc` / `App.Scopes` из `Common/core.dll` и `Common/scopes.dll`;
- CI: GitHub Actions — формат, сборка, тесты, отчёт покрытия.

## Структура

```
SpaceBattle.sln
├── Common/              core.dll, scopes.dll
├── SpaceBattle.Lib/     библиотека: база + новые модули
├── SpaceBattle.Tests/   тесты
├── SpaceBattle.Host/    CLI (появится на этапе M7)
└── docs/                вики и план
```

## Быстрый старт

```bash
dotnet build SpaceBattle.sln
dotnet test SpaceBattle.Tests/SpaceBattle.Tests.csproj
```

`Common/*.dll` подключены через `HintPath`; дополнительных пакетов не требуется.

## Документация

| Страница | О чём |
|---|---|
| [docs/index.md](docs/index.md) | навигация по вики |
| [docs/plan.md](docs/plan.md) | план: границы, этапы, риски, допущения |
| [AI_INSTRUCTIONS.md](AI_INSTRUCTIONS.md) | реальные промпты ИИ и их привязка к задачам/коммитам |
| [docs/architecture.md](docs/architecture.md) | слои, поток команды, топология scope |
| [docs/codegen.md](docs/codegen.md) | генерация адаптеров и регистраций |
| [docs/server.md](docs/server.md) | воркеры, кванты, планировщик, остановка |
| [docs/routing.md](docs/routing.md) | endpoint, hash-кольцо, перенаправление |
| [docs/allocation.md](docs/allocation.md) | пул серверов и стратегия выделения |
| [docs/feature-match.md](docs/feature-match.md) | подготовка матча: состояния, команды, политики |
| [docs/simulation.md](docs/simulation.md) | поле, курс, снаряды, столкновения |
| [docs/cli.md](docs/cli.md) | грамматика команд, режимы, ошибки |
| [docs/testing.md](docs/testing.md) | уровни тестов, виртуальное время, arch-тесты |
| [docs/traceability.md](docs/traceability.md) | карточка → класс → тест |
| [docs/adr/](docs/adr/0001-base.md) | журнал архитектурных решений |

## Как устроен поток команды

```
CLI → JSON → Endpoint → CommandFactory → MessageRouter → узел
    → очередь матча → планировщик → квант в scope матча
    → команда → события → политики → новые команды
```

## Правила

- Код на английском, документация на русском.
- Порог покрытия 90% показывается в отчёте CI и не блокирует merge.
- Новое архитектурное решение оформляется ADR в `docs/adr/`.

## Этапы

| Этап | Содержание |
|---|---|
| M1 | база, единый `ICommand`, документация |
| M2 | ядро и value objects |
| M3 | кодогенерация |
| M4 | рантайм: очередь, квант, воркеры |
| M5 | endpoint, hash, пул |
| M6 | подготовка матча |
| M7 | симуляция и CLI |
| M8 | документация и релиз |
