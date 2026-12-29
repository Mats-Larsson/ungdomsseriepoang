# Ungdomsseriepoäng

Ungdomsseriepoäng är en applikation som beräknar och presenterar klubbarnas poäng i Stockholms
orienteringsförbunds ungdomsserie. Applikationen hämtar data från det tävlingsadministrativa systemet, direkt eller indirekt, och presenterar aktuell ställning som en webbsida. Denna sida kan användas av speaker och även visas för publiken.

För närvarande stöds koppling till:


| <div style="width:100px">Datakälla</div> | Beskrivning                                                                                                                                                                                                              |
|------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| MeOS                                     | Automat i MeOS skickar data till denna applikation med HTTP-POST                                                                                                                                                         |
| OLA med MySQL                            | Data hämtas direkt från MySQL-databasen. Ännu inget stöd för den inbyggda databasen.                                                                                                                                     |
| Liveresultat                             | Data hämtas från http://liveresultat.orientering.se. Detta kräver att:<br/>- Resultat publiceras till Liveresultat<br/>- Datorn där denna applikation körs måste ha tillgång till internet.                              |
| XML-resultat                             | IOF resultatfil i XML-format som sparas till katalog. Applikationen detekterar nya filer och läser in dessa. OLA och MeOS kan skapa dessa filer. Det är samma format som används för att publicera resultat till Eventor |
| Eventor                                  | Data hämtas från Eventor via API. Kräver API-nyckel för organisationen och tävlingens EventId i Eventor.                                                                                                                 |

