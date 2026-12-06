// Trener Ustawki - automatyczne wysylanie kodow licencyjnych.
// Stripe (checkout.session.completed) -> przydzial kolejnego kodu -> mail przez Resend.
// Strona https://trenerustawki.pl/dziekujemy.html pobiera kod z /kod?s=<id sesji>.
// Wymaga: KV "KODY" (z kluczem "lista") oraz sekretow STRIPE_WHSEC i RESEND_KEY.

// Lista kodow jest w KV pod kluczem "lista" (kody nr 101-1000, oddzielone spacja lub nowa linia).
// Kody 1-100 zostaja do recznego rozdawania.
let KODY = null;
async function lista(env) {
  if (!KODY) KODY = ((await env.KODY.get("lista")) || "").split(/\s+/).filter(Boolean);
  return KODY;
}
const OD = "kontakt@trenerustawki.pl";
const STRONA = "https://trenerustawki.pl";

export default {
  async fetch(req, env) {
    const url = new URL(req.url);
    try {
      if (req.method === "POST" && url.pathname === "/stripe") return await webhook(req, env);
      if (req.method === "OPTIONS") return new Response(null, { headers: cors() });
      if (req.method === "GET" && url.pathname === "/kod") return await pobierzKod(url, env);
      if (url.pathname === "/") return new Response("Trener Ustawki - kody OK");
      return new Response("Not found", { status: 404 });
    } catch (e) {
      console.log("Blad: " + (e && e.stack || e));
      return new Response("Error", { status: 500 });
    }
  },
};

function cors() {
  return { "Access-Control-Allow-Origin": "*", "Access-Control-Allow-Methods": "GET, OPTIONS", "Cache-Control": "no-store" };
}

async function pobierzKod(url, env) {
  const s = url.searchParams.get("s") || "";
  if (!/^cs_(live|test)_[A-Za-z0-9]{10,}$/.test(s)) return Response.json({ blad: "zly id" }, { status: 400, headers: cors() });
  const rek = await env.KODY.get("s:" + s, "json");
  if (!rek) return Response.json({ czekaj: true }, { status: 404, headers: cors() });
  return Response.json({ kod: rek.kod, email: rek.email, wyslany: !!rek.wyslany }, { headers: cors() });
}

async function webhook(req, env) {
  const body = await req.text();
  if (!(await podpisOk(req.headers.get("Stripe-Signature") || "", body, env.STRIPE_WHSEC)))
    return new Response("Bad signature", { status: 400 });
  const ev = JSON.parse(body);
  if (ev.type !== "checkout.session.completed" && ev.type !== "checkout.session.async_payment_succeeded")
    return new Response("Ignored");
  const ses = ev.data.object;
  if (ses.payment_status !== "paid") return new Response("Not paid yet");
  const email = (ses.customer_details && ses.customer_details.email) || ses.customer_email || "";

  let rek = await env.KODY.get("s:" + ses.id, "json");
  if (!rek) {
    rek = { kod: await przydziel(env, ses.id), email, czas: new Date().toISOString(), kraj: ses.customer_details && ses.customer_details.address && ses.customer_details.address.country || "" };
    await env.KODY.put("s:" + ses.id, JSON.stringify(rek));
  }
  if (!rek.wyslany && email) {
    await wyslij(env, email, rek.kod);
    rek.wyslany = true;
    await env.KODY.put("s:" + ses.id, JSON.stringify(rek));
  }
  return new Response("OK");
}

async function przydziel(env, sid) {
  const KODY = await lista(env);
  let n = parseInt(await env.KODY.get("n") || "0", 10);
  while (n < KODY.length && (await env.KODY.get("u:" + n))) n++;
  if (n >= KODY.length) throw new Error("Skonczyly sie kody!");
  await env.KODY.put("u:" + n, sid);
  await env.KODY.put("n", String(n + 1));
  return KODY[n];
}

async function podpisOk(naglowek, body, sekret) {
  if (!sekret) return false;
  const cz = {};
  naglowek.split(",").forEach(p => { const i = p.indexOf("="); const k = p.slice(0, i); (cz[k] = cz[k] || []).push(p.slice(i + 1)); });
  const t = cz.t && cz.t[0];
  if (!t || !cz.v1) return false;
  if (Math.abs(Date.now() / 1000 - parseInt(t, 10)) > 600) return false;
  const klucz = await crypto.subtle.importKey("raw", new TextEncoder().encode(sekret), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  const sig = await crypto.subtle.sign("HMAC", klucz, new TextEncoder().encode(t + "." + body));
  const hex = [...new Uint8Array(sig)].map(b => b.toString(16).padStart(2, "0")).join("");
  return cz.v1.some(v => v.length === hex.length && rowne(v, hex));
}

function rowne(a, b) { let r = 0; for (let i = 0; i < a.length; i++) r |= a.charCodeAt(i) ^ b.charCodeAt(i); return r === 0; }

async function wyslij(env, email, kod) {
  const html = `<div style="font-family:Segoe UI,Arial,sans-serif;max-width:560px;margin:auto;color:#222">
<h2 style="color:#b8860b">Trener Ustawki – Twój kod / your code</h2>
<p>Dziękujemy za zakup pełnej wersji! Twój kod licencyjny:</p>
<p style="font-size:22px;font-weight:bold;letter-spacing:1px;background:#f6f1e1;border:1px solid #e0c96a;border-radius:8px;padding:12px 16px;text-align:center">${kod}</p>
<p><b>Jak aktywować:</b> w Trenerze kliknij ikonę przy zegarze (prawy dolny róg Windows) → „Pełna wersja / wpisz kod”, wklej kod i kliknij „Aktywuj”.</p>
<p>Nie masz jeszcze Trenera? Pobierz go ze strony <a href="${STRONA}">trenerustawki.pl</a>.</p>
<hr style="border:none;border-top:1px solid #ddd;margin:20px 0">
<p>Thank you for buying the full version! Your license code is shown above.</p>
<p><b>How to activate:</b> click the Trener tray icon (next to the Windows clock) → “Full version / enter code”, paste the code and click “Activate”.</p>
<p style="color:#777;font-size:13px">Pytania / questions: odpowiedz na tego maila / just reply to this e-mail.<br>Kod jest do Twojego użytku – nie udostępniaj go innym. / The code is for your personal use.</p>
</div>`;
  const text = `Trener Ustawki – Twój kod licencyjny / your license code:\n\n${kod}\n\nAktywacja: ikona Trenera przy zegarze → „Pełna wersja / wpisz kod”.\nActivation: Trener tray icon → “Full version / enter code”.\n\nPobierz / download: ${STRONA}\nPytania / questions: ${OD}`;
  const r = await fetch("https://api.resend.com/emails", {
    method: "POST",
    headers: { "Authorization": "Bearer " + env.RESEND_KEY, "Content-Type": "application/json" },
    body: JSON.stringify({ from: "Trener Ustawki <" + OD + ">", to: [email], reply_to: OD, subject: "Twój kod do Trenera Ustawki / Your Trener Ustawki code", html, text }),
  });
  if (!r.ok) throw new Error("Resend " + r.status + ": " + (await r.text()));
}
