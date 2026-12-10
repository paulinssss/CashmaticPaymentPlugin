# CashmaticPaymentPlugin (SyrveFront POS — API V8 / V9)

Plugin per **SyrveFront POS** (API V8 e API V9) che integra le casse automatiche **Cashmatic** tramite API HTTPS REST per gestire pagamenti in contanti, rimborsi, versamenti (Pay-In), prelievi (Pay-Out) e monitoraggio livelli di cassa.

## Requisiti e Stack Tecnico

- **Target Framework**: `.NET Framework 4.7.2` (`net472`)
- **SyrveFront API**:
  - **V8**: `Resto.Front.Api.V8` (`8.7.6032`) — per SyrveFront 8.x
  - **V9**: `Resto.Front.Api.V9` (`9.5.6059`) — per SyrveFront 9.x (incluso 9.6.x)
- **Reactive Extensions**: `System.Reactive` (`4.2.0`)
- **JSON**: `Newtonsoft.Json` (`13.0.3`)
- **UI**: WPF (`.UseWPF = true`)
- **LicenseModuleId**: `21074201`
- **Localizzazione**: file `.resx` standard .NET con satellite assemblies (`en-US`, `it-IT` e fallback di default in Inglese in base alla lingua del terminale SyrveFront)

---

## Funzionalità

### 1. Integrazione Cassa (`IChequeTaskProcessor`)
- **Pagamenti in contanti (`BeforeDoCheckAction`)**:
  - Intercetta i pagamenti di tipo `Cash` (`PaymentStatus.Processed`) sugli ordini non in prepagamento.
  - Apre la finestra WPF touch-friendly **Cashmatic - Pagamento Contanti** con aggiornamento in tempo reale di totale, inserito, residuo, erogato, non erogato e barra di avanzamento.
  - Supporta l'annullamento (`CancelPayment`, disabilitato automaticamente una volta raggiunta la somma) con attesa polling della restituzione integrale del denaro inserito e stampa di ricevuta in caso di resto parziale/non erogato o residuo.
- **Rimborsi / Storni totali e parziali (`BeforeDoCheckAction` con `IsRefund = true`)**:
  - Legge l'importo contanti effettivo del documento di reso (`ChequeTask.CashPayment` / `CashPayments`), supportando correttamente anche i **resi parziali di singoli articoli** (`IsProductRefund = true`) senza mai erogare il totale dell'ordine chiuso originale.
  - Avvia l'erogazione (`StartWithdrawal`) con polling su `ActiveTransaction` e aggiornamento live della progress bar nativa di SyrveFront.
  - Gestisce erogazione nulla (blocca lo storno) ed erogazione parziale (popup + stampa ricevuta del residuo da consegnare manualmente).
- **Versamenti / Pay-In (`BeforePayIn`)**:
  - Apre la finestra WPF **Cashmatic - Versamento (Pay-In)**, avvia `StartDeposit`, monitora l'inserimento e chiude con `StopDeposit` al raggiungimento dell'importo o tramite *Termina versamento*.
  - In caso di **Annulla**, termina il deposito e restituisce automaticamente tramite `StartWithdrawal` tutto il denaro già inserito dall'operatore.
- **Prelievi / Pay-Out (`BeforePayOut`)**:
  - Interroga preventivamente `/api/device/AllLevels` sui tagli in `recycle` per verificare la disponibilità effettiva.
  - Se l'importo richiesto supera quanto erogabile, chiede conferma all'operatore per prelevare la sola somma disponibile.
  - Avvia `StartWithdrawal` ed esegue **polling su `/api/device/ActiveTransaction`** (senza finestre extra, aggiornando live la progress bar nativa di SyrveFront) fino al ritorno in `idle`, quindi legge `/api/device/LastTransaction`.
  - Aggiorna `sumToPayOut = Dispensed` per mantenere la contabilità di SyrveFront allineata ai contanti realmente erogati; se `Dispensed == 0` annulla l'operazione.

### 2. Menu Plugin in SyrveFront
- **Utenti con permesso `PS_ADM`**:
  - *Cashmatic - Livelli cassa* (accesso diretto in 1 tocco alla schermata Livelli Cassa)
  - *Cashmatic - Verifica connessione*
  - *Cashmatic - Impostazioni*
  - *Cashmatic - Riavvia dispositivo*
  - *Cashmatic - Spegni dispositivo*
  - *Cashmatic - Disattiva plugin* / *Attiva plugin*
- **Utenti senza permesso `PS_ADM`** (quando il plugin è attivo):
  - *Cashmatic - Livelli cassa* (sola visualizzazione/stampa livelli, senza accesso al tab Connessione)
  - *Cashmatic - Verifica connessione*

