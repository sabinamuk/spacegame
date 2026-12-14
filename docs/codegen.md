# Кодогенерация

## Зачем

Адаптеров много, они однотипны: геттер читает свойство из мешка, сеттер пишет. Писать их руками — дублирование и риск рассинхронизации с интерфейсом. Поэтому адаптеры и регистрации команд создаются во время выполнения.

## Генератор адаптеров

Вход — интерфейс только со свойствами. Выход — тип, реализующий его.

Что создаёт `AdapterGenerator` через `TypeBuilder`:

- поле `IDictionary<string, object> _item`;
- конструктор с проверкой на `null`;
- для каждого свойства — `get_X` и/или `set_X`, чей IL вызывает шлюз;
- тип кэшируется по интерфейсу.

IL намеренно примитивный:

```text
get_X:
  ldarg.0
  ldfld   _item
  ldstr   "Properties.SpaceBattle.Lib.Matches.IMatch.State"
  call    T PropertyAccess.Get<T>(object item, string key)
  ret

set_X:
  ldarg.0
  ldfld   _item
  ldstr   "Properties.SpaceBattle.Lib.Matches.IMatch.State"
  ldarg.1
  call    void PropertyAccess.Set<T>(object item, string key, T value)
  ret
```

Вся логика — в шлюзе:

```csharp
public static T Get<T>(object item, string key) => Ioc.Resolve<T>(key, item);
public static void Set<T>(object item, string key, T value) =>
    Ioc.Resolve<App.ICommand>(key + ".Set", item, value).Execute();
```

Почему шлюз, а не IL на каждый случай: IL остаётся одинаковым, ошибки типов и ключей собираются в одном месте, тестируется один метод.

## Ключи

Одна схема:

- чтение: `Properties.{ПолноеИмяИнтерфейса}.{Свойство}`;
- запись: тот же ключ + `.Set`.

Полное имя обязательно: два интерфейса с одинаковым коротким именем в разных namespace не должны конфликтовать.

Вычисляемые свойства (например, позиция, собранная из координат) регистрируются обычной стратегией с тем же ключом.

## Регистрации команд

`CommandRegistrationGenerator`:

1. сканирует сборку на реализации `ICommand`;
2. требует ровно один публичный конструктор;
3. требует, чтобы все параметры были интерфейсами;
4. собирает фабрику через Expression Trees;
5. регистрирует `Commands.{ПолноеИмя_с_подчёркиваниями}`;
6. добавляет короткий алиас `Commands.{ИмяКласса}`, если он уникален;
7. возвращает список имён.

Любое нарушение — ошибка на старте с перечнем проблемных типов. Молча пропускать нельзя: иначе команда «есть», но не резолвится.

## Шаблоны

Шаблоны лежат в `SpaceBattle.Lib/CodeGeneration/Templates/` и встраиваются в сборку как embedded resources.

| Шаблон | Что задаёт |
|---|---|
| `AdapterTemplate.txt` | класс адаптера, поле мешка, конструктор |
| `AdapterPropertyTemplate.txt` | свойство с аксессорами |
| `AdapterGetterTemplate.txt` | геттер через `PropertyAccess.Get` |
| `AdapterSetterTemplate.txt` | сеттер через `PropertyAccess.Set` |
| `CommandRegistrationTemplate.txt` | строку регистрации команды |

`TemplateProvider` читает шаблон, подставляет значения и падает, если остался неразрешённый placeholder. `AdapterSourceGenerator` собирает из шаблонов читаемый C#-исходник адаптера, `CommandRegistrationGenerator.GenerateSource` — строку регистрации команды.

Важно: рантайм компилирует тип через Reflection.Emit, а шаблоны дают тот же результат в виде исходника для чтения. Оба пути строятся из одной модели `AdapterModel`, поэтому не расходятся.

Примеры сгенерированного кода — в `docs/generated/`.

## Ограничения

- Только свойства: без методов, событий, индексаторов.
- Без generic-интерфейсов и наследования интерфейсов.
- Рефлексия — только на старте.

## Совместимость с базой

Адаптер принимает словарь, поэтому объекты из `GameObjectRepository` подходят напрямую. Рукописный `MovingObjectAdapter` для `IMovable` остаётся как есть: генератор обслуживает только новые интерфейсы.

## Проверки

- arch-тест: нет рукописных реализаций новых доменных интерфейсов;
- arch-тест: `App.Ioc` только в composition-слое, сгенерированных типах и `PropertyAccess`;
- arch-тест: `new` только в стратегиях, фабриках, регистрациях;
- тест: get/set меняют мешок, отсутствующее свойство даёт понятную ошибку с именем;
- тест: повторная генерация берёт тип из кэша;
- тест: сгенерированный текст содержит все свойства и ключи;
- тест: шаблоны рендерятся, неразрешённый placeholder даёт ошибку;
- тест: `AdapterGenerator.GetSource` совпадает с `AdapterSourceGenerator.Generate`.

ADR: [0003-codegen-emit.md](adr/0003-codegen-emit.md).
