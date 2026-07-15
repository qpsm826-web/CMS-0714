/**
 * Minimal, unverified decoding of a JWT payload — enough to read the role claims the token
 * carries so the UI can gate menus. Trust decisions still rest with the API, which validates
 * the signature; this is display-only.
 */

/**
 * .NET emits role claims under the full ClaimTypes.Role URI (see JwtTokenGenerator). We also
 * accept the short "role"/"roles" names in case the token shape ever changes.
 */
const ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role';

/** Decode the JWT payload segment, or null if the token is missing/malformed. */
export function decodeJwtPayload(token: string | null | undefined): Record<string, unknown> | null {
  if (!token) {
    return null;
  }

  const segment = token.split('.')[1];
  if (!segment) {
    return null;
  }

  try {
    const base64 = segment.replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
    return JSON.parse(atob(padded)) as Record<string, unknown>;
  } catch {
    return null;
  }
}

/** Role names carried by the token, or [] when there is no token / no roles. */
export function extractRoles(token: string | null | undefined): string[] {
  const payload = decodeJwtPayload(token);
  if (!payload) {
    return [];
  }

  const raw = payload[ROLE_CLAIM] ?? payload['role'] ?? payload['roles'];
  if (Array.isArray(raw)) {
    return raw.map(String);
  }
  if (typeof raw === 'string') {
    return [raw];
  }
  return [];
}
