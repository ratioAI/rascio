# 0008 Render statt Azure Container Apps

**Kontext:** [0007](0007-azure-container-apps.md) sah Azure Container Apps vor. Die Einrichtung braucht ein Azure-Konto mit Zahlungsdaten und wurde nie ausgeführt. Die APK aus den Releases zeigte deshalb auf eine Adresse im Heimnetz und war für andere nicht benutzbar.

**Entscheidung:**
- **Plattform:** Ein kostenloser Web Service bei Render in Frankfurt, gebaut aus dem `Dockerfile` dieses Repos. Die Einstellungen stehen in [`render.yaml`](../../render.yaml).
- **Adresse:** `rascio.fink-alexander.de` zeigt per CNAME auf den Dienst, das Zertifikat verwaltet Render.
- **App:** Die Standardadresse der App ist diese öffentliche Adresse. Für die Entwicklung lässt sie sich in den Einstellungen ändern.
- **Azure:** Der Ordner `infra/` und der Job `deploy` bleiben als vorbereiteter Weg im Repo, sind aber nicht in Betrieb.

**Folgen:**
- **Kosten:** 0 €, ohne hinterlegte Zahlungsdaten.
- **Kaltstart:** Ohne Anfragen schläft der Dienst nach 15 Minuten ein. Die erste Anfrage danach dauert bis zu einer Minute, deshalb wartet die App 75 Sekunden auf eine Antwort. Der Cache ist nach dem Aufwachen leer ([0004](0004-in-memory-cache.md)).
- **Deployment:** Der Dienst ist aus dem öffentlichen Repo angelegt, ohne Zugriff von Render auf das GitHub-Konto. Ein Merge auf `main` löst deshalb kein Deployment aus. Es wird im Render-Dashboard von Hand gestartet.
- **Rate-Limit:** Vor dem Dienst stehen Cloudflare und der Eingang von Render. Die API wertet den letzten Eintrag in `X-Forwarded-For` aus. Ob dort der Client oder ein Cloudflare-Knoten steht, ist nicht geprüft. Im zweiten Fall teilen sich die Clients eines Knotens ein Limit.
