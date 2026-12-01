# Installationsguide

Denna guide beskriver installation ur tre perspektiv:

1. Origo behöver installeras från början.
2. Origo finns, men pluginet och en Origo Map Stories-instans behöver installeras.
3. Origo Map Stories är installerat och ytterligare en instans ska läggas till.

Guiden är avsedd att vara oberoende av vilken webbserver som används. Exempel med
nginx, Apache, IIS, Docker, Podman, systemd eller pm2 behöver därför anpassas till
den aktuella miljön.

## Förutsättningar och begrepp

### Begrepp

- **Origo** är webbkartrammeverket.
- **Origo Map Stories** är produkten som består av ett Origo-plugin, en
  kartredigerare och ett innehålls-API.
- **Instans** är en specifik installation med egen publik adress, egen
  konfiguration, eget innehåll och normalt en egen databas.
- **Produkrepository** är
  [origo-map-stories](https://github.com/Sundsvallskommun/origo-map-stories),
  där produktens källkod och releasepaket finns.
- **Installationsrepository** är en separat och miljöspecifik lagringsplats för
  kartkonfiguration, tema, serverinställningar och vilken produktrelease som
  används. Produktens källkod ska inte kopieras hit.

### En installation består av

1. **Plugin**
   - JavaScript och CSS.
   - Standardbilder och användarguide.
   - Placeras i eller under Origoplatsens pluginmapp.

2. **Kartredigerare**
   - `editor.html`, `editor.js` och `editor-config.json`.
   - Placeras normalt bredvid kartans `index.html`.

3. **Innehålls-API**
   - Node.js-applikation som tar emot anrop till `/api/` och `/content-files/`.
   - Kan köras som container, pm2-process eller annan serverprocess.

4. **PostgreSQL med PostGIS**
   - Innehåll, bilder, konfiguration och versionshistorik lagras här.
   - Varje instans bör ha en egen databas och en egen databasanvändare.

5. **Webbserver eller reverse proxy**
   - Serverar Origo, pluginet och redigeraren.
   - Vidarebefordrar `/api/` och `/content-files/` till innehålls-API:t.
   - Kan till exempel vara nginx, Apache, IIS, Caddy, Traefik eller en ingress.

### Generella förutsättningar

- Git eller en annan fungerande metod för versionshantering och distribution.
- Node.js-versioner som stöds av vald Origo-release och Origo Map Stories-release.
- PostgreSQL med PostGIS.
- En webbserver och vid behov en reverse proxy.
- HTTPS för driftmiljöer.
- Behörighet att skapa databaser, starta processer/containrar och ändra
  webbserverkonfiguration.

Kontrollera produktens aktuella README och releaseinformation före
installation, eftersom versionskrav kan ändras.

---

# Del 1 – Sammanfattad installationsöversikt

## För alla utgångslägen

1. Bestäm instansens publika URL, filkataloger, produktversion och miljöer.
2. Skapa ett eget installationsrepository, med utgångspunkt i
   `examples/instance-template/`.
3. Lås installationen till en Origo Map Stories-release och kontrollera dess
   SHA-256-checksumma.
4. Hämta och packa upp det verifierade releasepaketet.
5. Installera Origo eller identifiera den befintliga Origo-installationen.
6. Kopiera pluginet till rätt webbkatalog.
7. Kopiera kartredigeraren och konfigurera `editor-config.json`.
8. Registrera pluginet i `index.html` och `index.json`.
9. Skapa en PostgreSQL/PostGIS-databas för instansen.
10. Starta innehålls-API:t med unika hemligheter och rätt databasanslutning.
11. Konfigurera webbservern så att API- och innehållsanrop når API-processen.
12. Anpassa CSP, CORS, filstorleksgränser, tema och externa kartkällor.
13. Utför tekniska och funktionella röktester.
14. Logga in via `?admin` och skapa eller importera innehåll.

## De tre installationsperspektiven

| Utgångsläge | Huvudåtgärd |
|---|---|
| Ingen Origo-installation finns | Installera och publicera Origo först. Lägg sedan till Origo Map Stories som en komplett instans. |
| Origo finns | Lägg till plugin, redigerare och innehålls-API utan att i onödan ändra eller återstarta den befintliga Origo-miljön. |
| Origo Map Stories finns | Skapa en separat instans med egen URL, konfiguration, API-process/container, hemligheter och databas. |

För produktionsdrift rekommenderas att varje instans har ett eget
installationsrepository, eller åtminstone en tydligt avgränsad instansprofil.
Hemligheter ska aldrig lagras i Git.

---

# Del 2 – Detaljerad installationsanvisning

## Perspektiv 1: Installera Origo från början

### 1.1 Hämta Origo

Officiella resurser:

- Repository: <https://github.com/origo-map/origo>
- Releases: <https://github.com/origo-map/origo/releases>
- Dokumentation:
  <https://origo-map.github.io/origo-documentation/latest/>

För produktion är det normalt bäst att använda en verifierad Origo-release.
Källkodsbygge används framför allt för utveckling och egna anpassningar.

### 1.2 Lokal utvecklingsinstallation av Origo

Krav:

- Git
- Node.js, normalt aktuell LTS-version eller den version som rekommenderas i
  Origo-releaseens dokumentation
- npm

Exempel:

```bash
git clone https://github.com/origo-map/origo.git
cd origo
npm install
npm start
```

Den lokala utvecklingsservern öppnas normalt på:

```text
http://localhost:9966/
```

### 1.3 Bygg Origo för produktion

```bash
npm run build
```

Publicera den resulterande byggkatalogen med vald webbserver. Kontrollera att
webbservern kan leverera:

- `index.html`
- Origos JavaScript och CSS
- `index.json`
- bilder, stilmallar, GeoJSON och andra refererade resurser
- externa WMS-, WFS- eller tile-källor

Bestäm tidigt om Origo ska ligga i:

- webbplatsens rot, till exempel `https://kartor.example.org/`
- en sökväg, till exempel `https://kartor.example.org/maps/stories/`

### 1.4 Välj installationsmodell

Det finns två vanliga modeller:

#### Fristående installation

- Origo installeras specifikt för kartan.
- Innehålls-API:t kan betjänas via en separat process eller också leverera
  statiska Origo-filer via `PUBLIC_DIR`.
- Alla delar kan kontrolleras av samma driftgrupp.

#### Befintlig Origo-installation

- Origo är redan driftad.
- Endast pluginfiler, redigerare, kartkonfiguration och API-routning läggs till.
- Den befintliga Origo-installationen ska inte byggas om eller startas om
  i onödan.

### 1.5 Skapa ett installationsrepository

Kopiera `examples/instance-template/` från Origo Map Stories till ett eget
repository, till exempel:

```text
oms-stories-production/
├── product.version
├── CHECKLIST.md
├── config/
├── environments/
├── scripts/
├── site/
├── theme/
└── docs/
```

Installationsrepositoryt bör innehålla:

- vald produktversion och kontrollsumma;
- kartans `index.html` och `index.json`, eller dokumentation om vem som äger dem;
- tema, bilder och `editor-config.json`;
- miljöspecifika icke-hemliga inställningar;
- platshållare för servermiljöfiler;
- deployment-, drifts- och rollbackinstruktioner.

Det bör inte innehålla:

- produktens källkod som en redigerad kopia;
- riktiga `JWT_SECRET`, lösenord eller databaslösenord;
- innehåll från kartan, eftersom det ligger i databasen.

Se även [Installation repositories](instances.md).

---

## Perspektiv 1 och 2: Installera Origo Map Stories

Följande steg gäller både efter en ny Origo-installation och när en befintlig
Origo-plats ska utökas.

### 2.1 Bestäm adresser och kataloger

Dokumentera exempelvis:

```text
Publik URL:        https://kartor.example.org/maps/stories/
Kartkatalog:       /srv/www/maps/stories
Pluginmapp:        /srv/www/maps/stories/origo-map-stories
API internt:       http://127.0.0.1:3000
API publikt:       https://kartor.example.org/maps/stories/api/
Databasvärd:       <databasvärd>
Databas:           origo_map_stories_stories
```

Windowsmiljöer använder motsvarande sökvägar och tjänstekonton.

### 2.2 Välj och lås produktversion

Ange release i installationsrepositoryts `product.version`:

```text
PRODUCT_VERSION=v1.0.0
PRODUCT_SHA256=<64 hexadecimala tecken>
```

Hämta och verifiera releasen med mallens skript.

På Windows:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\fetch-product.ps1
```

På Linux eller macOS:

```bash
scripts/fetch-product.sh
```

Om zip-filen hämtats manuellt:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\fetch-product.ps1 -BundlePath origo-map-stories-1.0.0.zip
```

Eller:

```bash
scripts/fetch-product.sh --bundle origo-map-stories-1.0.0.zip
```

Installera aldrig direkt från en arbetskopia av produktens repository om
installationen ska kunna reproduceras. Distribuera från den verifierade
releasekatalogen.

### 2.3 Förstå releasepaketets struktur

Det uppackade paketet innehåller bland annat:

```text
VERSION
BUILD_SHA
SHA256SUMS
plugin/
editor/
server/
docs/
deployment/
examples/
```

Målmappningen är i huvudsak:

| Releasekatalog | Installationsmål |
|---|---|
| `plugin/` | Pluginmappen i Origoplatsen |
| `editor/` | Bredvid kartans `index.html` |
| `server/` | Källa för innehålls-API-processen eller containern |
| `deployment/` | Referensmallar att kopiera och anpassa |
| `examples/` | Exempel och installationsmall |

Se [Release package layout](release-layout.md) för den fullständiga definitionen.

### 2.4 Installera pluginet

Kopiera innehållet i `plugin/` till en känd webbkatalog, till exempel:

```text
SITE_DIR/origo-map-stories/
```

Resultatet ska innehålla minst:

```text
origo-map-stories.min.js
origo-map-stories.min.css
gor-sa-har.json
img/
user-guide/
```

Alternativt kan filerna ligga direkt i platsens gemensamma `plugins/`-mapp.
Det viktiga är att sökvägarna i `index.html` pekar på exakt den katalog som
webbservern publicerar.

Skriv inte lokala ändringar direkt i releasens pluginfiler. Lägg
installationsspecifika färger och bilder i ett separat tema.

### 2.5 Installera kartredigeraren

Kopiera följande till samma katalog som kartans `index.html`:

```text
editor.html
editor.js
editor-config.json
```

Skapa `editor-config.json` utifrån `editor/editor-config.example.json`.

Exempel med OpenStreetMap:

```json
{
  "background": {
    "type": "osm"
  },
  "center": [600000, 6900000],
  "zoom": 1
}
```

Exempel med WMS:

```json
{
  "background": {
    "type": "wms",
    "url": "https://kartor.example.org/wms",
    "layers": "topografi",
    "version": "1.1.1",
    "format": "image/png",
    "tileGrid": {
      "resolutions": [280, 140, 70, 35, 17.5, 8.75],
      "extent": [-1200000, 4700000, 2600000, 8500000]
    }
  },
  "center": [600000, 6900000],
  "zoom": 1
}
```

Redigerarens data och koordinater använder EPSG:3006. Om WMS används måste den
leverera redigerarens karta i EPSG:3006.

### 2.6 Registrera pluginet i `index.html`

Ladda CSS efter Origos egna stilmall:

```html
<link href="css/style.css" rel="stylesheet">
<link href="origo-map-stories/origo-map-stories.min.css" rel="stylesheet">
<link href="theme/theme.css" rel="stylesheet">
```

Ta bort temaraden om inget eget tema används.

Ladda pluginet efter Origos JavaScript:

```html
<script src="js/origo.js"></script>
<script src="origo-map-stories/origo-map-stories.min.js"></script>
```

Registrera kontrollen:

```html
<script>
  var origo = Origo('index.json', {
    controls: {
      mapstories: OrigoMapStories
    }
  });
</script>
```

Rekommenderad ordning:

1. Origo CSS
2. Origo Map Stories CSS
3. installationsspecifikt tema
4. Origo JavaScript
5. Origo Map Stories JavaScript
6. start av Origo

Om den befintliga sidan redan registrerar andra kontroller ska de behållas.

### 2.7 Registrera kontrollen i `index.json`

Lägg till en post i `controls`:

```json
{
  "name": "mapstories",
  "options": {
    "buttonText": "Kartinnehåll"
  }
}
```

När kartan ligger i en sökväg kan konfigurationen anges mer explicit:

```json
{
  "name": "mapstories",
  "options": {
    "buttonText": "Kartinnehåll",
    "basePath": "/maps/stories",
    "apiBase": "/maps/stories"
  }
}
```

`apiBase` ska inte sluta med `/api`. Pluginet lägger automatiskt till:

```text
/api/...
/content-files/...
```

Andra vanliga val är:

```json
{
  "name": "mapstories",
  "options": {
    "buttonText": "Kartinnehåll",
    "helpUrl": "https://www.example.org/hjalp",
    "cornerLogoAlt": "Exempelorganisationen",
    "assets": {
      "buttonIcon": "theme/img/button-icon.png",
      "cornerLogo": "theme/img/corner-logo.png",
      "headerImage": "theme/img/header.jpg"
    }
  }
}
```

Alla pluginval dokumenteras i [Configuration](configuration.md).

### 2.8 Kontrollera Content-Security-Policy

Om kartan använder CSP via HTTP-header eller meta-tagg måste policyn tillåta
den funktionalitet som pluginet och redigeraren behöver.

| CSP-direktiv | Behövs för |
|---|---|
| `frame-src 'self'` | Kartredigeraren i iframe |
| `connect-src 'self'` | API, innehållsfiler, hjälpkonfiguration och WFS |
| `img-src 'self' data:` | Uppladdade och medföljande bilder |
| `style-src 'self' 'unsafe-inline'` | Origos och pluginets dynamiska stilar |
| `script-src 'self'` | Origo och pluginet |

Lägg till externa WMS-, WFS-, tile- och bilddomäner där de behövs. Policies för
`editor.html` måste dessutom tillåta redigerarens API- och bakgrundskarta.

Kontrollera även CORS om externa WMS-, WFS- eller API-källor ligger på en
annan origin.

### 2.9 Skapa PostgreSQL/PostGIS-databas

Kör som en PostgreSQL-administratör:

```sql
CREATE ROLE origo_map_stories_stories
  LOGIN
  PASSWORD '<strong-password>';

CREATE DATABASE origo_map_stories_stories
  OWNER origo_map_stories_stories;

\connect origo_map_stories_stories

CREATE EXTENSION IF NOT EXISTS postgis;
ALTER SCHEMA public OWNER TO origo_map_stories_stories;
```

Rekommendationer:

- använd en egen databas per instans och miljö;
- använd en egen databasanvändare som inte är superuser;
- begränsa nätverksåtkomst till databasen;
- låt databasanvändaren äga endast sin databas;
- ta återkommande säkerhetskopior;
- verifiera återställning med `pg_restore`.

Databasmigreringarna körs automatiskt när innehålls-API:t startar.

### 2.10 Skapa API-miljöfil

Skapa en miljöfil lokalt på servern och håll den utanför Git:

```text
NODE_ENV=production
PORT=3000
PUBLIC_BASE_PATH=/maps/stories
JWT_SECRET=<slumpmässig hemlighet på minst 32 tecken>
ADMIN_PASSWORD=<unikt administratörslösenord>
DATABASE_URL=postgres://user:password@db-host:5432/origo_map_stories_stories
```

Exempel på hemlighetsgenerering:

```bash
openssl rand -base64 48
```

Eller med Node.js:

```bash
node -e "console.log(require('crypto').randomBytes(48).toString('base64url'))"
```

På Unix-liknande system bör filen endast kunna läsas av driftkontot:

```bash
chmod 600 server.env
```

I production-läge avbryter API:t starten om obligatoriska hemligheter saknas,
fortfarande är platshållare eller om `JWT_SECRET` är för kort.

`PUBLIC_BASE_PATH` ska matcha instansens sökväg och anges utan avslutande
snedstreck. Vid installation i webbplatsens rot används ett tomt värde.

### 2.11 Starta innehålls-API:t

#### Alternativ A: Container

Bygg imagen från releasepaketets `server/`-katalog:

```bash
docker build -t origo-map-stories-api:1.0.0 server/
```

Starta containern:

```bash
docker run -d \
  --name oms-stories-api \
  --restart unless-stopped \
  --env-file server.env \
  -p 127.0.0.1:3000:3000 \
  origo-map-stories-api:1.0.0
```

`podman` kan användas motsvarande. Mallar finns i
`deployment/container/`.

Om containern bara ska nås från andra containrar kan en intern containerport
användas i stället för att publicera en värdport.

#### Alternativ B: Processhanterare

Installera produktionsberoenden i releasepaketets `server/`-katalog:

```bash
cd server
npm ci --omit=dev --no-audit --no-fund
```

Starta därefter `content_server_node/server.js` med vald processhanterare,
till exempel pm2, systemd eller en plattformstjänst.

En pm2-mall finns i
`deployment/examples/standalone/pm2.ecosystem.example.js`.

Kontrollera att tjänsten:

- startar om automatiskt;
- har rätt arbetskatalog;
- kan läsa miljöfilen;
- inte körs med mer behörighet än nödvändigt;
- kan nå PostgreSQL;
- loggar till den plattforms logghantering som används.

### 2.12 Konfigurera webbservern eller reverse proxyn

Webbservern måste uppfylla dessa krav:

1. servera kartans statiska filer;
2. vidarebefordra `<bas>/api/` till innehålls-API:t;
3. vidarebefordra `<bas>/content-files/` till innehålls-API:t;
4. ta bort instansens prefix vid vidarebefordran om API-processen förväntar sig
   `/api/` och `/content-files/` i sin rot;
5. skicka korrekt host-, protokoll- och klientinformation där det behövs;
6. tillåta tillräckligt stora uppladdningar och importfiler;
7. servera pluginmappen så att webbläsare omvaliderar oförändrade filnamn.

Logiskt exempel för nginx:

```nginx
location /maps/stories/api/ {
    proxy_pass http://127.0.0.1:3000/api/;
}

location /maps/stories/content-files/ {
    proxy_pass http://127.0.0.1:3000/content-files/;
}

location /maps/stories/origo-map-stories/ {
    add_header Cache-Control "no-cache" always;
}

client_max_body_size 100m;
```

Samma flöde behöver uttryckas med:

- Apache `ProxyPass` och `ProxyPassReverse`;
- IIS URL Rewrite och ARR;
- Caddy `handle` och `reverse_proxy`;
- Traefik routers och services;
- plattformsspecifik ingress eller API gateway.

När API:t körs som container är det viktigt att proxyn använder ett stabilt
servicenamn eller kan lösa upp containernamnet på nytt efter recreation.

Om en reverse proxy och API-containern delar ett containerprojekt ska API:t
kunna ersättas utan att den befintliga Origo-webbservern behöver stoppas.

### 2.13 Gör installationsspecifika anpassningar

Anpassa separat:

- färgvariabler och typsnitt;
- logotyp och knappbild;
- rubrikbild;
- kartans projektions- och lagerkonfiguration;
- `editor-config.json`;
- hjälp- och användarguide-URL;
- standardmenyer;
- CORS och CSP;
- tillåtna WMS-, WFS- och tile-källor.

Temat ska laddas efter pluginets CSS. Publicera inga hemligheter eller interna
serveradresser i offentliga JavaScript-, JSON- eller CSS-filer.

### 2.14 Verifiera API och statiska filer

Använd den publika URL:en, inte endast serverns localhost-adress:

```bash
curl -fsS https://kartor.example.org/maps/stories/api/version
curl -fsS https://kartor.example.org/maps/stories/api/content-catalog
curl -I https://kartor.example.org/maps/stories/
curl -I https://kartor.example.org/maps/stories/editor.html
```

`/api/version` ska ange den installerade versionen och rätt `BUILD_SHA`.

Kontrollera även:

```text
<bas>/origo-map-stories/gor-sa-har.json
<bas>/origo-map-stories/user-guide/index.html
<bas>/editor.html
```

För pluginfilen:

- hämta med en cache-brytande querysträng;
- kontrollera att innehållet innehåller releasepaketets `BUILD_SHA`;
- kontrollera att `Cache-Control: no-cache` returneras.

### 2.15 Funktionell verifiering i webbläsare

Kontrollera:

1. kartan öppnas;
2. Kartinnehåll-knappen visas;
3. konsolen inte rapporterar felaktiga sökvägar;
4. `?admin` visar administratörsinloggning;
5. administratörslösenordet fungerar;
6. kartredigeraren öppnas;
7. rätt bakgrundskarta visas i redigeraren;
8. en textsparning fungerar;
9. en kartändring sparas;
10. sparningen syns som en ny version;
11. hjälptext och användarguide öppnas;
12. uppladdning och återöppning av bild fungerar.

När de grundläggande testerna är godkända kan administratören:

- skapa menyer och undermenyer;
- skriva berättelsetexter;
- rita punkter, linjer och områden;
- länka text till kartobjekt och vyer;
- lägga till logotyp, rubrikbild och knappbild;
- importera en tidigare export.

---

## Perspektiv 2: Origo finns men inte Origo Map Stories

I detta scenario ska den befintliga Origo-installationen behandlas som ett
separat system.

### Tillvägagångssätt

1. Identifiera ägaren till Origo-platsen och kom överens om:
   - vilka filer som får ändras;
   - vart pluginfiler ska placeras;
   - vilken URL API:t ska ha;
   - vilka proxyregler som får läggas till;
   - vem som ansvarar för CSP och CORS.
2. Skapa installationsrepository och lås produktrelease.
3. Skapa databas, miljöfil och innehålls-API-process.
4. Kopiera plugin- och redigerarfiler.
5. Lägg till de nödvändiga `index.html`- och `index.json`-ändringarna.
6. Lägg till proxyregler för `/api/` och `/content-files/`.
7. Utför publika röktester och funktionella tester.

### Ändra endast det som behövs

- Återanvänd den befintliga Origo-konfigurationen.
- Behåll befintliga kontroller, lager och stilar.
- Starta eller bygg inte om den befintliga webbservern i onödan.
- Kör innehålls-API:t som en separat tjänst eller container.
- Använd en separat databas även om samma databasvärd används.

### Filer att utgå från

Releasepaketets exempel:

```text
deployment/examples/existing-origo/index.html.snippet
deployment/examples/existing-origo/index.json.snippet
deployment/examples/existing-origo/nginx.conf.template
deployment/container/compose.example.yml
deployment/container/content-api.env.example
```

Exemplen är mallar. Kopiera och ersätt alla platshållare i
installationsrepositoryt eller leveranskonfigurationen.

---

## Perspektiv 3: Lägg till ytterligare en Origo Map Stories-instans

En ny instans ska behandlas som en separat applikation, även om den delar
server, domän eller Origo-distribution med en befintlig instans.

### 3.1 Skapa en ny instansdefinition

Dokumentera minst:

```text
Instansnamn
Produktversion
Publik URL
Sökväg
Kartkatalog
Pluginmapp
API-process/container
API-port eller internt tjänstnamn
Databasvärd och databasnamn
Databasanvändare
JWT_SECRET
ADMIN_PASSWORD
Tema och editor-konfiguration
```

### 3.2 Välj unik URL och sökväg

Exempel:

```text
Instans 1:
https://kartor.example.org/maps/berattelse-1/
PUBLIC_BASE_PATH=/maps/berattelse-1

Instans 2:
https://kartor.example.org/maps/berattelse-2/
PUBLIC_BASE_PATH=/maps/berattelse-2
```

Undvik att två instanser serveras från samma sökväg och skrivkatalog.

### 3.3 Skapa separat databas

Instanser får normalt inte dela databas. En gemensam databas innebär även
gemensamma:

- texter och menyer;
- kartlager och bilder;
- sajtkonfiguration;
- versionshistorik;
- publicerat och opublicerat innehåll.

Skapa i stället separata databaser:

```text
origo_map_stories_berattelse_1
origo_map_stories_berattelse_2
```

Samma databas bör endast delas om instanserna avsiktligt ska visa exakt samma
innehåll och driftas på samma produktversion.

### 3.4 Starta separat innehålls-API

Exempel med två containerlokala API-portar:

```text
Instans 1: oms-story-1-api, 127.0.0.1:3001
Instans 2: oms-story-2-api, 127.0.0.1:3002
```

Om containernätverk används kan instanserna i stället nås med olika
tjänstnamn på samma interna port.

Hemligheter ska vara unika:

```text
JWT_SECRET-instans-1  != JWT_SECRET-instans-2
ADMIN_PASSWORD-instans-1 != ADMIN_PASSWORD-instans-2
```

Byt av `JWT_SECRET` loggar ut alla befintliga administratörssessioner för den
instansen.

### 3.5 Skapa separata proxyregler

Logiskt nginx-exempel:

```nginx
location /maps/berattelse-1/api/ {
    proxy_pass http://127.0.0.1:3001/api/;
}

location /maps/berattelse-1/content-files/ {
    proxy_pass http://127.0.0.1:3001/content-files/;
}

location /maps/berattelse-2/api/ {
    proxy_pass http://127.0.0.1:3002/api/;
}

location /maps/berattelse-2/content-files/ {
    proxy_pass http://127.0.0.1:3002/content-files/;
}
```

Kontrollera att den nya sökvägen inte av misstag går till den gamla instansens
process.

### 3.6 Skapa separat kart- och editorkonfiguration

Den nya instansen behöver:

- egen `index.html`;
- egen `index.json`, eller en tydligt versionshanterad konfigurationsvariant;
- egen `editor-config.json`;
- eget tema vid behov;
- egna runtimevärden för basväg och API-adress;
- egen publik sökväg.

Pluginfiler kan tekniskt delas om båda instanserna är på exakt samma
produktversion. Separata kopior förenklar dock självständig uppgradering och
återställning.

### 3.7 Kopiera innehåll från en tidigare instans

Om den nya instansen ska starta med samma innehåll:

1. Exportera en version från den ursprungliga instansen via
   `Sajtkonfiguration → Versionshistorik`.
2. Skapa en tom databas för den nya instansen.
3. Importera ZIP-filen i den nya instansen.
4. Kontrollera menyer, text, bilder, kartlager och sajtkonfiguration.

En import skapar en ny version. ZIP-exporten ersätter inte databassäkerhetskopiering.

### 3.8 Verifiera instansisolering

Kontrollera särskilt:

- båda instansernas URL:er öppnas;
- varje `/api/version` visar rätt produktbuild;
- varje instans läser och skriver till sin egen databas;
- proxytrafiken går till rätt API;
- en ändring i den ena instansen inte visas i den andra;
- hemligheter och databasuppgifter inte återanvänds;
- säkerhetskopior och återställningsrutin skiljer mellan instanserna;
- en upgrade eller recreation av API 2 inte påverkar API 1.

---

# Säkerhet, drift och återställning

## Hemligheter

- `JWT_SECRET`, `ADMIN_PASSWORD` och lösenordet i `DATABASE_URL` är hemligheter.
- Spara inte dem i Git.
- Använd olika hemligheter per instans och miljö.
- Begränsa filrättigheter och driftkontonas åtkomst.
- Rotera hemligheter om de har exponerats.
- Använd HTTPS.

Origo Map Stories har en delad administratörsroll per instans. Alla med rätt
administratörslösenord kan ändra instansens innehåll.

Se [Security](security.md).

## Säkerhetskopiering

Allt innehåll ligger i databasen. Säkerhetskopiera databasen regelbundet,
exempelvis med:

```bash
pg_dump -Fc -d "$DATABASE_URL" -f /backup/origo_map_stories_$(date +%F).dump
```

ZIP-exporten från versionshanteringen är praktisk för flytt av en innehållsversion,
men ersätter inte en fullständig databassäkerhetskopia.

Dokumentera:

- backupintervall;
- lagringsplats;
- retention;
- vem som ansvarar;
- återställningstid;
- datum för senast verifierad återställning.

## Uppgradering

1. Läs `CHANGELOG.md` mellan nuvarande och ny version.
2. Ändra produktversion och kontrollsumma i installationsrepositoryt.
3. Hämta och verifiera releasen.
4. Säkerhetskopiera databasen och exportera innehållet.
5. Distribuera först till testmiljö.
6. Kör röktester och manuell kontroll.
7. Distribuera till produktion.
8. Bekräfta att `/api/version`, pluginfilens buildvärde och funktionella tester
   motsvarar den avsedda releasen.

Behåll den tidigare releasen och konfigurationen tills uppgraderingen är verifierad.

## Om den gamla versionen fortfarande visas

Kontrollera:

1. att filerna kopierats till exakt den katalog webbservern publicerar;
2. att pluginfilen hämtats med en cache-brytande URL;
3. att pluginmappen har `Cache-Control: no-cache`;
4. att API-imagen eller processen faktiskt byggts om och startats om;
5. att `BUILD_SHA` i `/api/version` stämmer;
6. att proxykonfigurationen lästs in eller laddats om;
7. att ingen gemensam proxy pekar på fel instans;
8. att containerns IP-adress eller servicenamn fortfarande går att lösa upp.

---

# Slutlig installationschecklista

## Förberedelser

- [ ] Ägare och driftansvariga är dokumenterade.
- [ ] Miljöer och URL:er är beslutade.
- [ ] Installationsmodell är beslutad.
- [ ] Installationsrepository är skapat.
- [ ] Origo-version och produktversion är dokumenterade.
- [ ] Produktens release och kontrollsumma är verifierade.

## Kart och plugin

- [ ] Pluginfilerna ligger i rätt publik mapp.
- [ ] Pluginets CSS, script, `img/` och `user-guide/` är tillgängliga.
- [ ] `index.html` laddar filerna i rätt ordning.
- [ ] `index.json` registrerar kontrollen `mapstories`.
- [ ] `editor.html`, `editor.js` och `editor-config.json` är installerade.
- [ ] Bakgrundskarta, center och zoom är korrekta.
- [ ] CSP och CORS är kontrollerade.

## API och databas

- [ ] PostgreSQL med PostGIS finns.
- [ ] Instansen har egen databas och databasanvändare.
- [ ] `JWT_SECRET` och `ADMIN_PASSWORD` är unika och hemliga.
- [ ] `NODE_ENV=production` är konfigurerat.
- [ ] `PUBLIC_BASE_PATH` stämmer med den publika sökvägen.
- [ ] API:t startar automatiskt och når databasen.
- [ ] Migreringar kördes utan fel vid första start.

## Webbserver

- [ ] `/api/` routas till rätt innehålls-API.
- [ ] `/content-files/` routas till rätt innehålls-API.
- [ ] Pluginmappen levereras med `Cache-Control: no-cache`.
- [ ] Uppladdningsgränsen medger avsedda bilder och importer.
- [ ] HTTPS är konfigurerat.
- [ ] Kontroller av rätt instans och version går genom publik URL.

## Funktionella tester

- [ ] Kartan öppnas.
- [ ] Pluginets knapp visas.
- [ ] API-versionen stämmer.
- [ ] `?admin` och inloggning fungerar.
- [ ] Kartredigeraren öppnas med rätt bakgrund.
- [ ] Text och kartgeometri kan sparas.
- [ ] Sparningen skapar ny version.
- [ ] Hjälptext och användarguide fungerar.
- [ ] Bild kan laddas upp och visas.

## Drift

- [ ] Databasbackup är schemalagd.
- [ ] Återställning har verifierats.
- [ ] Rollbackförfarande är dokumenterat.
- [ ] Kontaktvägar och driftansvar är dokumenterade.
- [ ] Tidigare release behålls tills deploymenten är verifierad.

---

# Relaterad dokumentation

- [Deployment](deployment.md)
- [Installation repositories](instances.md)
- [Configuration](configuration.md)
- [Security](security.md)
- [Release package layout](release-layout.md)
- [Container deployment](../deployment/container/README.md)
- [Deployment examples](../deployment/examples/README.md)
- [Instance repository template](../examples/instance-template/README.md)
- [Installation checklist](../examples/instance-template/CHECKLIST.md)
