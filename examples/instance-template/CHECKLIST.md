# Installation checklist

<!-- Tick off each item for <installation name>. An item that does not apply
gets "n/a" and a short reason, so the next reader knows it was considered.
Product references (docs/...) are to the product repository:
https://github.com/Sundsvallskommun/origo-map-stories -->

Work through the sections in order: later ones depend on earlier ones.
Deployment model: **(a) standalone** or **(b) existing Origo**, see
`docs/deployment.md`. Items marked *(b)* only apply to an existing Origo site.

## 1. Repository and ownership

- [ ] Repository owned by the organisation that runs the installation, not a
      personal account.
- [ ] Private if it holds internal host names, IP addresses or server paths.
- [ ] `README.md` filled in: installation name, owner, environments, contacts.
- [ ] `docs/operations.md`: contacts table filled in (content admins,
      technical owner, web server, database).
- [ ] Environments named: `environments/example/` renamed to e.g. `test/` and
      `production/`.
- [ ] Deployment model chosen and written in `docs/installation.md`.
- [ ] *(b)* Owner of the existing Origo site named, and agreement on what this
      installation may change (`index.html`, `index.json`, proxy rules).

## 2. Product version

- [ ] `PRODUCT_VERSION` set in `product.version`.
- [ ] Fetch script run once with `PRODUCT_SHA256` empty; printed digest
      compared with the `.sha256` file on the release page.
- [ ] `PRODUCT_SHA256` written into `product.version`.
- [ ] Fetch script run again and passes; `.product/<version>/` exists and is
      gitignored.

## 3. Map page (`site/`)

Who owns the map page: this repository, or `<team / repository>`
(write it in `site/README.md`).

- [ ] `index.html` loads, in this order: Origo's CSS, the plugin CSS, the
      theme CSS (`theme/theme.css`), Origo's JS, the plugin JS.
- [ ] The plugin is registered as a control, e.g.
      `controls: { mapstories: OrigoMapStories }`, and `index.json` has a
      control with the same `name`.
- [ ] `index.json` map setup: projection, extent, resolutions, background
      layers and Origo layers. Every referenced file (masks, styles, GeoJSON)
      exists or the reference is removed.
- [ ] Content-Security-Policy, if the page sends one (`docs/deployment.md`):
  - [ ] `frame-src 'self'` (the map editor iframe)
  - [ ] `connect-src`: the API, `gor-sa-har.json`, and every WFS origin
        Origo layers or text links query
  - [ ] `img-src`: `data:`, uploaded images, background tile and WMS hosts
  - [ ] `style-src 'self' 'unsafe-inline'`, `script-src` for the plugin and Origo
- [ ] External data sources (WMS/WFS) allow requests from the map's origin (CORS).

## 4. Plugin options (in `index.json`)

All are optional; decide each one (`docs/configuration.md#plugin-options`).

- [ ] `apiBase` / `basePath`: needed if the API is not in the map page's
      folder, or a folder name contains a dot. Otherwise "n/a".
- [ ] `editorUrl`: only if `editor.html` is not at `<basePath>/editor.html`.
- [ ] `assets.buttonIcon`, `assets.cornerLogo`, `assets.headerImage`: the
      installation's images, or "uploaded in the site configuration instead".
- [ ] `cornerLogoAlt`: the organisation's name, or `""` if the logo is decorative.
- [ ] `buttonText`: tooltip of the map button (default `Kartinnehåll`).
- [ ] `helpUrl`: where the "Gör så här" text links when the API is down
      (default: the product README).
- [ ] `userGuideUrl`: the editors' **?** button opens the user guide shipped
      with the release by default. Set your own guide's URL, or `false` to
      hide the button.
- [ ] `contentLayers`: titles and Origo styles for content layers, if the
      generated titles (layer name with spaces) are not good enough.
- [ ] `defaultMenus`: only if menus should exist before an administrator
      builds them in the site configuration.

## 5. Theme (`theme/`)

- [ ] `theme/theme.css` from `theme.example.css`, loaded after the plugin CSS.
- [ ] Colour tokens set: `--oms-primary`, `--oms-text`, `--oms-muted-text`,
      `--oms-surface`, `--oms-panel`, `--oms-border`, `--oms-focus`.
- [ ] `--oms-font` set, and the font is loaded (or "system font").
- [ ] Header image: `assets.headerImage`, or `--oms-header-image` with an
      **absolute or root-relative** URL.
- [ ] Images meet the size rules: button icon PNG 38×49 or 76×98 px, corner
      logo PNG 240×82 or 480×164 px, header image portrait.
- [ ] Licence or permission recorded for every logo, image and font.
- [ ] Contrast checked: text on `--oms-primary` buttons, links, focus outline.

