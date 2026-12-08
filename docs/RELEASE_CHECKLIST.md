# Release checklist

- [x] Local owner reported 18 unit, 9 SQL integration, 85 HTTP checks passing.
- [x] Local NuGet vulnerability scan reported no vulnerable packages.
- [x] Database-role permission test returned 1/0/0/0.
- [ ] Export the manually assembled database schema from SSMS (schema only, include indexes, triggers, constraints, permissions, sequences). Review for local paths and user/logins; do not publish user data or credentials.
- [ ] Compare the export to the included tested v3 baseline. Do not claim exact parity until compared. If definitions differ, update a fresh-install script and rerun integration tests against that script.
- [x] Published Rules.cs accepts 6/9 digits; local owner reported successful tests.
- [ ] Confirm GitHub Actions workflow succeeds.
- [ ] Configure and test the API under a separate restricted application SQL identity, not a DBA identity.
- [ ] Inspect staged files for real secrets, backups, local database files, logs and generated build output before pushing.

The package overlays documentation and test tooling on the existing local project; it does not overwrite application source files. The included baseline is not a live database export. The schema-only export does not contain role seed rows; add the three role seeds to a reproducible install script if using the export instead of the baseline.