### 3. Finestra Impostazioni e Schermata Livelli Cassa
La finestra **Impostazioni** (`CashmaticSettingsWindow`) è organizzata in due tab e include una **tastiera touch QWERTY + numerica integrata** (attivabile dal pulsante *Tastiera*, progettata per PC POS touchscreen senza tastiera fisica):
- **Connessione**: modifica e salvataggio su `.dll.config` di IP, Porta, Utente, Password, tempo di attesa apertura (sec), **Valuta** (`Currency`, default `€`), anteprima endpoint API e badge stato connessione.
- **Livelli Cassa** (`/api/device/AllLevels`):
  - Card riepilogative: **Totale in cassa**, **Riciclatori (Resto)** e **Cashbox**.
  - Filtri rapidi (*Tutti*, *Riciclatori*, *Cashbox*).
  - Tabella dettagliata per ogni taglio (Taglio, Tipo, Posizione, Pezzi, Fondo cassa, Max, barra visiva di riempimento con colori di stato, Totale €).
  - **Configurazione Alert Livelli Bassi (solo `PS_ADM`)**: toggle *Alert livelli bassi*, colonna *Soglia Alert* con pulsanti touch `-` / `+` per ogni taglio riciclatore, pulsante *Importa fondo cassa* (`floatLevel`) e *Salva soglie*. Quando abilitato, al termine di ogni operazione che eroga contanti (Pagamento, Prelievo/Pay-Out, Rimborso) il plugin mostra un popup nativo SyrveFront con l'elenco dei tagli sotto soglia (`level < threshold`).
  - Pulsanti **Aggiorna** e **Stampa livelli** (stampa il report direttamente sulla stampante ricevute di SyrveFront).

---

## Struttura del Progetto

```text
CashmaticPaymentPlugin/
├── Api/
│   ├── CashmaticApiClient.cs         # Client HTTPS, auth Bearer, rinnovo /user/RenewToken
│   └── Models/
│       ├── ApiResponse.cs
│       ├── CurrencyLevel.cs
│       └── TransactionState.cs
├── Configuration/
│   └── CashmaticConfig.cs            # Lettura/scrittura Resto.Front.Api.CashmaticPaymentPlugin.dll.config
├── Helpers/
│   ├── MenuButtonsManager.cs         # Gestione pulsanti menu SyrveFront + Dispose
│   ├── PrintHelper.cs                # Stampa ricevute operazioni e report livelli
│   ├── TransactionSession.cs         # Stato per singola transazione
│   └── UiWindowRunner.cs             # Esecuzione finestre WPF su thread STA
├── Localization/
│   ├── Resources.resx                # Risorse di default (Inglese)
│   ├── Resources.en-US.resx          # Satellite assembly en-US
│   ├── Resources.it-IT.resx          # Satellite assembly it-IT
│   └── Strings.cs                    # Facade ResourceManager IT / EN
├── Windows/
│   ├── CashmaticPaymentWindow.xaml(.cs)
│   ├── CashmaticDepositWindow.xaml(.cs)
│   └── CashmaticSettingsWindow.xaml(.cs)
├── CashmaticPlugin.cs                # Entry point IFrontPlugin ([PluginLicenseModuleId(21074201)])
├── CashmaticProcessor.cs             # Implementazione IChequeTaskProcessor
├── App.config
├── Manifest.xml
└── CashmaticPaymentPlugin.csproj
```

---

## Configurazione

Il file `Resto.Front.Api.CashmaticPaymentPlugin.dll.config` nella cartella del plugin contiene i parametri di connessione (modificabili anche dalla UI *Impostazioni*):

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

## Endpoint API Cashmatic utilizzati

Base URL: `https://<IpAddress>:<PortNumber>/api` (autenticazione `Bearer`, rinnovo automatico del token ogni 14 minuti).

| Endpoint | Utilizzo |
|---|---|
| `POST /user/Login` | Autenticazione e generazione Bearer token |
| `POST /user/RenewToken` | Rinnovo automatico del token prima della scadenza |
| `POST /device/GetDeviceInfo` | Verifica connessione / stato dispositivo |
| `POST /device/AllLevels` | Livelli riciclatori/cashbox (controllo Pay-Out e schermata Livelli) |
| `POST /device/ActiveTransaction` | Polling stato operazione in corso (pagamenti, depositi, prelievi) |
| `POST /device/LastTransaction` | Totali definitivi a fine operazione |
| `POST /transaction/StartPayment` | Avvio pagamento contanti |
| `POST /transaction/CancelPayment` | Annullamento pagamento in corso |
| `POST /transaction/CommitPayment` | Chiusura pagamento con importo inserito (esposto nel client) |
| `POST /transaction/StartDeposit` | Avvio versamento (Pay-In) |
| `POST /transaction/StopDeposit` | Chiusura versamento |
| `POST /transaction/StartWithdrawal` | Avvio prelievo (Pay-Out / Rimborsi) |
| `POST /utility/Reboot` | Riavvio dispositivo |
| `POST /utility/Poweroff` | Spegnimento dispositivo |
| `POST /report/GetCountability` | Contabilità semplificata (esposto nel client) |

---

## Compilazione e Installazione in SyrveFront

1. Compila in configurazione **Release** per la versione API desiderata (default `V8`):
   ```powershell
   # Build API V8 (SyrveFront 8.x)
   dotnet build .\CashmaticPaymentPlugin\CashmaticPaymentPlugin.csproj -c Release -p:SyrveApiVersion=V8

   # Build API V9 (SyrveFront 9.x / 9.6.x)
   dotnet build .\CashmaticPaymentPlugin\CashmaticPaymentPlugin.csproj -c Release -p:SyrveApiVersion=V9
   ```
2. Le cartelle pronte per il deploy vengono generate separatamente in:
   ```text
   CashmaticPaymentPlugin\bin\Release\Resto.Front.Api.CashmaticPaymentPlugin.V8\
   CashmaticPaymentPlugin\bin\Release\Resto.Front.Api.CashmaticPaymentPlugin.V9\
   ```
3. Copia la cartella corrispondente (`...V8` per SyrveFront 8.x oppure `...V9` per SyrveFront 9.x) nella directory `Plugins` di SyrveFront POS e riavvia SyrveFront.
