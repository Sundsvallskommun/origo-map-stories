# Bygga menyer

[Till innehållet](README.md)

Menyerna bestämmer vad som finns i panelen. En **meny** är en rubrik i
panelen, och varje meny har en eller flera **undermenyer**. Det är
undermenyerna man klickar på, och varje undermeny har en egen text och ett eget
kartlager.

## Öppna Sajtkonfiguration

1. Logga in och klicka på knappen för kartinnehåll.
2. Klicka på **⚙** till höger om menypanelens rubrik.
3. Fliken **Menyer** är vald.

![Fliken Menyer i Sajtkonfiguration](img/sajtkonfig-menyer.png)

## Lägga till

- **+ Lägg till meny** längst ned skapar en ny meny. Skriv dess namn i rutan.
- **+ Lägg till undermeny** under en meny skapar en undermeny. Skriv dess namn.

När du sparar får varje ny undermeny en tom text och ett tomt kartlager. Fyll
dem sedan, se [Skriva och redigera text](skriva-text.md) och
[Rita i kartan](rita-i-kartan.md).

En undermeny utan namn sparas inte, och inte heller en meny som saknar både
namn och undermenyer.

## Ändra ordning och namn

- **▲** och **▼** flyttar en meny eller en undermeny upp eller ned.
- Byt namn genom att skriva i rutan. Text och kartlager följer med.

Pilen längst ned i texten följer samma ordning, så ordningen här är också
läsordningen.

Det går inte att flytta en undermeny till en annan meny. Skapa i stället en ny
undermeny där den ska vara, kopiera över texten och ta bort den gamla. Det som
är ritat i kartan följer inte med och måste ritas igen.

## Ta bort

**✕** tar bort en meny med alla dess undermenyer, eller en enskild undermeny.

När du sparar försvinner de borttagna undermenyernas text och kartlager. De
finns kvar i tidigare versioner, så du kan få tillbaka dem genom att återställa
en version, se [Versioner](versioner.md). Tänk på att en återställning gäller
allt innehåll.

## Spara

| Knapp | Gör |
|---|---|
| **Spara** | Sparar. Fönstret är kvar öppet. |
| **Spara och stäng** | Sparar och stänger fönstret. |
| **Avbryt**, **✕** uppe till höger eller Esc | Stänger utan att spara. Har du ändrat något får du frågan om du vill avbryta utan att spara. |

Ändringarna syns i panelen så fort du har sparat.

Har någon annan sparat Sajtkonfiguration efter att du öppnade den får du
meddelandet *Någon annan har sparat konfigurationen under tiden*. Dina
ändringar sparas då inte. Anteckna dem, stäng och öppna Sajtkonfiguration igen
och gör om dem.
