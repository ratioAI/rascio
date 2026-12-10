# 0007 Azure Container Apps statt eigenem Server

**Status:** abgelöst durch [0008](0008-render-statt-azure.md). Die Einrichtung wurde vorbereitet, aber nie ausgeführt.

**Kontext:** Die API soll öffentlich unter HTTPS erreichbar sein, damit die APK ohne eigenen Rechner funktioniert. Zur Wahl standen ein eigener Server (etwa Hetzner mit Docker und Caddy), Betrieb zu Hause und Azure Container Apps.

**Entscheidung:**
- **Plattform:** Azure Container Apps in Frankfurt (Germany West Central), weil Azure in den Lebenslauf des Entwicklers passt.
- **Infrastruktur:** steht als Bicep in [`infra/`](../../infra/README.md).
- **Deployment:** GitHub Actions spielt jedes neue Image per OIDC ein, ohne gespeichertes Passwort.
- **Skalierung:** auf null, höchstens eine Instanz, weil der Cache im Arbeitsspeicher liegt ([0004](0004-in-memory-cache.md)).
- **Adresse:** `rascio.fink-alexander.de` mit kostenlosem, von Azure verwaltetem Zertifikat.
- **Rate-Limit:** Hinter dem Azure-Eingang wertet die API `X-Forwarded-For` aus, damit das Limit pro Client gilt.

**Folgen:**
- **Kosten:** Im normalen Betrieb 0 €, weil alles im monatlichen Gratiskontingent bleibt.
- **Kaltstart:** Die erste Anfrage nach einer Pause braucht einige Sekunden, und der Cache ist danach leer.
- **Dauerbetrieb:** Soll die API dauerhaft laufen, reicht `minReplicas: 1` in `infra/app.bicep`. Dann entstehen laufende Kosten.
- **Gute-Nacht-Alarm:** Eine auf null skalierte App kann den Alarm (Phase 4c) nicht selbst auslösen. Dafür braucht es später einen Zeitplaner, etwa einen Container Apps Job.
