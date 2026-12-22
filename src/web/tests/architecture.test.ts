import { readdirSync, readFileSync } from 'node:fs';
import { dirname, relative, resolve } from 'node:path';
import { expect, test } from 'vitest';

const SOURCE = resolve('src');
const DATABASE_DRIVERS =
  /^(pg|pg-.+|postgres|postgres-.+|@neondatabase\/.+|@prisma\/.+|prisma|drizzle-orm|typeorm|sequelize|knex|kysely|mysql2?|mssql|tedious|sqlite3|better-sqlite3|mongodb|mongoose|redis|ioredis)$/;

const files = readdirSync(SOURCE, { recursive: true, encoding: 'utf8' })
  .map((name) => resolve(SOURCE, name))
  .filter((path) => /\.(ts|tsx|css)$/.test(path))
  .map((path) => ({ path, name: relative(SOURCE, path).replaceAll('\\', '/'), text: readFileSync(path, 'utf8') }));

/** Every module or file a source file names: import, export … from, import(), require(), glob, @import, url(). */
const references = (text: string) =>
  [
    ...text.matchAll(
      /(?:\bfrom\s*|\bimport\s*\(?\s*|\brequire\s*\(\s*|\.glob(?:<[^(]*>)?\(\s*|@import\s+|\burl\(\s*)(['"`])(.+?)\1/g,
    ),
  ].map((match) => match[2]!);

// The fourth forbidden dependency of docs/architecture.md.
test('web client uses only the api contract', () => {
  const { dependencies } = JSON.parse(readFileSync('package.json', 'utf8')) as { dependencies: Record<string, string> };
  const packages = Object.keys(dependencies);
  expect(files.map((file) => file.name)).toContain('api/systemStatus.ts');
  expect(packages.filter((name) => DATABASE_DRIVERS.test(name))).toEqual([]);

  for (const { path, name, text } of files) {
    for (const reference of references(text)) {
      const inside = reference.startsWith('.')
        ? !relative(SOURCE, resolve(dirname(path), reference)).startsWith('..')
        : packages.some((known) => reference === known || reference.startsWith(`${known}/`));
      expect(inside, `${name} refers to ${reference}`).toBe(true);
    }

    expect(text, `${name} names a server address`).not.toMatch(/\b(https?|wss?):\/\//);
    if (name.startsWith('api/')) {
      for (const [, address] of text.matchAll(/\bfetch\(\s*(\S+)/g)) {
        expect(address, `${name} calls outside the api`).toMatch(/^['"`]\/api\//);
      }
    } else {
      expect(text, `${name} uses the network outside src/api`).not.toMatch(
        /\bfetch\b|XMLHttpRequest|WebSocket|EventSource|sendBeacon/,
      );
    }
  }
});
