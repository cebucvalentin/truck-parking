# desktop-history-view Specification

## Purpose

A paginated, plate-filterable parking history inside the native desktop client, with CSV export identical to the web application's.

## Requirements

### Requirement: Desktop client provides a paginated history view
The WinForms desktop client SHALL provide a history view, opened from the main window, that displays parking session history sourced from `ParkingApp.Api`'s `GET /History` endpoint. The view SHALL display, for each session, the same fields as the Web application's History page: Plate, Spot, Country, Status (derived from whether the session has an exit time), Entered, Left, and Stayed (duration). The view SHALL bind directly to the shared `HistoryEntryDTO`/`HistoryPageDTO` models; it SHALL NOT introduce a separate local row shape for this data.

#### Scenario: Opening the history view loads the first page
- **WHEN** an operator opens the desktop client's history view
- **THEN** it calls `GET /History` with no plate filter and displays the first page of sessions, trucks still inside listed first, using the same columns as the Web History page

#### Scenario: Open session shows elapsed duration
- **WHEN** the history view displays a session with no exit time
- **THEN** it shows Status "Inside", a blank Left value, and a Stayed value reflecting elapsed time since entry

#### Scenario: Closed session shows recorded duration
- **WHEN** the history view displays a session that has an exit time
- **THEN** it shows Status "Left", the exit time in the Left column, and the recorded Stayed duration

### Requirement: Desktop history view supports pagination
The desktop history view SHALL request history in pages of 25 sessions per request via `GET /History`'s `offset`/`postsPerPage` parameters, matching the Web page's page size, and SHALL provide controls to move to the previous and next page. The previous-page control SHALL be disabled on the first page; the next-page control SHALL be disabled on the last page, as reported by the response's pagination info.

#### Scenario: Advancing to the next page
- **WHEN** an operator activates the next-page control and more pages remain
- **THEN** the view requests the next 25 sessions using an increased offset and displays them

#### Scenario: Next-page control disabled on the last page
- **WHEN** the currently displayed page is the last page of results
- **THEN** the next-page control is disabled

#### Scenario: Previous-page control disabled on the first page
- **WHEN** the currently displayed page is the first page of results
- **THEN** the previous-page control is disabled

### Requirement: Desktop history view supports plate filtering
The desktop history view SHALL allow filtering displayed sessions by plate, passed as the `plate` query parameter to `GET /History`, using the same partial-match behavior as the Web History page. Applying a new filter SHALL reset pagination to the first page.

#### Scenario: Filtering by plate
- **WHEN** an operator enters a plate value and searches
- **THEN** the view requests history filtered by that plate and displays only matching sessions, starting from the first page

### Requirement: Desktop history export matches the Web application's CSV export
The desktop history view SHALL provide a CSV export action that calls `ParkingApp.Api`'s `GET /History/export` endpoint directly, passing the same optional plate filter and optional date-range (`from`/`to`) parameters as the Web application's export link, using the same date-boundary conventions (a `to` date includes the entirety of that day). The desktop client SHALL save the response's CSV content to a local file; it SHALL NOT construct the CSV client-side from separately fetched history rows.

#### Scenario: Export without any filter produces the full history CSV
- **WHEN** an operator exports history from the desktop client with no plate filter and no date range
- **THEN** the saved CSV file is the same content `GET /History/export` would return for that unfiltered request — the complete history, grouped and totaled per the export's existing format

#### Scenario: Export respects plate and date filters
- **WHEN** an operator exports history from the desktop client with a plate filter and/or a date range set
- **THEN** the request to `GET /History/export` includes those parameters, and the saved CSV reflects only the matching sessions

#### Scenario: Desktop and Web exports are structurally identical for the same query
- **WHEN** the desktop client and the Web application export history using the same plate filter and date range
- **THEN** the two resulting CSV files have identical structure, columns, grouping, and totals, since both are produced by the same server-side export logic

### Requirement: History reads do not use offline buffering
Unlike entry and exit submissions, a failed `GET /History` or `GET /History/export` request in the desktop client SHALL NOT be queued for later replay. The history view SHALL display a visible error indication when the request fails.

#### Scenario: API unreachable while viewing history
- **WHEN** the desktop client cannot reach `ParkingApp.Api` while the history view is open
- **THEN** the view shows a visible error message rather than silently showing stale or empty data

#### Scenario: API unreachable during export
- **WHEN** the desktop client cannot reach `ParkingApp.Api` while an export is requested
- **THEN** the operator sees a visible error indication and no CSV file is written
