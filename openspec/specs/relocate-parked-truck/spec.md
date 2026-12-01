# relocate-parked-truck

## Purpose

Allow an admin to move an already-parked truck's open session to a different spot without closing or recreating the session, reachable from every client.

## Requirements

### Requirement: Relocate an already-parked truck to a different spot
The system SHALL allow moving an already-parked truck's open session from its current spot to a different spot, without closing or recreating the session. This action SHALL require the shared admin password, consistent with other admin-gated spot actions.

#### Scenario: Successful relocation
- **WHEN** an admin relocates the truck at spot 3 to spot 8, and spot 8 is active and free
- **THEN** the truck's open session now shows spot 8, spot 3 becomes free, and the truck's entry time and plate are unchanged

#### Scenario: Relocation without the admin password is rejected
- **WHEN** a relocation request is submitted without the correct admin password
- **THEN** the request is rejected and no session is changed

### Requirement: Relocation validates source and destination spots
A relocation request SHALL be rejected, with no session changed, if the source spot has no open session, or if the destination spot is inactive or already occupied.

#### Scenario: Source spot has no active truck
- **WHEN** a relocation is requested from spot 5, and spot 5 has no open session
- **THEN** the request fails and no session is changed

#### Scenario: Destination spot is already occupied
- **WHEN** a relocation is requested to spot 8, and spot 8 currently has an open session
- **THEN** the request fails and no session is changed

#### Scenario: Destination spot is inactive
- **WHEN** a relocation is requested to spot 8, and spot 8 is inactive
- **THEN** the request fails and no session is changed

### Requirement: Relocation is available from every client
Relocating a parked truck SHALL be reachable through both `ParkingApp.Web` and the desktop client, using the same `ParkingApp.Api` endpoint and validation, so the capability is not exclusive to one client.

#### Scenario: Relocation performed from the web app
- **WHEN** an admin relocates a truck using `ParkingApp.Web`'s admin screen
- **THEN** the change is visible identically through the desktop client's mirror once it next refreshes

#### Scenario: Relocation performed from the desktop client
- **WHEN** an admin relocates a truck using the desktop client while `ParkingApp.Api` is reachable
- **THEN** the change is visible identically through `ParkingApp.Web`
