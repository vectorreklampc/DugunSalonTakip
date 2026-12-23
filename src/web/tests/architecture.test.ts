import { readdirSync, readFileSync } from 'node:fs';
import { dirname, relative, resolve } from 'node:path';
import { expect, test } from 'vitest';

const SOURCE = resolve('src');
const DATABASE_DRIVERS =
  /^(pg|pg-.+|postgres|postgres-.+|@neondatabase\/.+|@prisma\/.+|prisma|drizzle-orm|typeorm|sequelize|knex|kysely|mysql2?|mssql|tedious|sqlite3|better-sqlite3|mongodb|mongoose|redis|ioredis)$/;

/** The kinds of file this test can read. A new kind is added here together with the way it names other files. */
const KNOWN_FILE = /\.(ts|tsx|css)$/;

const files = readdirSync(SOURCE, { recursive: true, withFileTypes: true })
  .filter((entry) => !entry.isDirectory())
  .map((entry) => resolve(entry.parentPath, entry.name))
  .map((path) => ({ path, name: relative(SOURCE, path).replaceAll('\\', '/'), text: readFileSync(path, 'utf8') }));

/**
 * Every module or file a source file names: import, export … from, import(), require(), glob, @import, url(),
 * with or without a comment before the name; and every text that starts with ./ or ../, wherever it stands.
 */
const references = (name: string, text: string) => [
  ...[
    ...text.matchAll(
      /(?:\bfrom\s*|\bimport\s*\(?\s*|\brequire\s*\(\s*|\.glob(?:<[^(]*>)?\(\s*|@import\s+|\burl\(\s*)(?:(?:\/\*[\s\S]*?\*\/|\/\/.*)\s*)*(['"`])(.+?)\1/g,
    ),
    ...text.matchAll(/(['"`])(\.{1,2}\/.*?)\1/g),
  ].map((match) => match[2]!),
  ...(name.endsWith('.css') ? [...text.matchAll(/\burl\(\s*([^'"\s)]+)/g)].map((match) => match[1]!) : []),
];

// The fourth forbidden dependency of docs/architecture.md.
test('web client uses only the api contract', () => {
  const { dependencies } = JSON.parse(readFileSync('package.json', 'utf8')) as { dependencies: Record<string, string> };
  const packages = Object.keys(dependencies);
  expect(files.map((file) => file.name)).toContain('api/systemStatus.ts');
  expect(files.map((file) => file.name).filter((name) => !KNOWN_FILE.test(name))).toEqual([]);
  expect(packages.filter((name) => DATABASE_DRIVERS.test(name))).toEqual([]);

  for (const { path, name, text } of files) {
    for (const reference of references(name, text)) {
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
