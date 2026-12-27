# ModularBlazor.Module.ERP.Consolidation

Group consolidation for the ModularBlazor ERP: groups of companies reported as one, each with its own small chart of accounts and a mapping of the member companies' accounts to it. See `erp-architecture-plan.md`, phase 16 (slices G0 to G6).

**Status: G3 (module version 0.4.0).** Groups, their member companies and ownership shares, the group chart, the account mapping, and now the member companies' accounts and monthly postings read from Finance. Now also the translation of the members into the group currency and the intercompany eliminations. No runs or reports yet (G4, G5). It reads MasterData's companies and daily exchange rates (`erp-masterdata.company-changed.v1`, `erp-masterdata.exchange-rate-changed.v1`) and Finance's accounts and journal entries (`erp-finance.account-changed.v1`, `erp-finance.journal-posted.v1`) and publishes nothing.

- **Groups:** a code, English and Arabic names, the group currency, the parent company and the member companies (the parent among them) with the share the group owns. The parent is always 100 percent; a member below 100 is a minority holding. At most 50 companies; a company is a member once. Every member must be an active company MasterData knows and the caller may see (checked when added, as every module's reads do). A group is switched off, not deleted, once it has a chart or a mapping.
- **Chart:** the group's own accounts (code, names, type asset, liability, equity, revenue or expense). An account that member accounts are mapped to cannot be switched off or deleted.
- **Mapping:** one row per group, member company and company account; mapping an account again moves it. The company must be a member and the target an active account of the chart. A member that has mapped accounts cannot be taken out of the group.
- **Member balances (G1):** one copy of each Finance account (code, names, type, header or not, removed) and, per company, account and month, the running debit and credit totals of the posted entries (the lines are not kept; an entry counts once per company and number, so Finance's replay is safe to run twice). Amounts are in each company's own currency (translation is G2). Every company's events are kept, not only members', so a company added to a group later needs no replay of its own. **After installing the module, run Finance's replay for each company** (`POST /api/erp-finance/replay/{company}?events=account-changed,journal-posted`); the module has no replay of its own because it owns no events.
- **Unmapped accounts:** `groups/{code}/accounts?company=&unmappedOnly=` lists the member companies' accounts with what was posted and where each is mapped. *Unmapped only* gives the accounts that have postings, are not header accounts and have no mapping (G4 will stop a final run while any exist). Only member companies the caller holds `groups.read` for (tenant-wide or `company:CODE`) are listed, so a user never sees another company's postings. The dashboard has a tile with the count. A header account of a company cannot be mapped; an account not announced yet can.
- **Translation (G2):** `groups/{code}/translation?year=&month=` gives each member's postings in the group currency to the end of that month, on the group accounts they are mapped to, one column per member and a group total. Rules (fixed, no rate types to choose): assets and liabilities at the **closing rate** (the latest rate entered on or before the month's last day); equity, each month's movement at **that month's average rate**; revenue and expenses, the months of the year (calendar year) up to the period, each at **its own month's average**; the results of earlier years are one line at their months' averages. The **translation reserve** is what makes each member add up to nothing again; lines are rounded to two decimals first, so it balances exactly. The average of a month is the mean of the rates entered in it, or the rate in force when it began if none was entered. A pair entered only the other way round is inverted; nothing is triangulated through a third currency. A missing rate is named (pair, closing or average, month), its amounts count as zero and `complete` is false; so is it while accounts with postings are unmapped. Only members the caller may read are included (`restricted` says some were left out). Nothing is stored: it is worked out from the copies each time. Read with `groups.read`.
- **Eliminations (G3):** the owner defines *elimination rules* on two accounts of the group chart: the **debit account** (the entry debits it; normally a credit balance: intercompany payable, sales, dividend income) and the **credit account** (normally a debit balance: intercompany receivable, purchases, dividends paid). `groups/{code}/eliminations` lists, adds, changes (PUT with version) and deletes rules (write needs `eliminations.write`, the sixth permission); `groups/{code}/eliminations/result?year=&month=` runs the active rules, in code order, on the group's translated balances. Per rule it gives both sides, the amount **eliminated** (the smaller side, when both have the expected sign) and the **difference** (credit side minus debit side), which is shown and never forced; and the entries as net amounts per account, which add up to nothing. Two rules on one account never eliminate the same money twice. Nothing is stored. An account a rule uses cannot be switched off or deleted. **Limit:** a rule works on whole accounts of the group, not per pair of companies, because Finance's journal lines carry no partner company; pair-by-pair matching needs that dimension first. `complete` and `restricted` come from the translation under it.
- **Rates:** this module keeps its own copy of each day's rate. MasterData's replay does not send rates yet, so rates entered **before** the module was installed are not known to it; re-save them (or add a rate replay to MasterData) once.
- **API** (`/api/erp-consolidation`): `dashboard` (counts), `groups` (list, get, create, update with version, delete), `groups/{code}/chart` (list, create, update, delete), `groups/{code}/mapping` (list by company, set, delete), `groups/{code}/accounts` (member accounts), `groups/{code}/translation` (translated members), `groups/{code}/eliminations` (rules) and `groups/{code}/eliminations/result`.
- **Permissions:** `erp-consolidation.read` (dashboard), `.groups.read`, `.groups.write`, `.chart.write`, `.mapping.write`.
- **Screens** (menu *Consolidation*): *Dashboard* (tiles are plain markup), *Groups* (MudTail's data table for the list; the detail card, member rows and form are plain markup), *Chart of accounts* and *Account mapping* (plain tables with an action per row and plain forms: MudTail's data table has row click only; the mapping screen also lists the company accounts with a *Map* button) *Translation* (a plain table with a column per member) and *Eliminations* (rules table and form, then the outcomes and entries; plain markup). All have the page header from MudTail, in English and Arabic.
- **Limits:** reading a group still shows all its members to anyone with `groups.read` (only the postings are filtered by company). Postings are taken as the company's own currency, as Reporting does; a member's fiscal year is assumed to be the calendar year (as the group's). The migrations are tested on PostgreSQL only.

## Plan

| Slice | Delivers |
| --- | --- |
| G0 **Done (pushed `d531bad`)** | This repo: the module, groups and members with shares, the group chart, the mapping, permissions, dashboard counts |
| G1 **Built (local)** | Copies of member accounts and monthly postings from Finance events, the list of unmapped accounts, the dashboard tile |
| G2 **Built (local)** | Currency translation (closing, average, month-average for equity) and the reserve line |
| G3 **Built (local)** | Intercompany eliminations (rules on two group accounts), differences shown |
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