## 6. Map editor (`config/`)

- [ ] `config/editor-config.json` from `editor-config.example.json`.
- [ ] `background.type`: `osm`, `wms` or `none`. A WMS must serve EPSG:3006.
- [ ] `background.url`, `layers`, `version`, `format` for a WMS.
- [ ] `background.tileGrid.resolutions` and `extent` match the WMS.
- [ ] `center` and `zoom` give a sensible start view (EPSG:3006 coordinates).
- [ ] The deploy step copies it next to `editor.html`.

## 7. Environments (`environments/<env>/`)

For **each** environment:

- [ ] `instance.env.example` filled in with placeholders or real non-secret
      values (public URL, paths, host). Real files (`*.env`) are not committed.
- [ ] `server.env` exists **on the server only**, `chmod 600`, with:
  - [ ] `DATABASE_URL` pointing at this environment's own database
  - [ ] `JWT_SECRET`: random, at least 32 characters, unique per environment
        (`openssl rand -base64 48`)
  - [ ] `ADMIN_PASSWORD`: not a placeholder
  - [ ] `NODE_ENV=production`
  - [ ] `PUBLIC_BASE_PATH` if the site is under a path prefix, e.g. `/maps/stories`
  - [ ] `PORT` if not `3000`
  - [ ] `PUBLIC_DIR` only for (a) when the API also serves the site
- [ ] Not set: `ALLOW_INSECURE_DEFAULTS`.
- [ ] Where the secrets are kept, and who can read them, written in
      `docs/operations.md` (location only, never the values).

## 8. Database

For **each** environment:

- [ ] PostgreSQL with PostGIS available.
- [ ] One database per installation and environment (not shared with
      another installation).
- [ ] Dedicated role that owns the database and is not a superuser.
- [ ] `CREATE EXTENSION postgis` done; `public` schema owned by the role.
- [ ] Network: the API host can reach port 5432 (`listen_addresses`,
      `pg_hba.conf`, firewall).
- [ ] First start of the API logs the migrations and "no content yet".

## 9. Web server and reverse proxy

- [ ] `/api/` and `/content-files/` (under the prefix, if any) route to the
      content API; the prefix is stripped.
- [ ] The plugin folder is served with `Cache-Control: no-cache`.
- [ ] `client_max_body_size` (or equivalent) at least as large as the biggest
      import or upload (`100m` in the templates).
- [ ] HTTPS.
- [ ] *(b)* Containers: `resolver` and variables in `proxy_pass`; no
      `depends_on` from the proxy to the API.
- [ ] *(b)* Upgrades recreate only the API container, never the existing site.

## 10. Deploy procedure (`docs/installation.md`)

- [ ] Installs only from the verified `.product/<version>/` folder.
- [ ] Writes the plugin to exactly one known path (the one the web server serves).
- [ ] Copies `editor.html`, `editor.js` and `config/editor-config.json` together.
- [ ] Builds the API image without cache, or with the release's `BUILD_SHA`,
      and recreates the container (or restarts pm2 with the new `BUILD_SHA`).
- [ ] Keeps the previous release (zip, image tagged `:previous`, replaced
      files) until the smoke checks pass.
- [ ] Fails with a non-zero exit code when a check fails.

## 11. Smoke checks after each deploy

Through the public URL (`docs/deployment.md#smoke-checks-after-a-deploy`):

- [ ] `GET <base>/api/version` shows the pinned version and its `sha`.
- [ ] `GET <base>/api/content-catalog` returns 200.
- [ ] The served plugin script contains the release's `BUILD_SHA`
      (fetched with `?check=<timestamp>`), with `Cache-Control: no-cache`.
- [ ] `<base>/` and `<base>/editor.html` return 200.
- [ ] `<plugin folder>/gor-sa-har.json` returns 200.
- [ ] `<plugin folder>/user-guide/index.html` returns 200 (unless `userGuideUrl` is set).
- [ ] In the browser: the map loads, the plugin button shows, the console
      logs `OrigoMapStories build <sha>`.
- [ ] `?admin`: login works, "Redigera kartan" opens the editor with the
      right background, a test save works and shows up as a new version.

## 12. Content and operations

- [ ] Content in place: menus built in the site configuration, or a zip
      imported under *Sajtkonfiguration → Versionshistorik*.
- [ ] Header text, header image, button icon and corner logo set (uploaded or
      via `assets`).
- [ ] Nightly `pg_dump`, with retention written in `docs/operations.md`.
- [ ] A restore tested at least once, date recorded in `docs/operations.md`.
- [ ] Content export (zip) taken before every upgrade.
- [ ] `docs/rollback.md` filled in for this installation.
- [ ] Administrators know where to report problems (installation issues
      here, product bugs in the product repository).
