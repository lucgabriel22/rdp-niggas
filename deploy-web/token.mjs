import { createCipheriv, createHmac } from 'node:crypto';
import { createServer } from 'node:http';

const origin = process.env.PORTAL_ORIGIN ?? '';
const portalUser = process.env.PORTAL_USER ?? 'acesso';
const secret = process.env.JSON_SECRET_KEY ?? '';
const certificate = process.env.RDP_CERT_SHA256 ?? '';
const monitorPassword = process.env.MONITOR_VNC_PASSWORD;
if (!/^[a-f0-9]{32}$/i.test(secret) || !/^[a-f0-9]{64}$/i.test(certificate)) {
  throw new Error('A 128-bit Guacamole key and a SHA-256 RDP fingerprint must be supplied.');
}
const portalUrl = new URL(origin);
if (portalUrl.protocol !== 'https:' || portalUrl.origin !== origin) {
  throw new Error('PORTAL_ORIGIN must be an HTTPS origin without a trailing slash.');
}

const key = Buffer.from(secret, 'hex');
const certificateFingerprint = certificate.toLowerCase().match(/../g).join(':');
const upstream = 'http://127.0.0.1:47600/guacamole/api/tokens';

function authenticationData(username) {
  // A JSON expiration also clears the connection directory of existing sessions.
  // The assertion stays on loopback; Nginx authenticates each browser request and
  // Guacamole enforces its own API session timeout.
  const data = Buffer.from(JSON.stringify({
    username,
    connections: {
      'Computador': {
        protocol: 'rdp',
        parameters: {
          hostname: '172.29.243.1',
          port: '43389',
          security: 'nla',
          'cert-fingerprints': 'sha256:' + certificateFingerprint,
          'disable-audio': 'false',
          'enable-drive': 'false',
          'enable-printing': 'false',
          'enable-touch': 'false',
          'disable-copy': 'true',
          'disable-paste': 'true',
          'server-layout': 'pt-br-qwerty',
          'disable-gfx': 'true',
          'resize-method': 'display-update'
        }
      },
      ...(monitorPassword ? {
        'Monitores': {
          protocol: 'vnc',
          parameters: {
            hostname: '172.29.243.1',
            port: '45900',
            password: monitorPassword,
            'color-depth': '16',
            encodings: 'copyrect tight raw',
            'disable-copy': 'true',
            'disable-paste': 'true'
          }
        }
      } : {})
    }
  }));
  const signature = createHmac('sha256', key).update(data).digest();
  const cipher = createCipheriv('aes-128-cbc', key, Buffer.alloc(16));
  return Buffer.concat([cipher.update(Buffer.concat([signature, data])), cipher.final()]).toString('base64');
}

async function readPriorToken(request) {
  let body = '';
  for await (const chunk of request) {
    body += chunk;
    if (body.length > 4096) throw new RangeError('Oversize request.');
  }
  const token = new URLSearchParams(body).get('token');
  return token && /^[a-f0-9]{32,128}$/i.test(token) ? token : '';
}

async function handleRequest(request, response) {
  response.setHeader('Cache-Control', 'private, no-store');
  response.setHeader('Content-Type', 'application/json');
  if (request.method !== 'POST' || request.url !== '/tokens') {
    response.writeHead(404).end('{"message":"Not found"}');
    return;
  }
  const username = request.headers['x-espaco-user'];
  const requestOrigin = request.headers.origin;
  const privacyAwareSameOrigin = requestOrigin === 'null' &&
    request.headers['sec-fetch-site'] === 'same-origin';
  if (username !== portalUser || (requestOrigin !== origin && !privacyAwareSameOrigin)) {
    response.writeHead(403).end('{"message":"Forbidden"}');
    return;
  }

  try {
    const priorToken = await readPriorToken(request);
    const body = new URLSearchParams({ data: authenticationData(username) });
    if (priorToken) body.set('token', priorToken);
    const result = await fetch(upstream, {
      method: 'POST', body,
      redirect: 'error',
      signal: AbortSignal.timeout(6000)
    });
    response.writeHead(result.status).end(await result.text());
  } catch (error) {
    if (!response.headersSent) {
      response.writeHead(error instanceof RangeError ? 413 : 502)
        .end('{"type":"INTERNAL_ERROR","message":"Acesso remoto indisponível"}');
    } else {
      response.destroy();
    }
  }
}

createServer({ requestTimeout: 8000, headersTimeout: 4000 }, (request, response) => {
  void handleRequest(request, response);
}).listen(47601, '127.0.0.1');
