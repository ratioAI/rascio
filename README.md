# Rascio

[![CI](https://github.com/ratioAI/rascio/actions/workflows/ci.yml/badge.svg)](https://github.com/ratioAI/rascio/actions/workflows/ci.yml)

**Lohnt es sich heute Nacht, rauszugehen?** Rascio bewertet den Nachthimmel an deinem Standort mit einer Zahl von 0 bis 100 und zeigt dazu einen Kalender mit Meteorschauern, Finsternissen und Raketenstarts.

Backend in ASP.NET Core, App in .NET MAUI, alles in C#.

**App herunterladen:** [neueste APK für Android](https://github.com/ratioAI/rascio/releases/latest)

## Der Score

Pro Stunde, alle Faktoren zwischen 0 und 1:

```
S = 100 · D · W · (0,35·M + 0,25·L + 0,25·T + 0,15·F)
```

| Faktor | Bedeutung |
| --- | --- |
| D | Dunkelheit: Sonnenhöhe −12° bis −18° (Sommer: −6° bis −12°) |
| W | Wolken: tief 100 %, mittel 80 %, hoch 50 % gewichtet |
| M | Mond: beleuchteter Anteil × Sichtbarkeit über dem Horizont |
| L | Lichtverschmutzung: Bortle 1 → 1,0 bis Bortle 9 → 0,1 |
| T | Seeing und Transparenz (7Timer-Skala 1–8) |
| F | Abzug für Luftfeuchte über 85 % und Wind über 25 km/h |

Dunkelheit und Wolken wirken als Sperre: eine bewölkte Nacht kann nie gut sein. Der Nacht-Score ist das beste zusammenhängende 2-Stunden-Fenster. Zu jedem Score gibt es einen Satz Begründung, der den größten Verlust nennt. Die Gewichte stehen in `appsettings.json`.

## Projektstruktur

```
src/Rascio.Contracts        DTOs, gemeinsam für API, App und Web
src/Rascio.Domain           Score-Berechnung, reine Logik ohne Abhängigkeiten
src/Rascio.Infrastructure   Open-Meteo, 7Timer, Astronomy Engine, Cache
src/Rascio.Api              ASP.NET Core Web API
src/Rascio.App.Core         App-Logik ohne MAUI: ViewModels, API-Client, Ortswahl
src/Rascio.App              .NET MAUI App (Android)
infra                       Azure Container Apps als Bicep (vorbereitet, nicht in Betrieb)
render.yaml                 Einstellungen des Dienstes bei Render
tests/Rascio.Domain.Tests           Score-Engine, Rasterzellen, Forecast
tests/Rascio.Infrastructure.Tests   Himmelsberechnung, API-Clients, Cache
tests/Rascio.Api.IntegrationTests   Endpunkte mit simulierten Quellen
tests/Rascio.App.Core.Tests         ViewModels und API-Client der App
```

## Schnellstart

```bash
docker compose up --build
curl http://localhost:8080/health
```

Ohne Docker:

```bash
dotnet test
dotnet run --project src/Rascio.Api
```

## App

Fünf Seiten: **Heute** (Score-Ring, bestes Fenster, „Warum 88?“ mit den sechs Faktoren, Stundenverlauf mit hervorgehobenem Fenster), **Woche** (7 Nächte mit Mini-Verlauf, beste markiert), **Kalender** (Mond, Finsternisse, Meteore, Planeten, Raketenstarts mit Typ-Farben, Filter und Erinnerungs-Glocke), **Orte** (GPS oder gespeicherte Orte mit eigener Bortle-Klasse) und **Mehr** (Einstellungen).

Die Logik steckt in `Rascio.App.Core` und ist ohne Gerät testbar; `Rascio.App` enthält nur Seiten und Plattformdienste. Bei jedem Push auf `main` baut GitHub Actions die APK und veröffentlicht sie als Release.

**Erinnerungen** laufen komplett auf dem Handy: `ReminderService` in `Rascio.App.Core` entscheidet über Zeitpunkt und Text (30 Minuten vorher, bei Meteorschauern am Vorabend um 21 Uhr), Android plant sie mit dem `AlarmManager`. Verschobene Raketenstarts werden beim nächsten Laden nachgezogen, nach einem Neustart plant ein Boot-Receiver alles neu.

**Mit der API verbinden:** Die App nutzt ohne Zutun die öffentliche API. Für die Entwicklung auf dem PC `docker compose up` starten und in der App unter *Einstellungen* die IP des PCs im WLAN eintragen, z. B. `http://192.168.0.10:8080`. Das geht nur mit einem Debug-Build, Release-Builds verbinden sich ausschließlich per https. Ein leeres Feld stellt die öffentliche Adresse wieder her.

### Screenshots

<p>
  <img src="docs/screenshots/heute.png" width="250" alt="Heute Nacht: Score 88 mit Ring, Faktoren und Stundenverlauf">
  <img src="docs/screenshots/woche.png" width="250" alt="Die nächsten Nächte mit Mini-Verlauf pro Nacht">
  <img src="docs/screenshots/kalender.png" width="250" alt="Weltraum-Kalender mit Raketenstarts und Geminiden">
</p>

Aufgenommen am 9. Dezember 2026 im Android-Emulator mit Live-Daten für den Calar Alto (Spanien, Bortle 2).

## Endpunkte

Die API läuft öffentlich unter `https://rascio.fink-alexander.de`, die interaktive Doku unter [`/scalar`](https://rascio.fink-alexander.de/scalar) (OpenAPI-Dokument unter `/openapi/v1.json`). Ohne Anfragen schläft der Dienst ein, die erste Antwort danach kann bis zu einer Minute dauern.

| Methode | Pfad | Antwort |
| --- | --- | --- |
| GET | `/api/v1/score?lat=&lon=&bortle=` | Nacht-Score für heute Nacht mit Stundenverlauf und Begründung |
| GET | `/api/v1/score/week?lat=&lon=&bortle=` | die nächsten 7 Nächte als Kurzfassung mit Stunden-Scores |
| GET | `/api/v1/events?from=&to=&types=` | Weltraum-Kalender, Standard: die nächsten 90 Tage |
| POST | `/api/v1/score/preview` | Score aus selbst gelieferten Bedingungen, ohne externe Quellen |
| GET | `/health` | Zustand der API |

`bortle` ist optional (Standard 4). Alle Zeiten sind UTC. Pro IP-Adresse sind 60 Anfragen pro Minute erlaubt (`RateLimiting:PermitPerMinute`), darüber antwortet die API mit 429.

```bash
curl "http://localhost:8080/api/v1/score?lat=51.34&lon=12.37&bortle=4"
```

## Datenquellen

| Quelle | Liefert | Bei Ausfall |
| --- | --- | --- |
| [Open-Meteo](https://open-meteo.com) | Wolken (tief/mittel/hoch), Luftfeuchte, Wind | API antwortet mit 503 |
| [7Timer! ASTRO](https://www.7timer.info) | Seeing und Transparenz | Score rechnet neutral weiter, `seeingAvailable: false` |
| [Astronomy Engine](https://github.com/cosinekitty/astronomy) | Sonnen- und Mondhöhe, Mondphase, Nachtfenster, Finsternisse, Oppositionen, Jahreszeiten | läuft lokal, kein Ausfall möglich |
| [Launch Library 2](https://thespacedevs.com/llapi) | Raketenstarts | Kalender ohne Starts, `launchesAvailable: false` |
| Katalog der [IMO](https://www.imo.net) | die großen Meteorschauer | fest im Code, kein Ausfall möglich |

Jede Quelle ist mit Polly abgesichert: Timeout pro Versuch, Wiederholversuche mit Backoff und Circuit Breaker. Launch Library wird wegen des knappen Limits höchstens einmal erneut gefragt.

Abfragen laufen pro Rasterzelle von 0,1° (etwa 11 km): Nutzer in der Nähe teilen sich eine Abfrage, und der genaue Standort wird nie verwendet. Wetter wird 1 Stunde gecacht, Seeing 3 Stunden, Raketenstarts 30 Minuten (Launch Library erlaubt ohne Key nur 15 Anfragen pro Stunde).

Beispiel: Score für selbst gelieferte Bedingungen berechnen

```bash
curl -X POST http://localhost:8080/api/v1/score/preview \
  -H "Content-Type: application/json" \
  -d '{"bortle":4,"hours":[{"time":"2026-12-09T23:00:00Z","sunAltitude":-30,"moonAltitude":-10,"moonIllumination":0,"cloudLow":0,"cloudMid":0,"cloudHigh":0,"humidity":60,"windKmh":5,"seeing":2,"transparency":2}]}'
```

## Architekturentscheidungen

Die wichtigsten Entscheidungen sind kurz begründet in [docs/adr](docs/adr/README.md): Monolith, Rasterzellen, lokale Astronomie, Cache, lokale Erinnerungen, durchgehend C#, Hosting bei Render.

## Stand

- [x] Phase 1 – Fundament: Solution, Score-Engine mit Tests, Docker Compose, CI
- [x] Phase 2 – Score-API: Open-Meteo, 7Timer, Astronomy Engine, Caching
- [x] Phase 2b – OpenAPI-Doku mit Scalar, Polly-Wiederholversuche, Architekturentscheidungen
- [ ] Phase 2c – Deployment auf VPS mit HTTPS
- [x] Phase 3 – App-MVP in .NET MAUI (Android)
- [x] Phase 4a – Weltraum-Kalender in API und App
- [x] Phase 4b – Erinnerungen an Kalender-Ereignisse (lokal, ohne Server)
- [ ] Phase 4c – Gute-Nacht-Alarm per Push (braucht einen Zeitplaner und Firebase)
- [x] Phase 5a – Feinschliff der App: Score-Ring, Faktoren, Stundenverlauf, Tab-Icons, aufgeräumter Kalender
- [ ] Phase 5b – Web-Demo und Widget
