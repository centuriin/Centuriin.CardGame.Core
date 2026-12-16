# Centuriin.CardGame.Core

## Русский 🇷🇺

Модульный движок для карточных игр на .NET 10 с ECS, обработкой команд и событийной моделью состояния. Проект находится на стадии прототипа; воспроизведение событий и восстановление партий ещё дорабатываются.

### Структура решения

| Проект | Назначение |
| --- | --- |
| `Engine` | Сущности, компоненты, игровые системы, команды, события и состояние партии. Бывший проект `Common`. |
| `Application` | Сессии, запуск партий, инициализация и события приложения. |
| `Extensions.DependencyInjection` | Регистрация движка и создание его зависимостей через Microsoft.Extensions.DependencyInjection. |
| `Infrastructure/Storage/Abstractions` | Контракты репозиториев описаний партий, снимков, событий, колод и шаблонов. |
| `InMemory` | Шаблоны стандартных карт и демонстрационные шаблоны зон в памяти. |
| `Drunkard` | Разрабатываемый модуль игры «Пьяница». |
| `Console` | Пример подключения модулей и запуска сессий с демонстрационными репозиториями. |
| `Engine.Tests`, `Application.Tests`, `Drunkard.Tests` | Тесты движка, слоя приложения и игры «Пьяница». |

### Сборка и запуск

Требуются .NET SDK 10 или новее с поддержкой целевой платформы `net10.0` и среда выполнения .NET 10.

Из корня репозитория:

```shell
dotnet restore Centuriin.CardGame.Core.slnx
dotnet build Centuriin.CardGame.Core.slnx --no-restore
dotnet run --project Console/Console.csproj --no-build
```

После сборки запусти все тестовые проекты из корня репозитория.

```shell
dotnet test --solution Centuriin.CardGame.Core.slnx --no-build
```

Тестовые проекты используют xUnit v3 и Microsoft.Testing.Platform.

### Коды отказа команд

Подключи пакет `Centuriin.CardGame.Core.Engine.Models` напрямую в C#-проекте,
который объявляет причины отказа. Пакет включает Roslyn-анализатор, который
проверяет коды при компиляции. При транзитивной ссылке подключение анализатора
зависит от проекта-потребителя.

Унаследуй класс причин игры от `CommandReason` и объяви игровые коды как
`public const int` со значениями от 1000. Независимые игры могут использовать
одинаковые числа. `ReasonRange` выделяет диапазон для класса, а `ReservedReason`
резервирует код или включительный интервал в классе и его наследниках. При
удалении опубликованной причины оставляй её код в `ReservedReason`. Сохраняй
значения опубликованных кодов, поскольку C# подставляет константы при компиляции.

Правило возвращает `CommandValidationResult.Rejected(код)` или
`CommandValidationResult.Passed`. Сессия передаёт `StatusCode` в ответе и уведомлении
об отказе. Клиент может выбрать локализованное сообщение по коду и показать общую
подсказку для неизвестного кода.

### Текущее состояние

- Реализованы сущности игроков, карт и зон, компоненты, валидация команд, конфигурация систем и доставка событий.
- Ведущая игра (`MasterGame`) генерирует и применяет события; реплика (`ReplicaGame`) подготавливает команды для внешнего исполнения и применяет полученные пакеты событий.
- Применение записанных событий отделено от генерации последующих событий. Начальная раздача и порядок игроков пока используют случайное перемешивание без задаваемого seed.
- `Drunkard` создаёт колоду из 36 или 52 карт по настройке `GameSettings.DeckType`: шаблоны полной колоды фильтруются до создания сущностей. Пока используется `FakeCommand`; полный игровой цикл и определение победителя ещё не реализованы.
- `UseInMemoryStorage()` регистрирует репозиторий шаблонов зон. Репозитории колод, описаний партий и снимков в примере регистрируются отдельно в `Console/Program.cs`.
- Сохранение истории, восстановление и создание реплик ещё дорабатываются. Консольный пример демонстрирует подключение и запуск сессий.

XML-документация находится в исходниках C#. Реализации наследуют документацию контрактов через `<inheritdoc/>`; при сборке библиотек создаются XML-файлы документации.

### Лицензирование

