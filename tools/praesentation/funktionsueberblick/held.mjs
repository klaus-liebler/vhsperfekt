// Startbild (Held) fürs README: drei echte Ausschnitte der Oberfläche – Anmelden, Nachrücken, Nachweisen – auf einer Bühne.
// Aufruf aus readme-bilder.mjs (Schritt „held“); braucht die Instanz mit Demodaten. Für die Bühne werden in den Karten nur
// Zeilen ausgeblendet (lange Listen gekürzt), nichts hinzugefügt oder verändert.
import { warte } from './cdp.mjs';
import { writeFileSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const BREITE = 1100, SKALA = 2;

// Hilfsfunktionen im Browser: Karte nach Überschrift, Zeilen einer Liste bis auf passende ausblenden
const HELFER = `window.__karte = (t) => [...document.querySelectorAll('main h2')].find(h => h.textContent.trim().startsWith(t))?.closest('section, .vhs-card');
window.__nurZeilen = (karte, muster, behalten) => {
  const treffer = [...karte.querySelectorAll('a, b, strong, td, span')].filter(e => muster.test(e.textContent.trim()) && e.children.length === 0);
  if (treffer.length < 2) return;
  let gemeinsam = treffer[0].parentElement; while (!treffer.every(t => gemeinsam.contains(t))) gemeinsam = gemeinsam.parentElement;
  [...gemeinsam.children].forEach(z => { if (treffer.some(t => z.contains(t)) && !behalten.some(b => z.textContent.includes(b))) z.style.display = 'none'; });
};`;

async function ausschnitt(b, ausdruck, datei, rand = 0) {
  const log = (m) => process.env.HELD_LOG && console.log(datei, m);
  await b.cdp('Emulation.setDeviceMetricsOverride', { width: BREITE, height: 900, deviceScaleFactor: SKALA, mobile: false });
  await warte(700);
  await b.js(HELFER); log('helfer');
  await b.js(`(${ausdruck}) && 0`); log('ausdruck');
  const hoehe = await b.js('document.documentElement.scrollHeight');
  await b.cdp('Emulation.setDeviceMetricsOverride', { width: BREITE, height: hoehe, deviceScaleFactor: SKALA, mobile: false });
  await warte(600);
  const r = await b.js(`(()=>{const es=[].concat(${ausdruck}).filter(Boolean); if(!es.length) return null; const rs=es.map(e=>e.getBoundingClientRect());
    const x=Math.min(...rs.map(r=>r.left)), y=Math.min(...rs.map(r=>r.top)), x2=Math.max(...rs.map(r=>r.right)), y2=Math.max(...rs.map(r=>r.bottom));
    return {x:x-${rand}, y:y-${rand}, width:x2-x+2*${rand}, height:y2-y+2*${rand}}})()`);
  log(JSON.stringify(r)); if (!r) throw new Error('Ausschnitt nicht gefunden: ' + datei);
  const s = await b.cdp('Page.captureScreenshot', { format: 'png', clip: { ...r, scale: 1 } });
  writeFileSync(datei, Buffer.from(s.result.data, 'base64'));
  await b.groesse(1440, 900);
}

export async function held(b) {
  const ordner = join(tmpdir(), 'vhs-held'); mkdirSync(ordner, { recursive: true });
  const zu = async (pfad, text, start = 'personen/0') => {
    await b.geh(pfad, 3000);
    const h = await b.js(`Array.from(document.querySelectorAll('a')).filter(a=>a.textContent.includes(${JSON.stringify(text)})).map(a=>a.getAttribute('href')||'').filter(h=>h.includes(${JSON.stringify(start)}))[0]`);
    await b.geh(h.replace(/\?.*/, ''), 3500);
    return h.split('?')[0].split('/').pop();
  };

  // 1 Anmelden: Kursauswahl am Tresen, der volle Yoga-Kurs bietet die Warteliste an
  const pid = await zu('personen?q=James%20Blassneck', 'James Blassneck');
  await b.geh('anmeldung?person=' + pid, 3500);
  await ausschnitt(b, `[...document.querySelectorAll('main button.vhs-option')].filter(e=>/^26H-(703|801|802) /.test(e.textContent.trim()))`, join(ordner, '1.png'), 4);

  // 2 Nachrücken: voller Kurs mit Nachrückangebot und Warteliste (Liste auf die letzten Zeilen gekürzt)
  await zu('kurse?q=26H-702', 'Progressive', 'kurse/0');
  await ausschnitt(b, `(()=>{const k=__karte('Teilnehmende'); const z=[...k.querySelectorAll('tbody tr')]; z.slice(0, -4).forEach(r=>r.style.display='none'); return k})()`, join(ordner, '2.png'));

  // 3 Nachweisen: Bescheinigung am Kurs und im Dokumentarchiv mit Prüfsumme
  await zu('personen?q=Olena%20Kovalenko', 'Olena Kovalenko');
  await ausschnitt(b, `(()=>{const k=__karte('Kurse und Anmeldungen'); __nurZeilen(k, /^2\d[HF]-\d{3}$/, ['25F-501']);
    [...k.querySelectorAll('*')].filter(e=>e.children.length===0 && e.textContent.trim().startsWith('Ermäßigungen')).forEach(e=>e.style.display='none'); return k})()`, join(ordner, '3a.png'));
  await ausschnitt(b, `(()=>{const d=__karte('Dokumente'); __nurZeilen(d, /^(Rechnung|Storno|Gutschrift|Teilnahmebescheinigung|Mahnung) /, ['Teilnahmebescheinigung']); return d})()`, join(ordner, '3b.png'));

  const bild = (n) => pathToFileURL(join(ordner, n + '.png')).href;
  const html = `<!doctype html><meta charset="utf-8"><style>
    body{margin:0;font-family:'Segoe UI',system-ui,sans-serif;background:linear-gradient(135deg,#0f5f63 0%,#127a77 55%,#3d9a6e 100%);color:#fff;width:1160px}
    .buehne{padding:34px 40px 40px}
    h1{font-size:30px;margin:0 0 6px;font-weight:600} .unter{font-size:17px;opacity:.92;margin:0 0 24px;line-height:1.4}
    .karte{background:#fff;border-radius:14px;box-shadow:0 14px 34px rgba(0,0,0,.25);overflow:hidden;margin-bottom:22px}
    .karte img{display:block;width:100%}
    .karte img + img{border-top:1px solid #e3ecea}
    .marke{display:flex;gap:10px;align-items:center;padding:11px 18px;background:#f3f7f6;color:#0f5f63;font-weight:600;font-size:16px;border-bottom:1px solid #dde7e5}
    .nr{display:inline-grid;place-items:center;width:26px;height:26px;border-radius:50%;background:#0f5f63;color:#fff;font-size:14px}
  </style><div class="buehne">
    <h1>Vom Kurs bis zum Nachweis</h1>
    <p class="unter">Anmelden am Tresen, Nachrücken von der Warteliste, Bescheinigung mit Prüfsumme: VhsPerfekt erledigt die Routine, protokolliert alles und zeigt den nächsten Schritt.</p>
    <div class="karte"><div class="marke"><span class="nr">1</span>Anmelden – jeder Kurs zeigt sofort, ob er buchbar ist; volle Kurse bieten die Warteliste an</div><img src="${bild(1)}"></div>
    <div class="karte"><div class="marke"><span class="nr">2</span>Nachrücken – wird ein Platz frei, bekommt die erste Person auf der Warteliste automatisch ein Angebot mit Frist</div><img src="${bild(2)}"></div>
    <div class="karte" style="margin-bottom:0"><div class="marke"><span class="nr">3</span>Nachweisen – Teilnahmebescheinigung als PDF, archiviert mit SHA-256-Prüfsumme</div><img src="${bild('3a')}"><img src="${bild('3b')}"></div>
  </div>`;
  const datei = join(ordner, 'held.html'); writeFileSync(datei, html);
  await b.cdp('Emulation.setDeviceMetricsOverride', { width: 1160, height: 900, deviceScaleFactor: 1.5, mobile: false });
  await b.cdp('Page.navigate', { url: pathToFileURL(datei).href }); await warte(1500);
  const h = await b.js('document.documentElement.scrollHeight');
  await b.cdp('Emulation.setDeviceMetricsOverride', { width: 1160, height: h, deviceScaleFactor: 1.5, mobile: false });
  await warte(500);
  const s = await b.cdp('Page.captureScreenshot', { format: 'png' });
  await b.groesse(1440, 900);
  return Buffer.from(s.result.data, 'base64');
}
