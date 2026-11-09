# Versioner: ångra, exportera och importera

[Till innehållet](README.md)

Varje gång någon sparar en text, ett kartlager, menyerna eller en bild skapas
en ny version av **allt** innehåll. Fliken **Versionshistorik** i
Sajtkonfiguration visar alla versioner. Öppna Sajtkonfiguration med **⚙** till
höger om menypanelens rubrik.

![Fliken Versionshistorik](img/sajtkonfig-versioner.png)

## Listan

| Kolumn | Visar |
|---|---|
| Version | Versionens nummer. Den som används just nu är märkt **Aktuell**. |
| Datum/tid | När versionen skapades |
| Typ | *Sparad*, *Återställd*, *Importerad* eller *Migrering* (skapad vid en uppgradering) |
| Beskrivning | Vad som ändrades, till exempel *Sparade text: Bostäder › Idag* |
| Storlek | Hur mycket innehållet tar |

Allt i den här fliken händer direkt när du klickar och bekräftar. Därför finns
inga knappar för att spara här.

## Ångra: återställa en version

1. Klicka på **Återställ** på den version du vill gå tillbaka till.
2. Bekräfta.

Den gamla versionen blir en ny aktuell version. Den version som var aktuell
finns kvar i listan, så du kan ångra återställningen på samma sätt.

En återställning gäller **allt** innehåll: alla texter, kartlager, menyer och
bilder. Har andra ändrat i andra texter efter den version du återställer,
försvinner även deras ändringar ur den aktuella versionen. Gäller ditt misstag
bara en text kan det vara enklare att rätta texten för hand.

Har du osparade ändringar i de andra flikarna försvinner de när du återställer.

## Exportera

- **Exportera aktuell** laddar ned den aktuella versionen som en zip-fil.
- **Exportera** på en rad laddar ned just den versionen.

Zip-filen innehåller allt innehåll i versionen. Den är bra att ha som extra
kopia och kan importeras i en annan installation av kartan, till exempel från
en testkarta till den riktiga.

## Importera

1. Klicka på **Importera version…** och välj en zip-fil som har exporterats
   härifrån eller från en annan installation.
2. Bekräfta.

Innehållet blir en ny aktuell version. Den version som var aktuell finns kvar i
listan.

## Radera en version

**✕** på en rad raderar versionen för alltid. Den aktuella versionen går inte
att radera. Radera bara versioner du är säker på att ingen behöver.