Текущие библиотечные проекты объявляют лицензию **MIT** в метаданных пакетов. Тексты лицензии находятся в файлах `LICENSE.txt` в каталогах `Engine`, `Drunkard` и `Extensions.DependencyInjection`.

Для будущего отдельного ядра коллекционной карточной игры планируется **GPL-3.0-only**. Этот модуль пока не входит в решение.

---

<details>
<summary><b>English version</b></summary>

## English 🇬🇧

A modular card game engine on .NET 10 with ECS, command processing, and an event-based state model. The project is a prototype; event replay and game restoration are still being developed.

### Solution structure

| Project | Purpose |
| --- | --- |
| `Engine` | Entities, components, game systems, commands, events, and game state. Formerly named `Common`. |
| `Application` | Sessions, game startup, initialization, and application events. |
| `Extensions.DependencyInjection` | Engine registration and dependency creation through Microsoft.Extensions.DependencyInjection. |
| `Infrastructure/Storage/Abstractions` | Repository contracts for game descriptions, snapshots, events, decks, and templates. |
| `InMemory` | Standard card templates and demonstration zone templates held in memory. |
| `Drunkard` | The Drunkard game module under development. |
| `Console` | A module registration and session startup example using demonstration repositories. |
| `Engine.Tests`, `Application.Tests`, `Drunkard.Tests` | Tests for the engine, application layer, and Drunkard game. |

### Build and run

Requires .NET SDK 10 or later with support for the `net10.0` target framework, and the .NET 10 runtime.

From the repository root:

```shell
dotnet restore Centuriin.CardGame.Core.slnx
dotnet build Centuriin.CardGame.Core.slnx --no-restore
dotnet run --project Console/Console.csproj --no-build
```

After building, run all test projects from the repository root.

```shell
dotnet test --solution Centuriin.CardGame.Core.slnx --no-build
```

The test projects use xUnit v3 and Microsoft.Testing.Platform.

### Command rejection codes

Reference the `Centuriin.CardGame.Core.Engine.Models` package directly in the C#
project that declares rejection reasons. The package includes a Roslyn analyzer
that checks codes at compile time. Analyzer availability through a transitive
reference depends on the consuming project.

Derive the game's reason class from `CommandReason` and declare game codes as
`public const int` values starting at 1000. Independent games may reuse numbers.
`ReasonRange` assigns a range to a class, and `ReservedReason` reserves a code or
inclusive interval in the class and its descendants. When removing a published
reason, keep its code in `ReservedReason`. Keep published values stable because
C# inlines constants at compile time.

A rule returns `CommandValidationResult.Rejected(code)` or
`CommandValidationResult.Passed`. The session includes `StatusCode` in the response
and rejection notification. Clients can select a localized message by code and
show a generic message for unknown codes.

### Current status

- Player, card, and zone entities, components, command validation, system configuration, and event dispatch are implemented.
- The authoritative game (`MasterGame`) produces and applies events; a replica (`ReplicaGame`) prepares commands for external execution and applies received event batches.
- Applying recorded events is separate from producing successor events. Initial dealing and player order currently use random shuffling without a configurable seed.
- `Drunkard` creates a 36-card or 52-card deck according to `GameSettings.DeckType`, filtering full-deck templates before creating entities. It currently uses `FakeCommand`; a complete game loop and winner determination are not implemented yet.
- `UseInMemoryStorage()` registers the zone template repository. The example registers deck, game description, and snapshot repositories separately in `Console/Program.cs`.
- The host passes `GameTypeId → IGameModule` mappings to `AddCardGameCore`. Modules declare ordinary scoped dependencies and entity initializers registered as keyed scoped services under the module's key before DI is built. The cache receives the prepared mappings; the host assigns game type identifiers.
- History persistence, restoration, and replica creation are still being developed. The console example demonstrates registration and session startup.

XML documentation is included in the C# sources. Implementations inherit contract documentation through `<inheritdoc/>`; library builds produce XML documentation files.

### Licensing

The current library projects declare **MIT** in their package metadata. License texts are available in the `LICENSE.txt` files under `Engine`, `Drunkard`, and `Extensions.DependencyInjection`.

The planned separate collectible card game core is intended to use **GPL-3.0-only**. That module is not part of the solution yet.

</details>
