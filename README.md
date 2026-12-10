# CashmaticPaymentPlugin (SyrveFront POS — API V8 / V9)

Plugin for **SyrveFront POS** (dual-target **API V8** and **API V9**) that integrates **Cashmatic** self-checkout cash recyclers over HTTPS REST API to handle cash payments, refunds, deposits (Pay-In), withdrawals (Pay-Out), cash levels monitoring, and low-level alerts.

## Requirements & Tech Stack

- **Target Framework**: `.NET Framework 4.7.2` (`net472`)
- **SyrveFront API**:
  - **V8**: `Resto.Front.Api.V8` (`8.7.6032`)
  - **V9**: `Resto.Front.Api.V9` (`9.5.6059`, compatible with SyrveFront 9.6.x)
- **Reactive Extensions**: `System.Reactive` (`4.2.0`)
- **JSON**: `Newtonsoft.Json` (`13.0.3`)
- **UI**: WPF (`UseWPF = true`)
- **LicenseModuleId**: `21074201`
- **Localization**: `.resx` resources (`Resources.resx` English fallback, `Resources.en-US.resx`, `Resources.it-IT.resx`) with satellite assemblies automatically synchronized with SyrveFront terminal culture.

---

## Features

### 1. POS Integration (`IChequeTaskProcessor`)
- **Cash Payments (`BeforeDoCheckAction` / `BeforeDoChequeAction`)**:
  - Intercepts `Cash` payments (`PaymentStatus.Processed`) on non-prepayment orders.
  - Opens the touch-friendly WPF window **Cashmatic - Cash Payment** showing live total, inserted, remaining, dispensed, not dispensed amounts, and a progress bar.
  - Supports cancellation (`CancelPayment`, automatically disabled once the target amount is reached) with polling until full cash return (`idle`), and prints a receipt if partial/un-dispensed change remains.
- **Full & Partial Refunds (`BeforeDoCheckAction` / `BeforeDoChequeAction` with `IsRefund = true`)**:
  - Reads the actual cash refund amount from `ChequeTask.CashPayment` / `CashPayments`, properly supporting **partial product refunds** (`IsProductRefund = true`) without falling back to the original closed order total.
  - Starts withdrawal (`StartWithdrawal`) with live polling on `ActiveTransaction` and updates SyrveFront's native progress bar.
  - Handles zero-dispense failures (blocks refund) and partial dispenses (popup + receipt for manual handover).
- **Deposits / Pay-In (`BeforePayIn`)**:
  - Opens **Cashmatic - Cash Deposit (Pay-In)**, starts `StartDeposit`, monitors inserted cash, and closes via `StopDeposit` when the target is reached or when **Finish deposit** is pressed.
  - On **Cancel**, stops the deposit and automatically refunds any already-inserted cash via `StartWithdrawal`.
