# lot-map

## Purpose

Dashboard 2D schematic of the truck lot: a two-column layout presented as a landscape (rotated) schematic on screen, with a building landmark, live occupancy coloring, hover tooltips, and click-through to a truck's history.

## Requirements

### Requirement: Vertical two-column lot layout
The dashboard SHALL render the lot as an SVG schematic with active spots arranged in two logical columns: active spot numbers sorted ascending, with the first half of that sorted list stacked top-to-bottom in the left column and the remaining half stacked top-to-bottom in the right column, separated by a driving lane with a dashed center line. When the active spot count is odd, the left column SHALL hold the extra spot. Inactive (removed) spots SHALL NOT appear on the map. Gaps in numbering caused by removed spots SHALL NOT affect column placement, since placement is based on position within the sorted active list, not on the numeric value.

The map's on-screen presentation SHALL be rotated 90° from this internal column layout, so that the two columns and the lane between them render horizontally (landscape) on screen rather than vertically (portrait), while the underlying column assignment and spot ordering described above remain unchanged.

#### Scenario: Twenty active spots, contiguous numbering
- **WHEN** the lot has 20 active spots numbered 1 through 20
- **THEN** spots 1–10 are assigned to the left column and spots 11–20 to the right column, and on screen this renders as a landscape schematic with a horizontal dashed lane between the two spot groups

#### Scenario: Non-contiguous numbering after a removal
- **WHEN** the lot has 20 active spots numbered 1–6 and 8–21 (spot 7 was removed)
- **THEN** the 10 lowest-numbered active spots (1–6, 8–10, 11) are assigned to the left column, the remaining 10 (12–21) to the right column, spot 7 does not appear anywhere on the map, and the rendered result is the same landscape presentation as any other spot set

#### Scenario: Bays open toward the lane
- **WHEN** the map renders
- **THEN** each bay's boundary is painted on three sides with the lane-facing side open, and occupied bays draw the truck oriented toward the lane, consistent with the rotated presentation

### Requirement: Building landmark
The map SHALL display a static grey rectangle with a label adjacent to the right column, representing the adjacent building. The rectangle SHALL be non-interactive. The label text SHALL remain upright and legible regardless of the map's rotated presentation.

#### Scenario: Building rendered
- **WHEN** the map renders
- **THEN** a labeled grey building rectangle appears adjacent to the right spot column, does not respond to hover or click, and its label text reads upright (not rotated) on screen

### Requirement: Spot occupancy display
Each active spot SHALL be colored by occupancy (green tint free, red tint occupied), SHALL show its spot number, and SHALL show the truck's plate when occupied. Inactive spots SHALL NOT be rendered on the map. Spot number and plate text SHALL remain upright and legible regardless of the map's rotated presentation.

#### Scenario: Occupied spot
- **WHEN** a spot has a truck
- **THEN** the bay renders with the occupied tint, a truck shape, the plate text, and the spot-number badge, with all text rendered upright on screen

#### Scenario: Free spot
- **WHEN** a spot is free
- **THEN** the bay renders with the free tint and the painted spot number, upright on screen

#### Scenario: Removed spot is absent from the map
- **WHEN** a spot has been removed (made inactive)
- **THEN** no bay is rendered for that spot number, and it does not occupy a position in either column

### Requirement: Hover tooltip
Hovering a spot SHALL show a styled HTML tooltip positioned over that spot on screen, accounting for the map's rotated presentation. For an occupied spot it SHALL contain the spot number, plate, local entry time, and elapsed duration; for a free spot it SHALL indicate the spot is free. The tooltip SHALL disappear when the pointer leaves the spot. On touch-only devices (no hover capability) the tooltip SHALL be suppressed entirely; tapping an occupied spot navigates to its history as a click does.

#### Scenario: Hover occupied spot
- **WHEN** the user hovers a spot occupied by plate B123XYZ that entered at 08:00 local time
- **THEN** a tooltip appears positioned over that spot's on-screen (rotated) location, showing spot number, "B123XYZ", the entry time, and the running duration

#### Scenario: Hover ends
- **WHEN** the pointer leaves the spot
- **THEN** the tooltip is hidden

#### Scenario: Touch device
- **WHEN** the dashboard is used on a touch-only device and the user taps any spot
- **THEN** no tooltip is shown; tapping an occupied spot navigates to that truck's history and tapping a free spot does nothing

### Requirement: Click-through to truck history
In the map's default view mode, clicking an occupied spot SHALL navigate to the History page with the spot's plate as a query parameter (`/history?plate=<url-encoded plate>`). Free spots SHALL not be clickable in view mode. Occupied spots SHALL show a pointer cursor in view mode.

The map's rendering SHALL be implemented as a shared component supporting a distinct selection mode, used by the manual entry picker, in which clicking behavior differs (see the `manual-spot-selection` capability): only free, active spots are clickable, and clicking raises a spot-chosen callback instead of navigating. Introducing selection mode SHALL NOT change the Dashboard's existing view-mode behavior described above.

#### Scenario: Click occupied spot in view mode
- **WHEN** the user clicks the spot occupied by plate B123XYZ on the Dashboard
- **THEN** the app navigates to `/history?plate=B123XYZ`

#### Scenario: Click free spot in view mode
- **WHEN** the user clicks a free spot on the Dashboard
- **THEN** nothing happens

#### Scenario: Dashboard behavior unaffected by selection mode's existence
- **WHEN** the Dashboard renders the lot map
- **THEN** it uses view mode and behaves identically to before selection mode was introduced

### Requirement: Live refresh preserved
The map SHALL update on SignalR `LotChanged` notifications and via the periodic fallback refresh, identically to the previous layout.

#### Scenario: Truck enters while dashboard open
- **WHEN** a truck entry is posted to the API while the dashboard is open
- **THEN** the corresponding spot switches to occupied without a manual page reload
