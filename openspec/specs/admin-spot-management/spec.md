# admin-spot-management

## Purpose

Administrative management of the persistent parking spot registry: adding, removing, and restoring spots, and an admin panel to perform these actions safely behind a shared password.

## Requirements

### Requirement: Persistent spot registry
The system SHALL persist each parking spot as a record with a permanent, unique `Number` and an `IsActive` flag, replacing the previous virtual range-based spot computation. Spot numbers SHALL never be reused or renumbered, even after removal.

#### Scenario: Existing capacity migrated to persistent spots
- **WHEN** the system is upgraded from the previous config-only capacity model
- **THEN** one active spot record is created for each number from 1 through the previously configured total

#### Scenario: Removed number is never reassigned
- **WHEN** spot number 7 has been removed
- **THEN** no future add-spot action assigns the number 7 to a different spot

### Requirement: Add a spot
An admin action SHALL allow adding a new spot, which SHALL be assigned the next unused number (one greater than the highest number ever assigned) and created as active.

#### Scenario: Add appends the next number
- **WHEN** the highest existing spot number is 20 and an admin adds a spot
- **THEN** a new spot numbered 21 is created and active

#### Scenario: Add does not reuse a removed number
- **WHEN** spot 15 was previously removed and the highest existing spot number is 20
- **THEN** adding a spot creates spot 21, not spot 15

### Requirement: Remove a spot
An admin action SHALL allow removing an active spot by number, which SHALL soft-delete it (set `IsActive` to false) rather than deleting its record. Removing a spot that is currently occupied by a truck SHALL be rejected with a conflict error and SHALL NOT change the spot's state.

#### Scenario: Remove an empty spot
- **WHEN** an admin removes spot 5 and no truck currently occupies it
- **THEN** spot 5 becomes inactive and no longer appears in lot state or allocation

#### Scenario: Remove is blocked while occupied
- **WHEN** an admin attempts to remove spot 5 while a truck currently occupies it
- **THEN** the request fails with a conflict error and spot 5 remains active

### Requirement: Restore a removed spot
An admin action SHALL allow restoring a previously removed (inactive) spot by number, setting `IsActive` back to true.

#### Scenario: Restore an inactive spot
- **WHEN** an admin restores spot 5, which was previously removed
- **THEN** spot 5 becomes active again and is available for allocation

#### Scenario: Restore is a no-op safeguard for already-active spots
- **WHEN** an admin attempts to restore a spot that is already active
- **THEN** the spot remains active and no error-causing state change occurs

### Requirement: Spot list for administration
The system SHALL provide a way to list all spots, including inactive ones, along with each spot's active status and current occupancy.

#### Scenario: List includes inactive spots
- **WHEN** the spot list is requested
- **THEN** both active and inactive spots are included, each showing its number, active status, and whether it is currently occupied

### Requirement: Allocation and lot state use active spots only
Truck-entry spot allocation and lot-state reporting SHALL consider only active spots. Inactive spots SHALL NOT be assigned to entering trucks — whether auto-assigned or manually chosen — and SHALL NOT appear in the standard lot-state view. A manually chosen spot SHALL additionally be required to be free (no open session) at the moment of assignment, matching the eligibility already required for auto-assignment.

#### Scenario: Entry does not allocate an inactive spot
- **WHEN** a truck enters and the lowest-numbered free active spot is 3 (spot 2 being inactive)
- **THEN** the truck is assigned spot 3, not spot 2

#### Scenario: Lot full considers only active spots
- **WHEN** every active spot is occupied
- **THEN** a new truck entry is rejected as the lot being full, regardless of how many inactive spots exist

#### Scenario: Manual selection cannot target an inactive spot
- **WHEN** a truck entry manually chooses a spot that is inactive
- **THEN** the entry is rejected with a conflict error, the same as if that spot had been auto-considered

### Requirement: Admin write actions require a shared password
Requests to add, remove, or restore a spot SHALL require a shared admin password supplied on the request. Requests missing the password or supplying an incorrect one SHALL be rejected with an unauthorized error and SHALL NOT change any spot's state. Listing spots SHALL NOT require the password.

#### Scenario: Correct password allows the action
- **WHEN** an add, remove, or restore request supplies the correct configured admin password
- **THEN** the action is performed

#### Scenario: Missing or incorrect password is rejected
- **WHEN** an add, remove, or restore request supplies no password or an incorrect one
- **THEN** the request fails with an unauthorized error and no spot state changes

#### Scenario: Listing spots requires no password
- **WHEN** the spot list is requested without any password
- **THEN** the list is returned normally

### Requirement: Admin panel for spot management
The system SHALL provide an admin page where an authorized user can view all spots (active and inactive, with occupancy), add a new spot, remove an active spot, and restore an inactive spot. The page SHALL prompt for the admin password and SHALL NOT persist it beyond the current page session.

#### Scenario: Password prompt gates admin actions
- **WHEN** a user opens the admin page
- **THEN** they are prompted to enter the admin password before any add/remove/restore action can be performed

#### Scenario: Reload requires re-entering the password
- **WHEN** the admin page is reloaded
- **THEN** the user must re-enter the password again before performing admin actions

#### Scenario: Occupied spot cannot be removed from the panel
- **WHEN** the admin views a spot that currently has a truck in it
- **THEN** the remove action for that spot is unavailable or results in a clear error explaining the spot is occupied
