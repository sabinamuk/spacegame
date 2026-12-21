# SpaceBattle — вики проекта

Сервер матчей, кодогенерация и одна доменная фича — **подготовка матча** с минимальной симуляцией.

База — репозиторий прошлого семестра: команды, IoC-регистрации, геометрия, репозиторий объектов, игровой цикл, авторизация, коллизии. База не переписывается: новые модули добавляются рядом.

## Навигация

| Страница | О чём |
|---|---|
| [plan.md](plan.md) | полный план: границы, этапы, риски, допущения |
| [AI_INSTRUCTIONS.md](../AI_INSTRUCTIONS.md) | реальные промпты ИИ и их привязка к задачам/коммитам |
| [architecture.md](architecture.md) | слои, поток команды, топология scope |
| [codegen.md](codegen.md) | генерация адаптеров и регистраций команд |
| [server.md](server.md) | воркеры, слоты, кванты, планировщик, остановка |
| [routing.md](routing.md) | endpoint, hash-кольцо, перенаправление |
| [allocation.md](allocation.md) | пул серверов и стратегия выделения |
| [feature-match.md](feature-match.md) | подготовка матча: состояния, команды, события, политики |
| [simulation.md](simulation.md) | поле, корабли, тик, столкновения, стрельба |
| [cli.md](cli.md) | грамматика команд, режимы, ошибки, часы |
| [testing.md](testing.md) | уровни тестов, виртуальное время, arch-тесты |
| [traceability.md](traceability.md) | карточка → класс → тест |
| [how-to-add-command.md](how-to-add-command.md) | как добавить команду |
| [adr/](adr/0001-base.md) | журнал архитектурных решений |

## Что уже есть в базе

- **Команды**: `ICommand`, `EmptyCommand`, `MacroCommand`, `MacroCommandStrategy`, `SendCommand`, `CommandInjectableCommand`, `Actions.Start/Stop`.
- **Геометрия**: `Vector`, `Angle`.
- **Объекты**: `GameObjectRepository`, `MovingObjectAdapter`, `ShootCommand`.
- **Игровой цикл**: `Game` (очередь команд и `Update`).
- **Авторизация**: `CheckAuthorizationCommand`, `IAuthorizationService`.
- **Коллизии**: `SpatialHash`, `CollisionMap`, `CollisionDetector`, `SweptCollisionDetector`, `CheckCollisionCommand`.
- **IoC**: `App.Ioc`/`App.Scopes` из `Common/`.

## Что добавляется

- Кодогенерация адаптеров и регистраций команд (Reflection.Emit).
- Рантайм: SPSC-очередь, слоты матчей, планировщик, кванты, scope на матч.
- Сервер: endpoint, hash-маршрутизация, пул серверов, аллокация.
- Фича «Подготовка матча»: согласие 20 с, готовность, сервер, старт или отмена.
- Симуляция: ввод кораблей и команд, тики, столкновения, выстрелы.
- CLI и документация.

## Правила

1. Страница обновляется в том же PR, что и код.
2. Решение, которое нельзя понять из кода за минуту, описывается здесь.
3. Архитектурный выбор фиксируется отдельным ADR.
4. В коде — комментарии только «почему», без отсылок к учебному процессу и чужим репозиториям.
