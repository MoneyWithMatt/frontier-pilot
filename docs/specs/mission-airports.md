# Mission airports on a geographic map

Requested by Matt on 26 December 2026.

## Objective

Open the map where the pilot last flew and choose work by airport.

## Gameplay and acceptance

Use the Mapsui and OpenStreetMap integration shared with Tracking. On entry centre on a verified walking player, otherwise the live aircraft, otherwise the last validated aircraft observation. Label each source. Without tracking history use the career base or an available departure. Keep manual pan and zoom between telemetry samples and board refreshes. Provide recentring and a view of all filtered missions.

Mark both endpoints of available and accepted work, including patrol areas. Clicking an airport brings up its missions with an immediate route preview. The original board opens the exact selection for review. Keep missing coordinates accessible from the list. Filters must not grant access or accept a job.

## Boundaries and persistence

Reuse TrackingViewModel and FlightDesk. No new location storage, avatar persistence, airport suitability rules, proof, simulator writes or job actions. The map is for planning only. Uncached map detail needs internet. The public tile provider is limited to prototype use.

## Verification

Test live versus saved observations, shared endpoints, return routes and job identity. Exercise WPF pan, recentring, marker selection, opening a job and lack of reservation using synthetic data. Check the actual position and online map with the playtester separately.
