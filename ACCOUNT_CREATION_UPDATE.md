# Account creation and current payments update
- Three account creation cards with selected buyer and property previews, including recorded remaining area (informational only).
- Incomplete configured property capacities return validation errors; legacy fields are merged from validated input; null down payments are guarded in the schedule builder. The actual reported runtime exception is not available, so these are defensive fixes, not a confirmed diagnosis.
- New manual entries are regular collections for existing authorized payment-recording roles. Existing historical/opening entries and their reporting classification are preserved. Corrections retain original classification for financial integrity.
- Immediate application-side overbalance validation for manual and corrected payments; authoritative ledger rechecks under transaction lock. No native validation bubbles.
- No migration required. PHP and JavaScript syntax checks only; Laravel tests require dependencies and SQLite PHP extension. Added feature coverage for second plot, incomplete capacity, and overpayment/current entries.
