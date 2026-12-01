# truck-country

## Purpose

Record and display a country of origin on each parking session, required for manual/desktop entries and defaulted to unknown for camera-originated entries.

## Requirements

### Requirement: Parking session records a country of origin
A parking session SHALL store a country associated with the truck. Manual and desktop entry SHALL require the person logging the entry to provide a country. Entries that do not supply a country (e.g. camera-originated entries, which only send a plate) SHALL be recorded with a default/unknown country rather than failing.

#### Scenario: Manual entry with a country
- **WHEN** an operator logs a manual entry with plate B123XYZ and country "România"
- **THEN** the resulting session records "România" as its country

#### Scenario: Camera-originated entry without a country
- **WHEN** the camera integration posts an entry with only a plate
- **THEN** the resulting session is created successfully with a default/unknown country rather than being rejected

### Requirement: Country is visible in lot and history views
Wherever a truck's plate is shown for an active or historical session (lot state, history list, desktop UI table), its country SHALL also be shown.

#### Scenario: Country shown on the lot map/table
- **WHEN** a truck with a recorded country is currently parked
- **THEN** its country is visible alongside its plate in the views that show currently-parked trucks

#### Scenario: Country shown in history
- **WHEN** a completed session is shown in the history view
- **THEN** its recorded country is shown alongside its plate, entry time, and exit time