- **Withdrawals / Pay-Out (`BeforePayOut`)**:
  - Pre-checks `/api/device/AllLevels` for available `recycle` denominations.
  - If the requested amount exceeds available recycler cash, prompts the operator to confirm a partial withdrawal.
  - Starts `StartWithdrawal` and polls `/api/device/ActiveTransaction` (updating SyrveFront's native progress bar with no extra windows) until `idle`, then reads `/api/device/LastTransaction`.
  - Updates `sumToPayOut = Dispensed` to keep SyrveFront accounting accurate; cancels the operation if `Dispensed == 0`.
- **Low-Level Recycler Alerts**:
  - When enabled, checks `/api/device/AllLevels` after every cash-dispensing operation (Payment, Pay-Out, Refund) and shows a native SyrveFront `ShowOkPopup` listing any recycler denominations below their configured minimum threshold (`level < threshold`).

### 2. SyrveFront Plugins Menu
- **Users with `PS_ADM` permission**:
  - *Cashmatic - Cash levels* (1-tap direct access to the Cash Levels screen)
  - *Cashmatic - Check connection*
  - *Cashmatic - Settings*
  - *Cashmatic - Reboot device*
  - *Cashmatic - Power off device*
  - *Cashmatic - Deactivate plugin* / *Activate plugin*
- **Users without `PS_ADM` permission** (when plugin is active):
  - *Cashmatic - Cash levels* (view/print only; Connection tab and threshold editing hidden)
  - *Cashmatic - Check connection*

### 3. Settings & Cash Levels Window
`CashmaticSettingsWindow` features two tabs and a **built-in QWERTY + numeric touch keyboard** (toggled via the *Keyboard* button, designed for touchscreen POS terminals without a physical keyboard):
- **Connection**: edit and save IP, Port, Username, Password, startup wait (sec), **Currency** (`Currency`, default `€`), live API endpoint preview, and connection status badge to `.dll.config`.
- **Cash Levels** (`/api/device/AllLevels`):
  - Summary KPI cards: **Total cash**, **Recyclers (Change)**, and **Cashbox**.
  - Quick filters (*All*, *Recyclers*, *Cashbox*).
  - Detailed table per denomination (Denomination, Type, Routing, Qty, Float, Max, fill progress bar with status colors, Total).
  - **Low-Level Alerts Configuration (`PS_ADM` only)**: *Low level alerts* toggle, *Alert Threshold* column with touch `-` / `+` buttons and direct manual numeric input (physical or built-in touch keyboard) for each recycler denomination, *Import float levels* (`floatLevel`), and *Save thresholds*.
  - **Refresh** and **Print levels** buttons (prints the levels report directly to SyrveFront's receipt printer).

---

## Project Structure

```text
CashmaticPaymentPlugin/
├── Api/
│   ├── CashmaticApiClient.cs         # HTTPS client, Bearer auth, /user/RenewToken
│   └── Models/
│       ├── ApiResponse.cs
│       ├── CurrencyLevel.cs
│       └── TransactionState.cs
├── Configuration/
│   └── CashmaticConfig.cs            # Reads/writes Resto.Front.Api.CashmaticPaymentPlugin.dll.config
├── Helpers/
│   ├── LowLevelAlertService.cs       # Fail-safe post-operation low-level alert check
│   ├── MenuButtonsManager.cs         # SyrveFront plugins menu buttons + Dispose
│   ├── PrintHelper.cs                # Operation receipts and cash levels report printing
│   ├── TransactionSession.cs         # Per-transaction state
│   └── UiWindowRunner.cs             # Runs WPF dialogs on STA threads
├── Localization/
│   ├── Resources.resx                # English fallback
│   ├── Resources.en-US.resx          # English (en-US)
│   ├── Resources.it-IT.resx          # Italian (it-IT)
│   └── Strings.cs                    # Typed ResourceManager facade
├── Windows/
│   ├── CashmaticPaymentWindow.xaml(.cs)
│   ├── CashmaticDepositWindow.xaml(.cs)
│   └── CashmaticSettingsWindow.xaml(.cs)
├── CashmaticPlugin.cs                # IFrontPlugin entry point ([PluginLicenseModuleId(21074201)])
├── CashmaticProcessor.cs             # IChequeTaskProcessor (V8 & V9 conditional compilation)
├── App.config
├── Manifest.xml                      # V8 manifest
├── Manifest.V9.xml                   # V9 manifest (copied as Manifest.xml for V9 builds)
└── CashmaticPaymentPlugin.csproj
```

---

## Configuration

`Resto.Front.Api.CashmaticPaymentPlugin.dll.config` in the plugin output folder stores connection and alert settings (also editable from the *Settings* UI):

```xml
<Resto.Front.Api.CashmaticPaymentPlugin.Settings>
  <setting name="IpAddress" serializeAs="String">
    <value>127.0.0.1</value>
  </setting>
  <setting name="PortNumber" serializeAs="String">
    <value>50301</value>
  </setting>
  <setting name="UserName" serializeAs="String">
    <value>cashmatic</value>
  </setting>
  <setting name="Password" serializeAs="String">
    <value>admin</value>
  </setting>
  <setting name="WaitingTimeOpenCashmatic" serializeAs="String">
    <value>2</value>
  </setting>
  <setting name="Currency" serializeAs="String">
    <value>€</value>
  </setting>
  <setting name="LowLevelAlertsEnabled" serializeAs="String">
    <value>False</value>
  </setting>
  <setting name="LowLevelThresholds" serializeAs="String">
    <value></value>
  </setting>
</Resto.Front.Api.CashmaticPaymentPlugin.Settings>
```

---

## Cashmatic API Endpoints Used

Base URL: `https://<IpAddress>:<PortNumber>/api` (`Bearer` authentication, automatic token renewal every 14 minutes).

| Endpoint | Purpose |
|---|---|
| `POST /user/Login` | Authenticate and obtain Bearer token |
| `POST /user/RenewToken` | Renew token before expiration |
| `POST /device/GetDeviceInfo` | Connection check / device status |
| `POST /device/AllLevels` | Recycler/cashbox levels (Pay-Out check, Levels screen, Low-level alerts) |
| `POST /device/ActiveTransaction` | Live polling during payment, deposit, and withdrawal |
| `POST /device/LastTransaction` | Final transaction totals |
| `POST /transaction/StartPayment` | Start cash payment |
| `POST /transaction/CancelPayment` | Cancel ongoing payment |
| `POST /transaction/CommitPayment` | Commit payment with inserted amount (exposed in client) |
| `POST /transaction/StartDeposit` | Start deposit (Pay-In) |
| `POST /transaction/StopDeposit` | Stop deposit |
| `POST /transaction/StartWithdrawal` | Start withdrawal (Pay-Out / Refunds / Deposit cancel refund) |
| `POST /utility/Reboot` | Reboot device |
| `POST /utility/Poweroff` | Power off device |
| `POST /report/GetCountability` | Simplified countability report (exposed in client) |

---

## Build & Installation in SyrveFront

1. Build in **Release** configuration for your target SyrveFront API version:
   ```powershell
   # API V8
   dotnet build .\CashmaticPaymentPlugin\CashmaticPaymentPlugin.csproj -c Release -p:SyrveApiVersion=V8

   # API V9
   dotnet build .\CashmaticPaymentPlugin\CashmaticPaymentPlugin.csproj -c Release -p:SyrveApiVersion=V9
   ```
2. Output folders ready for deployment:
   ```text
   CashmaticPaymentPlugin\bin\Release\Resto.Front.Api.CashmaticPaymentPlugin.V8\
   CashmaticPaymentPlugin\bin\Release\Resto.Front.Api.CashmaticPaymentPlugin.V9\
   ```
3. Copy the target folder into SyrveFront POS `Plugins` directory and restart SyrveFront.
