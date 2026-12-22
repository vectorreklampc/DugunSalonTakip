import { readFileSync } from 'node:fs';
import { expect, test } from 'vitest';

const css = readFileSync('src/styles.css', 'utf8');

function colour(name: string): string {
  const value = new RegExp(`--${name}:\\s*(#[0-9a-f]{6});`).exec(css)?.[1];
  if (!value) throw new Error(`--${name} is not a six-digit colour in styles.css`);
  return value;
}

function luminance(hex: string): number {
  const [red, green, blue] = [1, 3, 5]
    .map((start) => parseInt(hex.slice(start, start + 2), 16) / 255)
    .map((part) => (part <= 0.04045 ? part / 12.92 : ((part + 0.055) / 1.055) ** 2.4)) as [number, number, number];
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
}

/** WCAG 2.2 contrast ratio. */
function contrast(one: string, other: string): number {
  const [light, dark] = [luminance(colour(one)), luminance(colour(other))].sort((a, b) => b - a) as [number, number];
  return (light + 0.05) / (dark + 0.05);
}

test('text and focus colours meet the contrast minimum', () => {
  expect(contrast('text', 'background')).toBeGreaterThanOrEqual(4.5);
  expect(contrast('button-text', 'button-background')).toBeGreaterThanOrEqual(4.5);
  expect(contrast('focus', 'background')).toBeGreaterThanOrEqual(3);

  // The pairs above are the ones on the page: colours come only from the variables.
  const rules = css.slice(css.indexOf('}') + 1);
  const used = [...rules.matchAll(/^\s*(color|background|outline):\s*(.+);$/gm)].map((match) => `${match[1]}: ${match[2]}`);
  expect(used).toEqual([
    'color: var(--text)',
    'background: var(--background)',
    'color: var(--button-text)',
    'background: var(--button-background)',
    'outline: 3px solid var(--focus)',
  ]);
  expect(rules).not.toMatch(/#[0-9a-f]{3,8}\b|rgb|hsl|opacity|outline:\s*(none|0)/i);
});

test('page language is Turkish', () => {
  const page = new DOMParser().parseFromString(readFileSync('index.html', 'utf8'), 'text/html');

  expect(page.documentElement.lang).toBe('tr');
});
