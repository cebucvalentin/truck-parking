# history-csv-export

## Purpose

Defines the CSV export capability for parking session history, allowing users to download session data (optionally filtered by plate and/or date range) as a CSV file matching the History page's display format.

## Requirements

### Requirement: Export parking history as CSV
The system SHALL provide an endpoint that returns parking session history as a downloadable CSV file, with columns Plate, Spot, Status, Entered, Left, Stayed — matching the columns shown on the History page.

The export SHALL accept the same optional plate filter (with the same normalization/matching behavior) used by the History page's list endpoint, and optional `from`/`to` date-range parameters.

#### Scenario: Export without any filter
- **WHEN** the export is requested with no plate filter and no date range
- **THEN** the CSV includes every session on record

#### Scenario: Export filtered by plate
- **WHEN** the export is requested with a plate filter
- **THEN** the CSV includes only sessions whose plate matches the filter, using the same matching rules as the History list

### Requirement: Date-range filtering by entry time
When `from` and/or `to` are provided, the export SHALL include a session if and only if its entry time falls within `[from, to]` (inclusive), regardless of when or whether it exited. Both `from` and `to` are independently optional. If both are provided and `from` is after `to`, the request SHALL fail with a bad-request error.

#### Scenario: Range includes an open session that started in range
- **WHEN** a truck entered within `[from, to]` and has not yet exited
- **THEN** the truck's session is included in the export

#### Scenario: Range excludes a session that entered before the range
- **WHEN** a truck entered before `from`, even if it was still inside or exited during `[from, to]`
- **THEN** the truck's session is not included in the export

#### Scenario: Range includes a session that exits after the range ends
- **WHEN** a truck entered within `[from, to]` but exited after `to`
- **THEN** the truck's session is included in the export

#### Scenario: No range provided
- **WHEN** neither `from` nor `to` is provided
- **THEN** the export includes sessions across the entire history, with no row limit

#### Scenario: Invalid range is rejected
- **WHEN** both `from` and `to` are provided and `from` is after `to`
- **THEN** the request fails with a bad-request error and no file is returned

### Requirement: Open sessions in the export
A session with no exit time SHALL be included in the export with Status "Inside", the Left column left blank, and the Stayed column showing the elapsed duration from entry to the time the export was generated.

#### Scenario: Open session shows elapsed duration
- **WHEN** the export includes a truck that is still inside
- **THEN** its row shows Status "Inside", a blank Left value, and a Stayed value equal to the time elapsed since entry as of export generation

### Requirement: Row ordering and per-plate grouping
The export SHALL list open-session rows first (across all plates), followed by closed-session rows grouped by plate, newest-first within each plate's group.

#### Scenario: Open sessions precede closed sessions
- **WHEN** the export includes both open and closed sessions
- **THEN** all open-session rows appear before any closed-session row

#### Scenario: Closed sessions are grouped by plate
- **WHEN** the export includes closed sessions for more than one plate
- **THEN** all of one plate's closed-session rows appear together, before moving to the next plate's rows

### Requirement: Per-plate total row
For every distinct plate present in the export, the system SHALL add one TOTAL row immediately following that plate's last session row. The TOTAL row's Stayed value SHALL equal the sum of the durations of exactly the rows included in the export for that plate (using the same elapsed-to-now duration for any open row), regardless of whether the export was filtered by plate, by date range, both, or neither. A plate with only one session in the export still receives a TOTAL row.

#### Scenario: Total sums only the sessions in this export
- **WHEN** a plate has sessions both inside and outside the requested date range
- **THEN** that plate's TOTAL row sums only the durations of its sessions that fall inside the range, not its full history

#### Scenario: Total for a plate with a single session
- **WHEN** a plate has exactly one session included in the export (open or closed)
- **THEN** a TOTAL row is still added for that plate, equal to that one session's duration

#### Scenario: Total for a plate with both an open and closed sessions in range
- **WHEN** a plate has one open session and one or more closed sessions all included in the export
- **THEN** exactly one TOTAL row is added for that plate (after its closed-session rows), summing both the open session's elapsed duration and the closed sessions' durations — not two separate TOTAL rows

#### Scenario: Full, unranged export totals reflect all-time duration
- **WHEN** the export is requested with no date range for a given plate
- **THEN** that plate's TOTAL row equals the sum of all of that plate's sessions on record

### Requirement: Human-readable formatting
Entered and Left timestamps SHALL be formatted in local time matching the History page's display format. Stayed and TOTAL durations SHALL be formatted as humanized durations matching the History page's display format, not raw timestamps or numeric seconds.

#### Scenario: Timestamps match on-screen formatting
- **WHEN** a CSV row is generated for a session
- **THEN** its Entered/Left values are formatted the same way the History page displays them

#### Scenario: Durations match on-screen formatting
- **WHEN** a CSV row or TOTAL row includes a duration
- **THEN** it is formatted as a humanized duration (e.g. "1d 8h 54m"), the same way the History page displays it
</content>
