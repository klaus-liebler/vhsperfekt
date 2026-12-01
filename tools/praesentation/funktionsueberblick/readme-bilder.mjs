// Bildschirmfotos für das README im Hauptordner → docs/screenshots/ (eigene Instanz wie in README.md dieses Ordners, Port 5199).
//   node readme-bilder.mjs [schritt …]   ohne Angabe alle: held verwaltung kursneu leitung dashboard integration mobil
// Danach readme-bilder-texte.json (Seitentexte, nicht im Repo) auf echte Namen prüfen und die Bilder ansehen.
import { start, warte } from './cdp.mjs';
import { held } from './held.mjs';
import sharp from 'sharp';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
process.chdir(dirname(fileURLToPath(import.meta.url)));
const ZIEL = '../../../docs/screenshots/';
mkdirSync(ZIEL, { recursive: true });

const b = await start();
const nur = process.argv.slice(2);
const link = (expr) => b.js(`Array.from(document.querySelectorAll('a')).filter(a => ${expr}).map(a=>a.getAttribute('href'))[0]`);
const rolle = async (text) => { await b.js(`(()=>{const s=document.querySelector('#rolle-wahl'); if(!s) return false; const o=[...s.options].find(o=>o.textContent.trim()===${JSON.stringify(text)}); if(!o) return false; s.value=o.value; s.form.submit(); return true})()`); await warte(2500); };
const texte = {};
const shot = async (datei, breite = 1600) => {
  await b.js(`document.querySelectorAll('.vhs-tour, .vhs-tour-blase').forEach(e=>e.remove())`);
  const r = await b.cdp('Page.captureScreenshot', { format: 'png' });
  await sharp(Buffer.from(r.result.data, 'base64')).resize({ width: breite, withoutEnlargement: true }).png({ compressionLevel: 9, palette: true, quality: 90 }).toFile(ZIEL + datei);
  texte[datei] = await b.js('document.body.innerText');
  console.log('shot', datei);
};
const schritt = async (name, f) => { if (nur.length && !nur.includes(name)) return; try { await f(); } catch (e) { console.log('FEHLER', name, e.message); } };
const VERWALTUNG = 'birte.kampmann', LEITUNG = 'torben.rademacher', IK = 'elif.toennies', FBL = 'mareike.ostendorf', TS = 'doris.gaertner';

// Startbild oben im README: Anmelden, Nachrücken, Nachweisen (Collage aus echten Ausschnitten, siehe held.mjs)
await schritt('held', async () => {
  await b.anmelden(TS);
  await sharp(await held(b)).resize({ width: 1400 }).png({ compressionLevel: 9, palette: true, quality: 90 }).toFile(ZIEL + 'held.png');
  console.log('shot held.png');
});

await schritt('verwaltung', async () => {
  await b.anmelden(VERWALTUNG);
  await b.geh('', 3000); await shot('start.png');
  await b.geh('personen', 3500); await shot('personen.png');
  await b.geh('personen?q=Anna%20Becker', 3000);
  const p = await link(`/^\\/?personen\\/[0-9a-f-]{36}/.test(a.getAttribute('href')||'') && a.textContent.includes('Anna Becker')`);
  await b.geh(p.replace(/\?.*/, '') + '/historie', 3000); await shot('datenhistorie.png');
  await b.geh('raumplan', 3500); await shot('raumplan.png');
  await b.geh('anmeldung?person=' + p.match(/personen\/([0-9a-f-]{36})/)[1], 3500); await shot('anmeldung.png');
  await b.geh('anwesenheit', 3000);
  const a = await link(`/^\\/?anwesenheit\\/[0-9a-f]{8}/.test(a.getAttribute('href')||'')`);
  if (a) { await b.geh(a, 3500); await shot('anwesenheit.png'); }
  await b.geh('postausgang', 3000); await shot('postausgang.png');
  await rolle('Buchhaltung'); await b.geh('finanzen', 3500); await shot('finanzen.png'); await rolle('Verwaltungsleitung');
});
await schritt('kursneu', async () => { await b.anmelden(FBL); await b.geh('kurse/neu', 3500); await shot('kurs-neu.png'); });
await schritt('leitung', async () => { await b.anmelden(LEITUNG); await b.geh('aufgaben?ansicht=alle', 3000); await shot('aufgaben.png'); });
await schritt('dashboard', async () => { await b.anmelden(LEITUNG); await b.geh('dashboard', 4000); await shot('dashboard.png'); });
await schritt('integration', async () => {
  await b.anmelden(IK); await rolle('Integrationskurs-Team'); await b.geh('integration', 3500);
  await b.js(`(()=>{const e=[...document.querySelectorAll('main div[style*=pointer], main tr, main .rz-data-row')].find(e=>e.textContent.includes('26H-401')); if(!e) return false; e.click(); return true})()`);
  await warte(3000); await shot('integrationskurs.png');
});
await schritt('mobil', async () => {
  await b.groesse(390, 844, true);
  await b.anmelden('olena.kovalenko'); await b.geh('portal/teilnehmende', 3000); await shot('portal-teilnehmende.png', 600);
  await b.anmelden('ruben.daubner'); await b.geh('portal/dozierende', 3000); await shot('portal-dozierende.png', 600);
  await b.cdp('Network.clearBrowserCookies');
  await b.geh('k/26H-101', 3000); await shot('kurs-qr-handy.png', 600);
  await b.groesse(1440, 900);
});
b.ende();
writeFileSync('readme-bilder-texte.json', JSON.stringify(texte, null, 1));
process.exit(0);
