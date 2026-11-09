#!/usr/bin/env node
// Builds the user guide (docs/user-guide/*.md, Swedish) into static HTML that
// ships next to the plugin (plugin/user-guide/ in the release zip), so the
// admin's "?" button opens the guide for the installed version, also offline.
//
//   node scripts/build-user-guide.js [--out <dir>]     (default build/user-guide)
//
// README.md becomes index.html; links to other .md pages become .html; img/
// is copied as is. Headings get GitHub-style ids, so in-page links written
// for GitHub (#viktigt-...) work in the HTML too.
'use strict';

const fs = require('fs');
const path = require('path');
const { Marked } = require('marked');

const ROOT = path.join(__dirname, '..');
const SOURCE = path.join(ROOT, 'docs', 'user-guide');

function parseOut(argv) {
  const i = argv.indexOf('--out');
  if (i === -1) return path.join(ROOT, 'build', 'user-guide');
  if (!argv[i + 1]) throw new Error('--out needs a directory');
  return path.resolve(argv[i + 1]);
}

const htmlName = mdName => (mdName.toLowerCase() === 'readme.md' ? 'index.html' : mdName.replace(/\.md$/i, '.html'));

// GitHub's heading ids: lower case, punctuation removed, spaces to hyphens;
// letters such as å, ä and ö are kept.
function slug(text) {
  return text.toLowerCase().trim()
    .replace(/<[^>]*>/g, '')
    .replace(/[^\p{L}\p{N}\s-]/gu, '')
    .replace(/\s/g, '-');
}

function escapeHtml(text) {
  return String(text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

// Relative links to another page of the guide: page.md or page.md#anchor.
function rewriteHref(href) {
  const match = /^([^/:#?]+\.md)(#.*)?$/i.exec(href || '');
  return match ? htmlName(match[1]) + (match[2] || '') : href;
}

function createMarked() {
  const marked = new Marked({ gfm: true });
  marked.use({
    walkTokens(token) {
      if (token.type === 'link') token.href = rewriteHref(token.href);
    },
    renderer: {
      heading({ tokens, depth, text }) {
        return `<h${depth} id="${slug(text)}">${this.parser.parseInline(tokens)}</h${depth}>\n`;
      }
    }
  });
  return marked;
}

const STYLE = `
  :root { --c-text: #1d1d1f; --c-muted: #4f4f55; --c-primary: #1f5f8b; --c-border: #d3d8de; --c-panel: #f5f6f8; }
  * { box-sizing: border-box; }
  body { margin: 0; font: 16px/1.6 system-ui, -apple-system, "Segoe UI", Roboto, sans-serif; color: var(--c-text); background: #fff; }
  header { border-bottom: 1px solid var(--c-border); background: var(--c-panel); }
  header div, main { max-width: 820px; margin: 0 auto; padding: 0 20px; }
  header div { display: flex; justify-content: space-between; align-items: center; min-height: 52px; gap: 12px; }
  header a { color: var(--c-primary); font-weight: 600; text-decoration: none; }
  header span { color: var(--c-muted); font-size: 14px; }
  main { padding-top: 12px; padding-bottom: 60px; }
  h1 { font-size: 30px; line-height: 1.25; }
  h2 { font-size: 22px; margin-top: 36px; border-bottom: 1px solid var(--c-border); padding-bottom: 4px; }
  h3 { font-size: 18px; margin-top: 28px; }
  a { color: var(--c-primary); }
  img { max-width: 100%; height: auto; border: 1px solid var(--c-border); border-radius: 4px; }
  table { border-collapse: collapse; width: 100%; margin: 16px 0; display: block; overflow-x: auto; }
  th, td { border: 1px solid var(--c-border); padding: 6px 10px; text-align: left; vertical-align: top; }
  th { background: var(--c-panel); }
  code { background: var(--c-panel); padding: 1px 4px; border-radius: 3px; font-size: 0.92em; overflow-wrap: anywhere; }
  @media print { header { display: none; } }
`;

function page({ title, body, isIndex }) {
  const home = isIndex ? '<span>Origo Map Stories</span>' : '<a href="index.html">← Användarhandbok</a>';
  return `<!DOCTYPE html>
<html lang="sv">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${escapeHtml(title)} – Användarhandbok</title>
<style>${STYLE}</style>
</head>
<body>
<header><div>${home}<span>Användarhandbok</span></div></header>
<main>
${body}</main>
</body>
</html>
`;
}

function copyDir(from, to) {
  if (!fs.existsSync(from)) return 0;
  fs.mkdirSync(to, { recursive: true });
  let count = 0;
  for (const entry of fs.readdirSync(from, { withFileTypes: true })) {
    if (!entry.isFile()) continue;
    fs.copyFileSync(path.join(from, entry.name), path.join(to, entry.name));
    count += 1;
  }
  return count;
}

function build(outDir) {
  const pages = fs.readdirSync(SOURCE).filter(f => f.toLowerCase().endsWith('.md')).sort();
  if (!pages.some(f => f.toLowerCase() === 'readme.md')) throw new Error('docs/user-guide/README.md is missing');

  fs.rmSync(outDir, { recursive: true, force: true });
  fs.mkdirSync(outDir, { recursive: true });
  const marked = createMarked();
  for (const file of pages) {
    const markdown = fs.readFileSync(path.join(SOURCE, file), 'utf8');
    // The "back to contents" line is replaced by the header link in HTML.
    const body = marked.parse(markdown.replace(/^\[Till innehållet\]\(README\.md\)\s*$/m, ''));
    const titleMatch = /^#\s+(.+)$/m.exec(markdown);
    const title = titleMatch ? titleMatch[1].trim() : file;
    const name = htmlName(file);
    fs.writeFileSync(path.join(outDir, name), page({ title, body, isIndex: name === 'index.html' }));
  }
  const images = copyDir(path.join(SOURCE, 'img'), path.join(outDir, 'img'));
  console.log(`build-user-guide: ${pages.length} pages, ${images} images → ${path.relative(process.cwd(), outDir) || '.'}`);
}

build(parseOut(process.argv.slice(2)));
