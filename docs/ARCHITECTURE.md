# Barrier Windows architecture

## Product boundary

Barrier Windows is a separate Windows product. Android source is a reference for product behaviour and pure business rules; Android framework code is not portable to Windows.

## Reused product concepts from Android Barrier

The Android project was inspected at `sameerahammedat-spec/Barrier`, branch `fix/enforcement-diagnostics-and-session-setup`.

Concepts carried forward:
- Session has explicit strict/locked semantics and immutable allowlists during an active strict session (`data/model/Session.kt`).
- Session duration is bounded, with a seven-day maximum (`data/model/SessionDurationPolicy.kt`).
- App allowlist-only policy is separate from website filtering (`data/model/SessionAppRuleEvaluator.kt`).
- Website matching uses exact host or true subdomain boundaries, never suffix lookalikes (`filter/WebsiteDomainMatcher.kt`).

Android-specific Room entities, AccessibilityService, UsageStats and Android workers are not copied because they cannot enforce policy on Windows.

## Windows solution

- `Barrier.Windows`: WPF desktop UI and Windows-specific integration.
- `Barrier.Windows.Core`: platform-neutral session model, domain matching and session persistence rules.
- `Barrier.Windows.Core.Tests`: tests for the platform-neutral rules.

## Current session lifecycle

1. User selects executable paths and website domains.
2. UI asks for confirmation.
3. `SessionCoordinator` validates duration and allowlists.
4. Session snapshot is written to a temporary file and atomically moved into place.
5. While the session is active, the current UI disables configuration editing and refuses to replace the active session.
6. At expiry, a completion state can be persisted.

Current state file:
`%LOCALAPPDATA%\RushGames\BarrierWindows\active-session.json`

This JSON persistence is a development foundation, not tamper-proof storage. It does not prevent a local administrator or another process with the user's permissions from editing the file. Later work must add Windows ACLs, integrity protection, service-owned state and recovery tests.

## Enforcement boundary

The current build does **not** provide Windows-wide process control, account lock-down, uninstall prevention, network filtering, Chrome/Edge shutdown or a protected kiosk shell.

A WPF window cannot securely enforce those requirements. Future work must evaluate Windows Assigned Access / Shell Launcher, AppLocker or Windows Defender Application Control, managed browser policy, Windows Filtering Platform / firewall policy, and a service with carefully scoped permissions. Availability depends on Windows edition, device management and administrator privileges.

Barrier must not interfere with Ctrl+Alt+Del, UAC, Windows recovery, emergency access, security software or normal uninstall/recovery paths without a supported and user-consented managed-device configuration.

## Browser strategy

The planned controlled browser is Microsoft Edge WebView2. It will need:
- NavigationStarting validation against the session domain allowlist.
- New-window and external-protocol handling.
- Download policy.
- Redirect and popup tests.
- Explicit policy for third-party resources, authentication providers and CDNs.

A WebView2 allowlist alone does not block other installed browsers. OS-level application control is a separate requirement.

## Data and security

- No credentials or server secrets are stored in this repository.
- Session configuration is local-only in this phase.
- The UI is not treated as a security boundary.
- Recovery must remain possible after crashes or corrupt state.
- Strong enforcement must be explicit and documented, never hidden.


## AppLocker readiness diagnostics (read-only milestone)

The WPF application includes an explicit diagnostic action that queries the Application Identity service and the effective AppLocker policy. It also identifies whether the current process is running as a local administrator.

The diagnostic performs queries only. It does not start/stop services, create accounts, write registry values, install a service, or change AppLocker policy.

A current local-administrator account is not treated as a suitable target for a secure allowlist session. AppLocker default rule templates commonly grant Administrators broad executable access, and a local administrator can alter local policy. Barrier must not claim that this configuration blocks the account owner. A dedicated standard account or an appropriately managed device is required for a meaningful enforcement design.

The diagnostic output is informational and is not proof of effective or tamper-resistant enforcement. Physical-device validation and a policy design/rollback review are still required before any enforcement code is introduced.
