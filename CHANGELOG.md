# Changelog

## [1.3.0] - 2026-12-10
### Aggiunto
- Aggiunto il tasto funzione diretto **Cashmatic - Livelli cassa** nel menu plugin di SyrveFront per aprire subito la schermata Livelli Cassa in un solo tocco (disponibile anche agli operatori non `PS_ADM` in sola visualizzazione/stampa, nascondendo il tab *Connessione* e la tastiera).

## [1.2.0] - 2026-11-27
### Aggiunto
- Supporto dual-target **API V8** (`Resto.Front.Api.V8 8.7.6032`) e **API V9** (`Resto.Front.Api.V9 9.5.6059`, compatibile con SyrveFront 9.6.x) dallo stesso progetto tramite la proprietà MSBuild `-p:SyrveApiVersion=V8|V9`.
- Aggiunto `Manifest.V9.xml` (copiato come `Manifest.xml` nella cartella di output V9 `bin\Release\Resto.Front.Api.CashmaticPaymentPlugin.V9\`).
- Implementazione condizionale (`SYRVE_API_V9`) delle firme API V9 di `IChequeTaskProcessor` (`BeforeDoChequeAction`, `AfterDoChequeAction`, `BeforeDoFfd11CorrectionOnPaymentOrderAction`, `AfterDoFfd11CorrectionOnPaymentOrderAction`).
- Log della versione API (`V8` / `V9`) all'avvio del plugin.

## [1.1.0] - 2026-11-27
### Modificato
- Migrata la localizzazione ai file `.resx` standard .NET (`Resources.resx` in Inglese come fallback di default, `Resources.en-US.resx` e `Resources.it-IT.resx`) con generazione automatica dei satellite assemblies (`en-US\` e `it-IT\Resto.Front.Api.CashmaticPaymentPlugin.resources.dll`) in fase di build.

## [1.0.0] - 2026-11-27
### Aggiunto
- Riscrittura completa del plugin `CashmaticPaymentPlugin` per SyrveFront POS API V8 (`.NET Framework 4.7.2`, `Resto.Front.Api.V8 8.7.6032`, `System.Reactive 4.2.0`).
- Supporto completo a pagamenti contanti, rimborsi/storni totali e parziali, versamenti (Pay-In) e prelievi (Pay-Out).
- Schermata **Livelli Cassa** (`/api/device/AllLevels`) integrata nelle Impostazioni con card riepilogative, filtri (*Tutti / Riciclatori / Cashbox*), barre di riempimento e stampa report su stampante ricevute.
- Polling live su `/api/device/ActiveTransaction` durante i prelievi e rimborsi con aggiornamento della progress bar nativa di SyrveFront.
- Restituzione automatica dei contanti inseriti in caso di annullamento sia durante il pagamento (`CancelPayment` + attesa `idle`) sia durante il deposito (`StopDeposit` + `StartWithdrawal`).
- Parametro `Currency` configurabile nel `.dll.config` e nelle Impostazioni per formattare uniformemente tutti gli importi.
- Tastiera touch QWERTY + numerica integrata direttamente nella finestra Impostazioni per uso autonomo su PC POS touchscreen.
- Localizzazione IT/EN automatica in base alla cultura del terminale SyrveFront.

### Corretto
- Corretto l'endpoint di rinnovo token in `/user/RenewToken` con aggiornamento effettivo del Bearer token e timestamp.
- Rimossa la doppia chiamata HTTP su `/device/ActiveTransaction` a ogni ciclo di polling.
- Corretto il calcolo dell'importo nei resi parziali di ordini chiusi utilizzando `ChequeTask.CashPayment` / `CashPayments` invece del totale dell'ordine originale.
- Rilascio completo di tutte le sottoscrizioni Rx, pulsanti menu e `HttpClient` nel `Dispose()`.
- Mascheramento delle credenziali nei log e rimozione dei testi placeholder dagli scontrini.
