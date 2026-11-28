// Sert la version web de l'application mobile (`expo export --platform web`) pour les captures de la CI, et relaie
// `/api/*` vers l'API : même origine, donc pas de CORS. Jamais en production.
//   DIST=mobile/dist API_ORIGIN=http://localhost:5080 PORT=8081 node scripts/mobile-web-serve.cjs
const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');

const DIST = path.resolve(process.env.DIST ?? 'mobile/dist');
const API = new URL(process.env.API_ORIGIN ?? 'http://localhost:5080');
const PORT = Number(process.env.PORT ?? 8081);
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.css': 'text/css', '.json': 'application/json', '.png': 'image/png', '.ttf': 'font/ttf', '.svg': 'image/svg+xml', '.ico': 'image/x-icon', '.wav': 'audio/wav' };

http
  .createServer((req, res) => {
    if (req.url.startsWith('/api/')) {
      const upstream = http.request(
        { hostname: API.hostname, port: API.port, path: req.url, method: req.method, headers: { ...req.headers, host: API.host } },
        (answer) => {
          res.writeHead(answer.statusCode ?? 502, answer.headers);
          answer.pipe(res);
        },
      );
      upstream.on('error', () => res.writeHead(502).end());
      req.pipe(upstream);
      return;
    }
    const clean = decodeURIComponent(req.url.split('?')[0]);
    let file = path.join(DIST, clean);
    if (!file.startsWith(DIST)) return res.writeHead(403).end();
    if (!fs.existsSync(file) || fs.statSync(file).isDirectory()) {
      const html = path.join(DIST, `${clean.replace(/\/$/, '')}.html`);
      file = fs.existsSync(html) ? html : path.join(DIST, 'index.html');
    }
    res.writeHead(200, { 'content-type': TYPES[path.extname(file)] ?? 'application/octet-stream' });
    fs.createReadStream(file).pipe(res);
  })
  .listen(PORT, () => console.log(`mobile web sur http://localhost:${PORT}`));
