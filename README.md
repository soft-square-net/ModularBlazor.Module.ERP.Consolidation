# ModularBlazor.Module.ERP.Consolidation

Group consolidation for the ModularBlazor ERP: groups of companies reported as one, each with its own small chart of accounts and a mapping of the member companies' accounts to it. See `erp-architecture-plan.md`, phase 16 (slices G0 to G6).

**Status: G1 (module version 0.2.0).** Groups, their member companies and ownership shares, the group chart, the account mapping, and now the member companies' accounts and monthly postings read from Finance. No translation, eliminations or reports yet (G2 to G5). It reads MasterData's companies (`erp-masterdata.company-changed.v1`) and Finance's accounts and journal entries (`erp-finance.account-changed.v1`, `erp-finance.journal-posted.v1`) and publishes nothing.

- **Groups:** a code, English and Arabic names, the group currency, the parent company and the member companies (the parent among them) with the share the group owns. The parent is always 100 percent; a member below 100 is a minority holding. At most 50 companies; a company is a member once. Every member must be an active company MasterData knows and the caller may see (checked when added, as every module's reads do). A group is switched off, not deleted, once it has a chart or a mapping.
- **Chart:** the group's own accounts (code, names, type asset, liability, equity, revenue or expense). An account that member accounts are mapped to cannot be switched off or deleted.
- **Mapping:** one row per group, member company and company account; mapping an account again moves it. The company must be a member and the target an active account of the chart. A member that has mapped accounts cannot be taken out of the group.
- **Member balances (G1):** one copy of each Finance account (code, names, type, header or not, removed) and, per company, account and month, the running debit and credit totals of the posted entries (the lines are not kept; an entry counts once per company and number, so Finance's replay is safe to run twice). Amounts are in each company's own currency (translation is G2). Every company's events are kept, not only members', so a company added to a group later needs no replay of its own. **After installing the module, run Finance's replay for each company** (`POST /api/erp-finance/replay/{company}?events=account-changed,journal-posted`); the module has no replay of its own because it owns no events.
- **Unmapped accounts:** `groups/{code}/accounts?company=&unmappedOnly=` lists the member companies' accounts with what was posted and where each is mapped. *Unmapped only* gives the accounts that have postings, are not header accounts and have no mapping (G4 will stop a final run while any exist). Only member companies the caller holds `groups.read` for (tenant-wide or `company:CODE`) are listed, so a user never sees another company's postings. The dashboard has a tile with the count. A header account of a company cannot be mapped; an account not announced yet can.
- **API** (`/api/erp-consolidation`): `dashboard` (counts), `groups` (list, get, create, update with version, delete), `groups/{code}/chart` (list, create, update, delete), `groups/{code}/mapping` (list by company, set, delete), `groups/{code}/accounts` (member accounts).
- **Permissions:** `erp-consolidation.read` (dashboard), `.groups.read`, `.groups.write`, `.chart.write`, `.mapping.write`.
- **Screens** (menu *Consolidation*): *Dashboard* (tiles are plain markup), *Groups* (MudTail's data table for the list; the detail card, member rows and form are plain markup), *Chart of accounts* and *Account mapping* (plain tables with an action per row and plain forms: MudTail's data table has row click only; the mapping screen also lists the company accounts with a *Map* button). All have the page header from MudTail, in English and Arabic.
- **Limits:** reading a group still shows all its members to anyone with `groups.read` (only the postings are filtered by company). Postings are taken as the company's own currency, as Reporting does. The migrations are tested on PostgreSQL only.

## Plan

| Slice | Delivers |
| --- | --- |
| G0 **Done (pushed `d531bad`)** | This repo: the module, groups and members with shares, the group chart, the mapping, permissions, dashboard counts |
| G1 **Built (local)** | Copies of member accounts and monthly postings from Finance events, the list of unmapped accounts, the dashboard tile |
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
