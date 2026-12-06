# Automatyczne wysylanie kodow

`kody-worker.js` dziala jako Cloudflare Worker `kody` (https://kody.trenerustawki.workers.dev).

- Stripe (webhook `checkout.session.completed`) -> `/stripe` -> przydzial kolejnego kodu -> mail przez Resend z kontakt@trenerustawki.pl.
- Strona `docs/dziekujemy.html` pobiera kod z `/kod?s=<id sesji Stripe>`.
- Lista kodow (nr 101-1000) jest w KV `trener-kody` pod kluczem `lista` - NIE w tym repozytorium.
- Sekrety Workera: `STRIPE_WHSEC`, `RESEND_KEY`.
- Kody 1-100 sa do recznego rozdawania.
