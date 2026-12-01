# mobile-layout

## Purpose

Responsive behavior of the app shell and pages on phones: wrapping top navigation, horizontally scrollable history table, and compact small-screen spacing.

## Requirements

### Requirement: No horizontal page overflow on phones
On viewports 360px and wider, no page SHALL require horizontal scrolling of the page body. Wide content (the history table) SHALL scroll horizontally inside its own container instead.

#### Scenario: History table on a phone
- **WHEN** the History page renders at 375px width with data
- **THEN** the page body does not scroll horizontally and the table can be scrolled sideways within its own container

### Requirement: Wrapping top navigation
The topbar SHALL wrap onto multiple lines on narrow viewports, keeping all three navigation links visible and tappable.

#### Scenario: Topbar at phone width
- **WHEN** the app renders at 375px width
- **THEN** the brand and all navigation links are visible without being clipped, wrapping onto a second line if needed

### Requirement: Compact small-screen spacing
Under 640px, content padding SHALL tighten and the three summary tiles SHALL share the available row width evenly.

#### Scenario: Dashboard tiles on a phone
- **WHEN** the Dashboard renders at 375px width
- **THEN** the total/occupied/free tiles fit side by side across the row
