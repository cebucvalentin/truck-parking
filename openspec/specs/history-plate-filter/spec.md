# history-plate-filter

## Purpose

Deep-linkable plate filtering on the History page, so other views (e.g. the lot map) can link directly to one truck's history.

## Requirements

### Requirement: Total time summary for a single matched plate
When the History page's plate filter, after normalization (case-insensitive, spaces/dashes stripped — same normalization applied to entry/exit), exactly matches one plate that has at least one session on record, the history response SHALL include a summary of that truck's total parked time across all of its sessions, not just the sessions shown on the current page.

The summary SHALL include: the matched plate, the number of sessions, and the total duration. If the truck currently has an open session (no exit time yet), the total duration SHALL include that session's elapsed time up to the current time, consistent with how the open session's own "so far" duration is displayed elsewhere on the page.

When the filter does not exactly match a single plate (empty filter, no match, or a partial match spanning multiple distinct plates), the response SHALL omit the summary.

#### Scenario: Exact plate match with only completed stays
- **WHEN** the user filters history by a plate that has 3 completed sessions and no open session
- **THEN** the response includes a summary for that plate with session count 3 and a total duration equal to the sum of the 3 sessions' durations

#### Scenario: Exact plate match including a currently open session
- **WHEN** the user filters history by a plate that has 2 completed sessions and 1 open session (truck currently inside)
- **THEN** the response includes a summary whose total duration is the sum of the 2 completed sessions plus the open session's elapsed time as of now

#### Scenario: Filter matches multiple plates
- **WHEN** the user filters history by a partial value (e.g. "B1") that matches more than one distinct stored plate
- **THEN** the response omits the summary, and the table still lists all matching rows as before

#### Scenario: Filter matches no plate
- **WHEN** the user filters history by a value that matches no stored plate
- **THEN** the response omits the summary

#### Scenario: Empty filter
- **WHEN** the user has not entered a plate filter
- **THEN** the response omits the summary, regardless of how many distinct plates exist in the unfiltered history

#### Scenario: Case and separator insensitivity
- **WHEN** the user filters by a plate value that differs only in letter case or in spaces/dashes from a stored plate (e.g. "b-123 xyz" vs. stored "B123XYZ")
- **THEN** the response still includes the summary for that plate, matching current entry/exit normalization behavior

### Requirement: History page displays the total time summary
The History page SHALL display the plate, session count, and total duration from the response's summary when present, positioned above the results table. When the summary is absent, the page SHALL show only the table, unchanged from current behavior.

If the summarized truck currently has an open session, the displayed total duration SHALL continue to increase over time between fetches, consistent with the page's existing live-updating "so far" duration for open sessions, rather than remaining static until the next data refresh.

#### Scenario: Summary shown for a single matched plate
- **WHEN** the history response includes a summary
- **THEN** the page shows a summary line above the table with the plate, session count, and total duration

#### Scenario: No summary shown otherwise
- **WHEN** the history response omits the summary (no filter, no match, or multiple matching plates)
- **THEN** the page shows only the table, with no summary line

#### Scenario: Summary updates live for an open session
- **WHEN** the summarized truck has an open session and time passes without a new data fetch
- **THEN** the displayed total duration keeps increasing, consistent with the open session's own "so far" display

### Requirement: Plate filter from query string
The History page SHALL accept an optional `plate` query parameter. When present, the page SHALL pre-fill the plate filter input with its value and load history filtered by that plate, exactly as if the user had typed it. When absent, the page SHALL behave as before. If the query parameter's normalized value exactly matches a single stored plate, the resulting page load SHALL include the total time summary for that plate, per the summary requirements above.

#### Scenario: Deep link with plate
- **WHEN** the user navigates to `/history?plate=B123XYZ`
- **THEN** the filter input shows "B123XYZ" and the table shows only sessions for that plate

#### Scenario: No query parameter
- **WHEN** the user navigates to `/history`
- **THEN** the page loads unfiltered, unchanged from current behavior

#### Scenario: Manual filtering still works
- **WHEN** the user arrived via `/history?plate=B123XYZ` and then clears or edits the filter input
- **THEN** the table follows the input's value; the URL is not required to stay in sync

#### Scenario: Deep link to an exact plate shows the summary
- **WHEN** the user navigates to `/history?plate=B123XYZ` and that value exactly matches one stored plate (after normalization)
- **THEN** the page shows the total time summary for that plate above the table, in addition to the filtered rows
