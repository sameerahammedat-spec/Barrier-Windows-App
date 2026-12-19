# Barrier Windows roadmap

## Phase 1 — foundation

- [x] Create independent .NET/WPF solution.
- [x] Create platform-neutral session model.
- [x] Add strict-session snapshot persistence.
- [x] Refuse replacing an active strict session.
- [x] Add boundary-aware website domain matching.
- [x] Add basic app executable selection and allowlist launcher UI.
- [x] Add unit tests and Windows CI workflow.
- [ ] Validate build on a physical Windows 11 device.

## Phase 2 — application discovery and durable state

- [ ] Discover installed applications from Start Menu shortcuts and registered uninstall entries.
- [ ] Show display names, icons, publisher and executable paths.
- [ ] Add duplicate/path canonicalization and executable identity validation.
- [x] Add app-data schema versioning and migration from the foundation JSON format.
- [ ] Protect state using restrictive ACLs and integrity checks.
- [x] Preserve unreadable and unsupported-version state for explicit recovery; do not silently discard it.
- [ ] Add crash/restart recovery and state-corruption diagnostics.
- [x] Add live countdown/status refresh and completed-session UX with persisted completion state.

## Phase 3 — controlled browser

- [ ] Add Microsoft Edge WebView2.
- [ ] Enforce navigation allowlist on every top-level navigation and redirect.
- [ ] Handle popups, external protocols, downloads and authentication redirects.
- [ ] Add tests for host spoofing, IDN, IP literals and subdomain boundaries.
- [ ] Document third-party resource and CDN behaviour.

## Phase 4 — Windows application enforcement

- [x] Add read-only AppLocker readiness diagnostics (Windows version, current account elevation, AppIDSvc query and effective-policy query).\n- [ ] Validate diagnostics on a physical Windows 11 Pro device.\n- [ ] Evaluate Windows edition and management requirements.
- [ ] Prototype supported application-control policy integration.
- [ ] Define administrator consent and rollback.
- [ ] Ensure critical Windows and recovery applications remain accessible.
- [ ] Test app launch paths, alternate shells and process recreation.
- [ ] Do not claim enforcement on unsupported editions.

## Phase 5 — browser and network enforcement

- [ ] Prevent unrestricted alternate-browser access using supported application control.
- [ ] Evaluate managed Chrome/Edge policies and Windows network filtering.
- [ ] Prevent bypass through alternate protocols, direct IPs and external handlers where supported.
- [ ] Keep approved Barrier browser connectivity functional.
- [ ] Add policy health checks and clear failure states.

## Phase 6 — strict-session reliability and recovery

- [ ] Evaluate service architecture and authenticated IPC.
- [ ] Persist and recover active sessions after reboot and crash.
- [ ] Add tamper and policy health diagnostics.
- [ ] Define safe handling when policy application fails.
- [ ] Test sign-out/restart behaviour on each supported Windows edition.
- [ ] Preserve emergency recovery and Windows security controls.

## Phase 7 — release readiness

- [ ] Complete security/bypass test matrix.
- [ ] Add installer, upgrade and uninstall tests.
- [ ] Code-sign binaries and installer.
- [ ] Add privacy policy and diagnostics controls.
- [ ] Test clean install and upgrade on Windows 10/11 editions supported.
- [ ] Publish accurate feature and edition compatibility matrix.

## Current release statement

The current branch is still a development foundation. It is not a strict-lockdown product and must not be marketed as preventing Windows account sign-out, application termination, uninstall or alternate-browser use. Session JSON schema versioning is not a substitute for ACLs, cryptographic integrity protection or OS-level enforcement.
