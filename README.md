# Rascio

[![CI](https://github.com/ratioAI/Rascio/actions/workflows/ci.yml/badge.svg)](https://github.com/ratioAI/Rascio/actions/workflows/ci.yml)

**Lohnt es sich heute Nacht, rauszugehen?** Rascio bewertet den Nachthimmel an deinem Standort mit einer Zahl von 0 bis 100 und zeigt dazu einen Kalender mit Meteorschauern, Finsternissen und Raketenstarts.

Backend in ASP.NET Core, App in .NET MAUI, alles in C#.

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
src/Rascio.Infrastructure   Datenbank und externe APIs (ab Phase 2)
src/Rascio.Api              ASP.NET Core Web API
tests/Rascio.Domain.Tests   Unit- und Golden-Tests der Score-Engine
tests/Rascio.Api.IntegrationTests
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

Beispiel: Score für selbst gelieferte Bedingungen berechnen

```bash
curl -X POST http://localhost:8080/api/v1/score/preview \
  -H "Content-Type: application/json" \
  -d '{"bortle":4,"hours":[{"time":"2026-12-09T23:00:00Z","sunAltitude":-30,"moonAltitude":-10,"moonIllumination":0,"cloudLow":0,"cloudMid":0,"cloudHigh":0,"humidity":60,"windKmh":5,"seeing":2,"transparency":2}]}'
```

## Stand

- [x] Phase 1 – Fundament: Solution, Score-Engine mit Tests, Docker Compose, CI
- [ ] Phase 2 – Score-API: Open-Meteo, 7Timer, Astronomy Engine, Caching, Deployment
- [ ] Phase 3 – App-MVP in .NET MAUI
- [ ] Phase 4 – Weltraum-Kalender und Push-Benachrichtigungen
- [ ] Phase 5 – Web-Demo, Widget, Feinschliff
