# Risk register

| Risk | Effect | Handling | Remaining |
|---|---|---|---|
| Damaged database | Lost progress | Integrity check at start, backup file, automatic restore, tested | Progress since the last backup is lost |
| App closed during a run | Lost coins | The run is stored on pause and when the app goes to the background | A forced stop while running loses that run |
| Device clock changed | Free daily rewards | Dates may only move forward, tested | Moving the clock forward still works, because the game is offline |
| Edited save | Cheated currency | Constraints and ledger | An offline game cannot prevent this on a rooted phone |
| Slow phones | Low frame rate | Three quality tiers | Only one phone was measured |
| Release key lost | No more updates | Keystore is ignored by git; see release guide | Owner must keep a backup |
| Public repository | Anyone can read the source and art | No secrets in the repository | Owner decides whether to make it private |
| Name "Coral Rush" | Trademark conflict | None | Owner should search the store and trademark registers before release |