Poängen beräknas enligt instruktioner på:
[https://www.orientering.se/stockholm/utvecklingsmiljon/ungdom/ungdomsserien/arrangorsanvisningar-for-ungdomsserien/]()
Här beskrivs två metoder för poängberäkning: en för finalen och en för övriga deltävlingar. Applikationen stöder båda.

Applikationen startas och konfigureras från kommandoraden. T.ex.

```
usp --source Meos --pointscalc Normal
```

Presentationen sker via en webbserver i applikationen. Aktuell ställning visas på en eller flera webbläsare. Utseendet ställs in i inställningsdialogen längst ner på sidan (scrolla ner under resultaten), eller direkt via URL-en. T.ex.
[http://localhost:8880/?columns=1&textsize=150]()
För publikskärm modifieras inställningarna tills det ser "snyggt" ut.

För speaker finns ett läge som ger mer information:
[http://localhost:8880/?verbose]()

## Installation

Ungdomsseriepoäng är byggd för att köras på Windows 64-bit. Borde även fungera på Linux om man bygger från källkoden, men det är inte testat.

### 1. Ladda ner och packa upp

Ladda ner `publish.zip` från senaste releasen
och packa upp den till en folder.

Applikationen körs från denna folder.

### 2.  Testa installation och konfigurera brandväggen.

Starta en kommandoprompt och sätt aktuell folder enligt ovan. Starta applikationen med

```
usp
```

För att stanna applikationen tryck `Ctrl-C`
Första gången man startar applikationen får man en fråga om att öppna i brandväggen. Om man vill komma åt webbsidan från andra datorer än denna måste man tillåta öppning av brandväggen. Det går också att senare gå in i Windows brandväggsinställningar och göra detta manuellt, men det är krångligare.

När applikationen startas utan parametrar startas automatiskt en simulering av en tävling där resultaten uppdateras. Denna kan ses på:
[http://localhost:8880/]()

## Inställningar

### Applikationen

När applikationen startas konfigureras den från kommandoraden. För att se de alternativ som finns kör:

```
usp --help
```

Det kan finnas fler än i detta dokument om jag slarvat med att uppdatera dokumentationen,

#### Generella alternativ


| <div style="width:150px">Alternativ</div> | Beskrivning                                                                                                                                                                                                                                                                                         | Arg                                                                | Default   |
|-------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------|-----------|
| `-s, --source <arg>`                      | Väljer från vilken källa data ska tas. Simulatorn är inbyggd, men för övriga krävs ytterligare konfiguration.                                                                                                                                                                                       | Simulator<br/>Meos<br/>Ola<br/>Liveresultat<br/>IofXml<br/>Eventor | Simulator |
| `-l, --listenerport <arg>`                | Väljer vilken port webbservern ska lyssna på.                                                                                                                                                                                                                                                       | (Heltal)                                                           | 8880      |
| `--refreshseconds <arg>`                  | Antal sekunder mellan uppdateringar av data och webbsidan. Med Meos uppdateras webbsidan med detta intervall oberoende av hur ofta MeOS skickar data.                                                                                                                                                                                                                                                  | (Heltal)                                                           | 10        |
| `--logdir <arg>`                          | Katalog där loggfilen `usp-yyyyMMdd.log` skrivs (en fil per dag). Katalogen skapas om den inte finns.                                                                                                                                                                                                              | (Sökväg)                                                           | Samma som usp.exe|
| `--teams <arg>`                           | Sätter vilka klubbar som poäng ska presenteras för och, för finalen, vilka poäng klubbarna har från tidigare tävlingar. Om filen inte finns kommer alla klubbar som deltar få poäng och dessa räknas från noll.                                                                                     | Sökväg till CSV-fil                                                | Teams.csv |
| `--pointscalc <arg>`                      | Väljer hur poängberäkningen ska ske. Det är olika regler för finalen och de övriga tävlingarna.                                                                                                                                                                                                     | Normal<br/>Final                                                   | Final     |
| `--maxpatrolinterval <arg>`               | Patrull detekteras automatisk när flera löpare i en klass är från samma klubb och har samma starttid. Vid startsstämpling kan inte löparna få exakt samma starttid. Denna parameter anger hur många sekunder tiderna får skilja och ändå räknas som patrull                                         | (Heltal)                                                           | 10        |
| `--maxlatestart <arg>`                    | Om man har on-line check kopplat till TA-systemet kan man använda denna parameter för att räkna löpare som har status 'Ej aktiverade' som 'Ej start' om de inte har checkat angivet antal minuter efter sin lottade starttid. T.ex. 5 minuter. Detta gäller endast så länge status är ej aktiverad. | (Heltal)                                                           | 1000      |
| `--include <arg>`                         | Klasser som ska räknas trots att de inte ingår enligt standardregeln. Flera klasser separeras med mellanslag.                                                                                                                                                                                       | (Klassnamn)                                                        |           |
| `--exclude <arg>`                         | Klasser som inte ska räknas trots att de ingår enligt standardregeln. Flera klasser separeras med mellanslag.                                                                                                                                                                                       | (Klassnamn)                                                        |           |

Standardregeln räknar klasserna H10, H12, H14, H16, D10, D12, D14, D16, U1–U4 och Insk (inklusive varianter som t.ex. "H12 Kort").

Med `--teams <filnamn>` gör man 2 inställningar. Dels begränsas de klubbar som ska ingå i poängberäkningen och dels
anges de grund poäng som ska användas i finalen. Filen är en vanlig textfil. T.ex.:

```
OK Höjden,342
Sänkan OK,123
IFK Granen,92
Sankmarkens IF,0
```

Klubbarna måste vara stavade exakt som i TA-systemet.

#### Simulator-alternativ

Simulatorn startar automatiskt när applikationen startas. Följande inställningar finns för att modifiera simuleringen.


| <div style="width:150px">Alternativ</div> | Beskrivning                                           | Arg      | Default |
|-------------------------------------------|-------------------------------------------------------|----------|---------|
| `--speed <arg>`                           | Hastighet på simuleringen. Antal gånger snabbare.     | (Heltal) | 10      |
| `--numteams <arg>`                        | Antal klubbar som ska ingå i simuleringen. Max är 27. | (Heltal) | 27      |

#### MeOS-alternativ

`--listenerport <arg>` påverkar även till vilken port MeOS ska skicka resultaten.

| <div style="width:150px">Alternativ</div> | Beskrivning                                                                                                                                                                                           | Arg | Default |
|-------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----|---------|
| `--logposts`                              | Sparar innehållet i varje inkommande POST till en fil i katalogen `posts` bredvid usp.exe. Filen namnges efter datum och tid då den kom, t.ex. `2026-09-27_14.05.09.123.xml`. Används för felsökning. |     | Av      |
| `--meossim`                               | Spelar upp de MeOS-poster som spelades in vid finalen 2026-10-04 genom att posta dem till `/meos`. Kräver `--source meos`. |     | Av      |
| `--meossimspeed <arg>`                    | Hastighet på uppspelningen med `--meossim`. Antal gånger snabbare än originalet. | (Heltal) | 10      |

Börja med att start applikationen. T.ex.;

```
usp --source meos
```

Surfa in på http://localhost:8880. En sida utan resultat visas.
![doc/img_1.png](doc/img_1.png)

Enklast är att köra MeOS på samma dator. Koppla upp MeOS mot databasen och öppna tävlingen. Under automater skapa en
"Resultat online" automat. URL ska vara http://localhost:8880/meos och `Packa stora filer (ZIP)` ska inte vara valt.

![doc/img.png](doc/img.png)

Kontroller behöver inte markeras.

Starta sedan automaten webbsidan kommer då att uppdateras
![doc/img_3.png](doc/img_3.png)

OBS! Om man stannar och sedan startar om applikationen, måste automaten i MeOS startas om.
MeOS skickar allt när den startar därefter endast förändringar.

#### OLA-alternativ

När man använder OLA som datakälla läser applikationen direkt från MySQL-database. Följande alternativ anger var databasen finns och inloggning till denna.


| <div style="width:150px">Alternativ</div> | Beskrivning                                                                                                                                                      | Arg                    | Default   |
|-------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------------|-----------|
| `-h, --host <arg>`                        | IP-adress eller namn på servern som databasen finns på                                                                                                           | (IP-adress)<br/>(namn) | localhost |
| `-P, --port <arg>`                        | Port som databasen lyssnar på. Default är MySQLs standardport                                                                                                    | (Heltal)               | 3306      |
| `-D, --database <arg>`                    | Namn på MySQL databas                                                                                                                                            | (Text)                 |           |
| `-u, --user <arg>`                        | MySQL användarnamn                                                                                                                                               | (Text)                 |           |
| `-p, --password <arg>`                    | MySQL lösenord                                                                                                                                                   | (Text)                 |           |
| `-e, --eventid <arg>`                     | Etapp-id för tävlingen i OLA. Öppna tävlingen i OLA och gå till Tävling -> Tävlingsuppgifter -> Etapper. Välj etapp till vänster och läs av Etapp-id till höger. | (Heltal)               | 1         |

#### Liveresultat-alternativ


| <div style="width:150px">Alternativ</div> | Beskrivning                                                                                                            | Arg      | Default |
| ----------------------------------------- | ---------------------------------------------------------------------------------------------------------------------- | -------- | ------- |
| `-L, --liveresultatid <arg>`              | CompetitionId för tävlingen i Liveresultat. Se t.ex. https://liveresultat.orientering.se/adm/editComp.php?compid=27215 | (Heltal) | 0       |

#### IofXml-alternativ


| <div style="width:150px">Alternativ</div> | Beskrivning                                   | Arg      | Default |
| ----------------------------------------- | --------------------------------------------- | -------- | ------- |
| `-d, --dir <arg>`                         | Katalog som IOF XML-resultatfiler läses från. | (Sökväg) | .       |

#### Eventor-alternativ


| <div style="width:150px">Alternativ</div> | Beskrivning                    | Arg      | Default |
| ----------------------------------------- | ------------------------------ | -------- | ------- |
| `-a, --apikey <arg>`                      | API-nyckel för organisationen. | (Text)   |         |
| `-E, --eventoreventId <arg>`              | Tävlingens EventId i Eventor.  | (Heltal) | 0       |

API-nyckeln ska inte checkas in. Om `--apikey` inte anges läses den från konfigurationen `Eventor:ApiKey`:

- Vid utveckling (Development) från User Secrets: `dotnet user-secrets set "Eventor:ApiKey" <nyckel> --project Usp`
- Annars från miljövariabeln `Eventor__ApiKey`

### Webbsidan

Efter det att applikationen startat (usp), surfar man in på:

```
http://localhost:8880
```

Detta gäller för samma dator som applikationen kör på. Om man kör från annan dator får man ange ip-adressen. T.ex.:

```
http://1.2.3.4:8880
```

Utseendet styrs från inställningsdialogen längst ner på sidan. Scrolla ner under resultaten för att se den.
Välj antal kolumner, textstorlek och om detaljerad information ska visas, och tryck `OK`. `Avbryt` återställer
fälten till de inställningar som används. Inställningarna sparas i URL-en, så sidan ser likadan ut efter en
omladdning och URL-en kan kopieras till andra webbläsare.

I kolumnen Trend visar pilarna om ett lag har gått upp eller ner i placering.
Om nya resultat kommer in utan att placeringarna ändras försvinner pilarna.

![doc/img_4.png](doc/img_4.png)

Inställningarna kan också anges direkt i URL-en. För att få större text och 3 kolumner använd:

```
http://localhost:8880?TextSize=120&Columns=3
```

Följande parametrar kan användas:


| <div style="width:150px">Alternativ</div> | Beskrivning                                                      | Arg                  | Default |
|-------------------------------------------|------------------------------------------------------------------|----------------------|---------|
| `TextSize=nnn`                            | Ställer storleken på texten i resultatlistan                     | % av standardstorlek | 100     |
| `Columns=nn`                              | Antalet kolumner i resultattabellen                              | antal                | 2       |
| `Verbose=true`                            | Visar mer information i resultattabellen. Lämpligt för speakern. | true/false           | false   |

#### Aktuell ställning till fil

För att exportera aktuell ställning till CSV-fil, använd knapparna `Lag (CSV)` och `Deltagare (CSV)` i
inställningsdialogen, eller mata in nedanstående i webbläsaren så laddas filen ner till datorn.

Ladda ner poäng per klubb:

```
http://localhost:8880/teams
```

Ladda ner poäng per deltagare:

```
http://localhost:8880/participants
```
