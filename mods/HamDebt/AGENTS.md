# Ham Debt

- Keep the due month and cumulative payments in the player's integer dialog flags.
- Check the current player, deadline, balance and funds at confirmation, before accepting a payment.
- Never grant currency, change taxes or debit an overdue player.
- Run `pwsh mods/HamDebt/tests/Test.ps1`.
- In an isolated save, cancel a payment, make one instalment and reload the saved progress.
- Verify the paid and overdue results on separate copies.
