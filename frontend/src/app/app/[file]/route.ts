import { createReadStream } from 'node:fs';
import { stat } from 'node:fs/promises';
import path from 'node:path';
import { Readable } from 'node:stream';

/**
 * LE LIEN FIXE DE L'APPLICATION MOBILE — `https://<web>/app/wimo-delivery.apk`.
 *
 * Le workflow « Mobile APK » dépose l'APK sur le serveur, dans le dossier de téléchargement (volume en lecture seule
 * `APK_DIR`), sous un nom fixe ; la version d'avant reste à côté, et `version.json` dit laquelle est servie. Trois
 * noms, et rien d'autre : aucun chemin n'est lu depuis la requête. Jamais mis en cache par le navigateur (un nouvel
 * APK remplace l'ancien sous le même lien).
 */
export const dynamic = 'force-dynamic';
export const runtime = 'nodejs';

const APK = 'application/vnd.android.package-archive';
const FILES: Record<string, string> = {
  'wimo-delivery.apk': APK,
  'wimo-delivery-previous.apk': APK,
  'version.json': 'application/json; charset=utf-8',
};

async function serve(file: string, head: boolean): Promise<Response> {
  const type = FILES[file];
  if (!type) return new Response('Not Found', { status: 404 });
  const full = path.join(process.env.APK_DIR ?? '/downloads', file);
  const info = await stat(full).catch(() => null);
  if (!info?.isFile()) return new Response('Not Found', { status: 404 });
  const headers = new Headers({
    'content-type': type,
    'content-length': String(info.size),
    'cache-control': 'no-store, max-age=0',
    'last-modified': info.mtime.toUTCString(),
    'x-content-type-options': 'nosniff',
  });
  if (type === APK) headers.set('content-disposition', `attachment; filename="${file}"`);
  if (head) return new Response(null, { status: 200, headers });
  const body = Readable.toWeb(createReadStream(full)) as ReadableStream<Uint8Array>;
  return new Response(body, { status: 200, headers });
}

type Context = { params: Promise<{ file: string }> };

export async function GET(_request: Request, { params }: Context) {
  return serve((await params).file, false);
}

export async function HEAD(_request: Request, { params }: Context) {
  return serve((await params).file, true);
}
