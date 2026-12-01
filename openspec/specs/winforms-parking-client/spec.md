# winforms-parking-client

## Purpose

A native Windows Forms desktop client that operates directly against `ParkingApp.Api`, with local spot-choice reconciliation, admin actions authenticated by the server, and offline buffering with replay for entries and exits.

## Requirements

### Requirement: Native desktop client operates against ParkingApp.Api directly
The Windows Forms desktop client SHALL communicate with `ParkingApp.Api` using its actual routes, request/response DTOs, and `{data, error}` response envelope. It SHALL NOT depend on the `ParkingApp.Desktop` project or any intermediary host — that project and its `parking-desktop-client` capability are retired by this change.

#### Scenario: Client reads live lot state from ParkingApp.Api
- **WHEN** the client's periodic sync runs
- **THEN** it calls `ParkingApp.Api`'s lot/history endpoints directly and updates its local grid and map from the response

#### Scenario: Client submits entry/exit/relocate to ParkingApp.Api directly
- **WHEN** an operator logs an entry, exit, or (as admin) a relocation
- **THEN** the client calls `ParkingApp.Api`'s corresponding endpoint directly, with no intermediary service in between

### Requirement: Client-chosen spot is reconciled with the server's assignment
The client MAY continue to select a candidate spot locally before submitting an entry. When `ParkingApp.Api`'s response indicates the requested spot was unavailable and a different spot was assigned instead, the client SHALL correct its local display to the assigned spot and SHALL notify the operator of the requested spot, the assigned spot, and the reason, using the client's existing alert style.

#### Scenario: Locally-chosen spot is honored
- **WHEN** an operator submits an entry for a spot that is still free and active by the time `ParkingApp.Api` processes it
- **THEN** the truck is shown parked at the requested spot with no reassignment notice

#### Scenario: Locally-chosen spot was taken and gets reassigned
- **WHEN** an operator submits an entry for a spot that has since become unavailable
- **THEN** the truck is shown parked at the spot `ParkingApp.Api` actually assigned, and the operator sees a notice naming the originally requested spot, the assigned spot, and the reason

#### Scenario: Reassignment discovered during offline-buffer replay is surfaced the same way
- **WHEN** a previously-buffered entry is replayed after connectivity returns, and the requested spot is no longer available
- **THEN** the operator sees the same reassignment notice as the interactive case, whenever the replay occurs

### Requirement: Admin actions authenticate against ParkingApp.Api, not a local constant
Admin-gated actions (relocating a truck, clearing active logs) SHALL forward the password entered by the operator to `ParkingApp.Api` as the shared admin credential. The client SHALL NOT itself validate the password against a locally stored value. An authorization failure from `ParkingApp.Api` SHALL immediately return the client to its unauthenticated/logged-out state.

#### Scenario: Correct password allows an admin action
- **WHEN** an operator enters the password matching `ParkingApp.Api`'s configured admin password and performs an admin action
- **THEN** the action succeeds

#### Scenario: Incorrect password is rejected by ParkingApp.Api
- **WHEN** an operator enters an incorrect password and attempts an admin action
- **THEN** `ParkingApp.Api` rejects the request and the client returns to its logged-out state, consistent with how the web app's admin screen behaves on a rejected password

### Requirement: Offline entries and exits are buffered locally and replayed
When `ParkingApp.Api` is unreachable, an entry or exit submission SHALL be applied to the client's local view immediately and appended to a local offline buffer rather than lost. Buffered writes SHALL be replayed against `ParkingApp.Api`, using its actual entry/exit endpoints, once it becomes reachable again.

#### Scenario: Entry submitted while ParkingApp.Api is unreachable
- **WHEN** an operator logs an entry while `ParkingApp.Api` cannot be reached
- **THEN** the truck appears in the client's local view immediately and the entry is recorded in the offline buffer

#### Scenario: Buffered entries and exits replay once reachable
- **WHEN** `ParkingApp.Api` becomes reachable again with buffered writes pending
- **THEN** the client replays each buffered write against `ParkingApp.Api`'s entry/exit endpoints

### Requirement: Clearing active logs closes each active session individually
Clearing active logs SHALL be implemented as an admin-gated exit call per truck the client currently tracks as active, since `ParkingApp.Api` has no bulk-close endpoint. A failure to close one truck SHALL NOT prevent the others in the batch from being closed.

#### Scenario: Clear active logs closes every currently-active truck
- **WHEN** an admin clears active logs while multiple trucks are active
- **THEN** an individual exit request is sent for each active truck

#### Scenario: One failure in the batch does not block the rest
- **WHEN** clearing active logs and one truck's exit call fails
- **THEN** the remaining trucks' exit calls are still attempted
