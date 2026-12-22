# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Akycha is a factory planner for the game Satisfactory: a single-project Blazor Server app (.NET 10) using EF Core with SQLite.

## Commands

```sh
dotnet tool restore                   # once: installs the pinned dotnet-ef
dotnet ef database update             # create or migrate akycha.db
dotnet run --launch-profile http      # http://localhost:55884
dotnet build
dotnet ef migrations add <Name>       # after changing Model/
```

- The port comes from `Kestrel:Endpoints` in `appsettings.json`, which overrides the `applicationUrl` values in `launchSettings.json`.
- There is no test project and no lint configuration.
- `deploy.ps1` publishes to an Azure Web App. `appsettings.Production.json` is untracked and, as of the move back to SQLite, still held a SQL Server connection string.

Version control is Jujutsu: use `jj`, not `git`.

## Database

- The development database is `akycha.db` in the project root (untracked). The connection string is relative, so run commands from there. To test against a disposable database, set `ConnectionStrings__FactoryContext="Data Source=/path/to/other.db"`.
- Migrations are not applied at startup. In development, an unmigrated database produces the EF error page.
- There is no seed data; a new database is empty.
- The app has moved from SQLite to SQL Server and back. `InitialCreate` squashes the SQL Server-era migrations, which exist only in `jj` history.
- Tables have singular names (`Part`, not `Parts`) because `FactoryContext` removes `TableNameFromDbSetConvention`.

## Authentication

A single shared password (`Akycha:Password` in configuration) is entered in the nav bar. Pages are readable by anyone. Editing is hidden in the UI rather than blocked per route: `CommandButton` renders a blank placeholder and the `*Field` controls render a `ReadonlyBox` when logged out. If Add or Delete buttons seem to be missing, check login first. New editing controls need the same `AuthorizeView` treatment.

## Domain model

- A `Recipe` runs on a `Machine` and has `Item`s, each a `Part` with a rate and an `ItemRole` (ingredient, product or byproduct).
- A `Facility` has `Process`es, each a `Recipe` run on some number of machines, plus power shards and an amplified flag.
- `Input` is a transfer of a `Part` between facilities. The same row appears in the source's `Outputs` (`From`) and the destination's `Inputs` (`To`).
- Missing inputs, excess outputs and power usage are never stored. `Facility` computes them in memory from its navigation properties, so queries must `Include` the whole graph (see `Pages/Facilities.razor`); anything left out is silently treated as absent.
- Negative `PowerUsageMegawatts` means a generator.
- `Machine.SpecialOutput` and `Quantity.PartId` can hold negative sentinel IDs (`Quantity.PowerIcon` etc.) for things that aren't parts. `ImageBox` maps these to static icons.

`schema.png` is an early diagram and is out of date.

## UI architecture

Everything is interactive server-rendered. `Components/` is split into `Pages` (routes), `Views` (per-entity `*Summary` and `*Editor`), `Controls` (generic widgets) and `Layout`.

**Master-detail:** each entity page wraps `RoutedList<T>`, passing a summary for list rows, an editor for the selection, and a `Filter` holding the `Include`s. Entities implement `IListable<T>`, whose static `Sort` also determines list grouping, because `ListBox` starts a new header whenever `Category` changes between consecutive items.

**Unit of work and autosave:** this spans `DbPage`, `IUnitOfWork` and the controls.

- Each entity page inherits `DbPage`, which owns one `FactoryContext` for the page's lifetime and cascades itself as `IUnitOfWork`. (`Statistics` creates its own short-lived context.)
- Components mutate tracked entities directly, then call `UOW.NotifyChanged()`, which saves after a 500 ms debounce. There is no save button. A mutation without `NotifyChanged()` isn't saved until something else triggers a save. The `*Field` controls call it themselves.
- Query through `UOW.Load(db => ...)`, which takes a lock, since Blazor can interleave async work on the shared context. Add and remove through `UOW.GetLoaded<T>()`.
- New entities have `Id` 0 until the save completes. Subscribe to `UOW.OnChanged` to act on the real ID, as `RecipeEditor.CreateAlternate` does.

**Fields and boxes:** `*Box` controls are plain inputs. `*Field` controls wrap them with authorization, parsing and `NotifyChanged()`; editors should use the `*Field` versions.

**Settings:** `SettingsService` is a scoped key/value store with its own context and debounce. It holds UI state such as collapsed list groups, shared by all users.

**Styling:** scoped `.razor.css` files, with colour variables in `wwwroot/app.css`. `BEM.Class("block", (condition, "modifier"))` adds modifiers as separate plain classes, not `block--modifier`.
