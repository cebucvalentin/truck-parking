# manual-spot-selection

## Purpose

Allow a truck entry to optionally target a specific spot instead of always auto-assigning the lowest-numbered free active spot, with graceful reassignment when the chosen spot is unavailable, and a visual picker on the manual entry page for choosing a spot.

## Requirements

### Requirement: Optional manual spot selection on entry
The truck-entry request SHALL accept an optional spot number. When a spot number is supplied, the system SHALL assign that exact spot to the entering truck instead of auto-selecting the lowest-numbered free active spot. When no spot number is supplied, entry SHALL behave exactly as before (auto-assign the lowest-numbered free active spot).

#### Scenario: Entry without a chosen spot behaves as before
- **WHEN** a truck entry is submitted with a plate and no spot number
- **THEN** the truck is assigned the lowest-numbered free active spot, identical to current behavior

#### Scenario: Entry with a chosen spot uses that spot
- **WHEN** a truck entry is submitted with a plate and spot number 12, and spot 12 is active and free
- **THEN** the truck is assigned spot 12, not the lowest-numbered free active spot

### Requirement: Manually chosen spot must be active and free, or the entry is reassigned
A manually chosen spot SHALL be validated at assignment time: it SHALL be an active spot and SHALL have no open session. If the chosen spot is inactive or already occupied, the system SHALL instead assign the truck the lowest-numbered free active spot (the same allocation auto-assign uses), create the session with that spot, and return a result indicating the requested spot was unavailable, the spot actually assigned, and the reason. The entry SHALL NOT be rejected solely because the chosen spot was unavailable, provided a free active spot exists.

#### Scenario: Chosen spot is inactive
- **WHEN** a truck entry is submitted choosing spot 7, and spot 7 is inactive
- **THEN** the truck is assigned the lowest-numbered free active spot instead, a session is created, and the response indicates spot 7 was unavailable and why

#### Scenario: Chosen spot is already occupied
- **WHEN** a truck entry is submitted choosing spot 12, and spot 12 currently has an open session
- **THEN** the truck is assigned the lowest-numbered free active spot instead, a session is created, and the response indicates spot 12 was unavailable and why

#### Scenario: Chosen spot lost the race to a concurrent entry
- **WHEN** two entries are submitted choosing the same free spot at nearly the same time
- **THEN** exactly one entry is assigned that spot, and the other is reassigned to a different free active spot with a session created and the response indicating the reassignment and reason

#### Scenario: Chosen spot unavailable and the lot is otherwise full
- **WHEN** a truck entry is submitted choosing a spot that is unavailable, and no other free active spot exists
- **THEN** the entry is rejected as the lot being full, consistent with auto-assign's existing lot-full behavior

### Requirement: Reassignment is surfaced consistently to every caller
Any caller of the entry endpoint — the manual entry web form or another client submitting on a truck's behalf — SHALL receive the same reassignment result shape when a chosen spot is unavailable. The system SHALL NOT reject one caller's request for the same condition that reassigns another caller's request.

#### Scenario: Same conflict, same outcome regardless of caller
- **WHEN** two different clients each submit an entry choosing the same unavailable spot, under otherwise identical lot conditions
- **THEN** both receive a reassignment result with the requested spot, assigned spot, and reason, rather than one being rejected and the other reassigned

### Requirement: Spot picker available on the manual entry page
The manual entry page SHALL provide a visual picker, based on the lot map, where the user may optionally tap a free, active spot before submitting the entry. Only free, active spots SHALL be selectable; occupied and inactive spots SHALL be inert in the picker. Submitting without a tapped spot SHALL fall back to auto-assignment.

#### Scenario: User taps a free spot before submitting
- **WHEN** the user opens the manual entry page, taps free spot 5 on the picker, enters a plate, and submits
- **THEN** the entry request includes spot 5 as the chosen spot

#### Scenario: User submits without tapping a spot
- **WHEN** the user opens the manual entry page, enters a plate, and submits without tapping any spot
- **THEN** the entry request includes no chosen spot and the truck is auto-assigned as before

#### Scenario: Occupied or inactive spots are not selectable
- **WHEN** the user attempts to tap an occupied or inactive spot on the picker
- **THEN** no spot is selected and the picker gives no indication that spot can be chosen

### Requirement: Reassignment on manual selection is surfaced to the user
When a manually chosen spot is unavailable and the entry is reassigned, the manual entry page SHALL show the user a passive, non-blocking notification naming the requested spot, the spot actually assigned, and the reason, and SHALL refresh the picker to reflect current lot state.

#### Scenario: Chosen spot taken before submit completes
- **WHEN** the user submits an entry for a spot that became occupied by another entry moments earlier
- **THEN** the submission succeeds, the user sees a notification that the requested spot was unavailable and which spot was assigned instead, and the picker updates to show the requested spot as occupied
