# Adopt the IAP package

Use when composing `com.hung.services.iap` into a host game. API overview: [package README](../../README.md). Package installation and a purchase UI consumer do not establish runtime composition.

## Compose the integrity service

The host composition root supplies the `PurchaseIntegrityService` constructor seams:

- `IPurchaseCatalogProvider`: logical products and platform store-ID mappings.
- `IPurchaseStoreAdapter`: the chosen platform store integration.
- `IPurchaseValidator`: a real receipt-validation backend for supported platforms.
- `IPurchaseLedger`: durable, fail-closed transaction persistence.
- `IPurchaseGrantHandler`: host-owned durable entitlement or economy grants.
- `IPurchaseDiagnostics`: optional minimal diagnostics without raw receipts or credentials.

Connect the service with `ConnectAsync`, publish it through the host's purchase boundary before shop access, and reconcile interrupted/redelivered transactions with `ReconcileAsync`. Disable purchasing on composition failure or unsupported platforms. Never replace missing receipt validation with an always-valid implementation.

## Make the grant durable before confirmation

Use stable store transaction identity as the host grant marker. Persist the marker and grant before returning success. On retry, return `AlreadyGranted` when the durable grant already exists. Do not grant again in the UI after a completed integrity result if the grant handler already owns that reward.

```mermaid
sequenceDiagram
    participant S as Integrity service
    participant L as Durable ledger
    participant V as Receipt validator
    participant G as Host grant handler
    participant Store as Store adapter
    S->>L: Persist Observed
    S->>V: Validate receipt
    V-->>S: Validation outcome
    S->>L: Persist GrantPending
    S->>G: Grant with stable transaction identity
    G-->>S: Granted or AlreadyGranted
    S->>L: Persist Granted
    S->>Store: Confirm order
    S->>L: Persist Completed
```

## Recovery and authority

Before grant, redelivery validates and retries the grant. `GrantPending` requires the host's durable marker to detect a committed grant. `Granted` retries confirmation; `Completed` must not grant again. Damaged ledger state fails closed rather than silently resetting purchase evidence.

Local validation and integrity protection are tamper evidence, not server authority. Where server authority is required, validate platform receipts server-side, uniquely record transaction identity, commit the entitlement, and confirm only after the authoritative grant. Keep server-specific composition in host documentation.

## Verify adoption

Verify normal runtime service assignment, catalog mapping, grant-handler composition and startup recovery. Test cancellation, rejection, deferred purchases, offline reconnect, restore/redelivery, repeated callbacks, ledger damage and crash windows around each durable transition. Capture current Android/iOS sandbox-player artifacts tied to package version and build. Fake consumer tests alone do not prove real store adoption.

## Lessons from the BlockPaint adoption (2026-12-16)

- **asmdef reference name is `Unity.Purchasing`** (not `UnityEngine.Purchasing`).
- **Register `PurchaseLedgerDefinition.Create(codec, protector)` on the same persistence service as the player save**, inside the host's definition registration, and load it with `PersistencePurchaseLedger.Load(service, definition)`.
- **Compose only in Play mode.** EditMode boot tests otherwise create a `StoreController`; guard `Initialize` with `Application.isPlaying` and keep `Build(ledgerFactory, grant)` separately testable (a throwing factory must yield `UnsupportedPurchaseIntegrityService`).
- **Permanent products:** the grant handler answers `AlreadyGranted` whenever the entitlement is already owned, including restores that arrive with a new transaction id.
- **Fetch products before `ReconcileAsync`** and capture `localizedPrice` / `isoCurrencyCode` from `OnProductsFetched` for `iap_success`.
- **Pending and Deferred are not failures** for UI and analytics.
- **A purchase button must re-check availability after boot**: the store connects asynchronously, so a button hidden on first open stays hidden unless it re-checks.
- **Editor-only fake validator** inside `#if UNITY_EDITOR`; player builds use `UnityLocalPurchaseValidator` from the tangles found by reflection, so missing tangles reject purchases.
