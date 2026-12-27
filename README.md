# ModularBlazor.Module.ERP.Consolidation

Group consolidation for the ModularBlazor ERP: groups of companies reported as one, each with its own small chart of accounts and a mapping of the member companies' accounts to it. See `erp-architecture-plan.md`, phase 16 (slices G0 to G6).

**Status: G0 (module version 0.1.0).** Groups, their member companies and ownership shares, the group chart and the account mapping. No balances, translation, eliminations or reports yet (G1 to G5). It reads MasterData's companies (`erp-masterdata.company-changed.v1`) and publishes nothing.

- **Groups:** a code, English and Arabic names, the group currency, the parent company and the member companies (the parent among them) with the share the group owns. The parent is always 100 percent; a member below 100 is a minority holding. At most 50 companies; a company is a member once. Every member must be an active company MasterData knows and the caller may see (checked when added, as every module's reads do). A group is switched off, not deleted, once it has a chart or a mapping.
- **Chart:** the group's own accounts (code, names, type asset, liability, equity, revenue or expense). An account that member accounts are mapped to cannot be switched off or deleted.
- **Mapping:** one row per group, member company and company account; mapping an account again moves it. The company must be a member and the target an active account of the chart. A member that has mapped accounts cannot be taken out of the group.
- **API** (`/api/erp-consolidation`): `dashboard` (counts), `groups` (list, get, create, update with version, delete), `groups/{code}/chart` (list, create, update, delete), `groups/{code}/mapping` (list by company, set, delete).
- **Permissions:** `erp-consolidation.read` (dashboard), `.groups.read`, `.groups.write`, `.chart.write`, `.mapping.write`.
- **Screens** (menu *Consolidation*): *Dashboard* (tiles are plain markup), *Groups* (MudTail's data table for the list; the detail card, member rows and form are plain markup), *Chart of accounts* and *Account mapping* (plain tables with an action per row and plain forms: MudTail's data table has row click only). All have the page header from MudTail, in English and Arabic.
- **Limits in G0:** reading a group shows all its members to anyone with `groups.read`; filtering members by what the user may open arrives with the balances (G1). The migration is tested on PostgreSQL only.

## Plan

| Slice | Delivers |
| --- | --- |
| G0 **Built (local)** | This repo: the module, groups and members with shares, the group chart, the mapping, permissions, dashboard counts |
| G1 | Copies of member balances from Finance events, replay, the list of unmapped accounts |
| G2 | Currency translation (closing, average, historic) and the reserve line |
| G3 | Intercompany pairs and eliminations, differences shown |
| G4 | Runs (draft, final, reopen) with frozen figures |
| G5 | Group reports and Excel, the Group tile on Reporting, replay |
| G6 | Run in the Suite end to end |

Assumed until answered: see the plan, phase 16 (minority share as one line, one fiscal year for the group).

## Layout

Same layers as the other ERP modules: `Core` (company copy, group, group account, mapping), `UseCases`, `Infrastructure` (EF Core, migrations for PostgreSQL, SQL Server, MySQL and Oracle, tested on PostgreSQL only, HTTP to MasterData), `Web` (module entry, endpoints), `Client` (NSwag client from `src/openapi/erp-consolidation.json`), `Admin` (Blazor screens, Arabic and English). Tests: unit, integration (PostgreSQL in a container), Admin (bUnit).
Module id and route `erp-consolidation`; settings section `Consolidation` (`ApiBaseUrl`); schema `erp_consolidation`; API under `/api/erp-consolidation`.

## Developing

```powershell
dotnet build ModularBlazor.Module.ERP.Consolidation.slnx
dotnet run --project tests/ModularBlazor.Module.ERP.Consolidation.UnitTests
dotnet run --project tests/ModularBlazor.Module.ERP.Consolidation.IntegrationTests   # needs Docker
dotnet run --project tests/ModularBlazor.Module.ERP.Consolidation.Admin.Tests
```
