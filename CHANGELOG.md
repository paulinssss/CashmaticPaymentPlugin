# Changelog

## [1.4.2] - 2026-12-10
### Changed
- Removed upper limit/clamping when editing alert thresholds (both via `+` button and manual numeric input), allowing any value >= 0.

## [1.4.1] - 2026-12-10
### Added
- Direct manual numeric input (via physical keyboard or built-in touch keyboard) in the **Alert Threshold** column of the *Cash Levels* tab, alongside `-` / `+` buttons.

### Fixed
- Fixed opening the window from the **Cashmatic - Cash levels** menu button (moved initial tab selection from constructor to `Window_Loaded` so `SelectionChanged` does not fire before the WPF Dispatcher starts).

## [1.4.0] - 2026-12-10
### Added
- Added **low-level banknote and coin alerts** with native SyrveFront popup (`ShowOkPopup`) after every cash-dispensing operation (Payment, Pay-Out, Refund) when one or more recycler denominations drop below their configured threshold (`level < threshold`).
- Added touch-friendly per-denomination threshold configuration directly in the **Cash Levels** tab (`PS_ADM` only): *Low level alerts* toggle, `-` / `+` buttons per recycler denomination, *Import float levels* (`floatLevel`), and *Save thresholds*.
- Persisted `LowLevelAlertsEnabled` and `LowLevelThresholds` in `.dll.config`.

## [1.3.0] - 2026-12-10
### Added
- Added direct **Cashmatic - Cash levels** function button to SyrveFront's plugins menu for 1-tap access (also available to non-`PS_ADM` users in view/print-only mode, hiding the *Connection* tab and keyboard).

## [1.2.0] - 2026-11-27
### Added
- Dual-target support for **API V8** (`Resto.Front.Api.V8 8.7.6032`) and **API V9** (`Resto.Front.Api.V9 9.5.6059`, compatible with SyrveFront 9.6.x) from the same project via `-p:SyrveApiVersion=V8|V9`.
- Added `Manifest.V9.xml` (copied as `Manifest.xml` in `bin\Release\Resto.Front.Api.CashmaticPaymentPlugin.V9\`).
- Conditional (`SYRVE_API_V9`) implementation of V9 `IChequeTaskProcessor` signatures (`BeforeDoChequeAction`, `AfterDoChequeAction`, `BeforeDoFfd11CorrectionOnPaymentOrderAction`, `AfterDoFfd11CorrectionOnPaymentOrderAction`).
- Logged API version (`V8` / `V9`) on plugin startup.

## [1.1.0] - 2026-11-27
### Changed
- Migrated localization to standard .NET `.resx` files (`Resources.resx` English fallback, `Resources.en-US.resx`, `Resources.it-IT.resx`) with automatic satellite assembly generation (`en-US\` and `it-IT\Resto.Front.Api.CashmaticPaymentPlugin.resources.dll`).

## [1.0.0] - 2026-11-27
### Added
- Complete rewrite of `CashmaticPaymentPlugin` for SyrveFront POS API V8 (`.NET Framework 4.7.2`, `Resto.Front.Api.V8 8.7.6032`, `System.Reactive 4.2.0`).
- Full support for cash payments, full and partial refunds, deposits (Pay-In), and withdrawals (Pay-Out).
- **Cash Levels** screen (`/api/device/AllLevels`) integrated into Settings with summary cards, filters (*All / Recyclers / Cashbox*), fill bars, and receipt printing.
- Live polling on `/api/device/ActiveTransaction` during withdrawals and refunds with native SyrveFront progress bar updates.
- Automatic refund of inserted cash on cancellation during both payment (`CancelPayment` + `idle` wait) and deposit (`StopDeposit` + `StartWithdrawal`).
- Configurable `Currency` parameter in `.dll.config` and Settings UI.
- Built-in QWERTY + numeric touch keyboard in Settings for standalone touchscreen POS operation.
- Automatic IT/EN localization synced with SyrveFront terminal culture.

### Fixed
- Fixed token renewal endpoint to `/user/RenewToken` with proper Bearer token and timestamp update.
- Removed duplicate HTTP call on `/device/ActiveTransaction` per polling cycle.
- Fixed partial refund amount calculation on closed orders using `ChequeTask.CashPayment` / `CashPayments` instead of the full original order total.
- Proper disposal of all Rx subscriptions, menu buttons, and `HttpClient` in `Dispose()`.
- Masked credentials in logs and removed placeholder text from receipts.
