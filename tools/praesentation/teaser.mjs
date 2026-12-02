// Startbild des README (docs/screenshots/held.png): echte Startseite des Teilnehmerservice am Dienstagmorgen der Schulungswoche –
// zwei Rückrufbitten im Gruppenkorb (seit Montag überfällig), daneben was die nächtliche Automatik erledigt hat.
// Voraussetzung: Schulungsinstanz auf Port 5199 wie in docs/praesentation/woche/README.md (der Lauf springt zur Ausgangslage).
//   node tools/praesentation/teaser.mjs
import { execFileSync } from 'node:child_process';
import { mkdtempSync, rmSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
const hier = dirname(fileURLToPath(import.meta.url));
const sharp = createRequire(join(hier, 'funktionsueberblick', 'package.json'))('sharp');
const roh = mkdtempSync(join(tmpdir(), 'teaser-'));
execFileSync(process.execPath, [join(hier, 'app-bilder.mjs'), join(hier, 'teaser.json'), roh], { stdio: 'inherit' });
// oben bis einschließlich der Kennzahlen (Bild 3200 px breit, doppelte Pixeldichte)
await sharp(join(roh, 'held-roh.png')).extract({ left: 0, top: 0, width: 3200, height: 2420 }).resize({ width: 1600 })
  .png({ compressionLevel: 9, palette: true, quality: 90 }).toFile(join(hier, '..', '..', 'docs', 'screenshots', 'held.png'));
rmSync(roh, { recursive: true, force: true });
console.log('✓ docs/screenshots/held.png');
