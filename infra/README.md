# Rascio-API auf Azure einrichten

**Nicht in Betrieb.** Die API läuft bei Render, siehe [ADR 0008](../docs/adr/0008-render-statt-azure.md). Dieser Ordner beschreibt den vorbereiteten Weg über Azure Container Apps. Die Adresse `rascio.fink-alexander.de` zeigt auf Render.

Geplant war der Betrieb auf Azure Container Apps unter `https://rascio.fink-alexander.de`. Begründung und Folgen stehen in [ADR 0007](../docs/adr/0007-azure-container-apps.md).

| Datei | Zweck |
| --- | --- |
| [`main.bicep`](main.bicep) | Log Analytics, Container-App-Umgebung, verwaltetes Zertifikat |
| [`app.bicep`](app.bicep) | Die Container App: Image, Größe, Skalierung auf null, Health-Probes |
| [`../.github/workflows/infra.yml`](../.github/workflows/infra.yml) | Spielt die Bicep-Dateien ein, nur per Hand |
| [`../.github/workflows/ci.yml`](../.github/workflows/ci.yml), Job `deploy` | Bringt nach jedem Merge auf `main` das neue Image live |

Die Anmeldung bei Azure läuft per OIDC: GitHub weist sich bei jedem Lauf mit einem kurzlebigen Token aus, nirgends ist ein Passwort gespeichert.

## Einmalige Einrichtung

**Voraussetzung:** Der PR mit diesem Ordner ist gemergt, und die CI auf `main` ist grün. Der Job `deploy` wird dabei übersprungen, solange die Variablen aus Schritt 4 fehlen.

Die Schritte 4 bis 6 am besten in einem Rutsch erledigen: Sobald die Variablen gesetzt sind, versucht jeder Push auf `main` ein Deployment. Bis Schritt 6 die App angelegt hat, schlägt der Job `deploy` dann fehl. Das schadet nichts, ist aber rot.

Die Befehle laufen in der **Azure Cloud Shell**: im [Azure-Portal](https://portal.azure.com) oben rechts auf das Symbol `>_` klicken und **Bash** wählen. Installieren musst du nichts.
- Beim ersten Start fragt die Cloud Shell nach Speicher. **Kein Speicherkonto erforderlich** wählen: Ein Speicherkonto kostet ein paar Cent im Monat und wird hier nicht gebraucht.
- Nach 20 Minuten ohne Eingabe beendet sich die Cloud Shell, und gesetzte Variablen wie `$APP_ID` sind weg. Wie du sie zurückholst, steht in Schritt 4.

### 1. Azure-Konto und Ressourcenanbieter

Ein Azure-Konto mit Abonnement **„Pay-As-You-Go“** (nutzungsbasierte Bezahlung) anlegen.
- Das kostenlose Azure-Konto taugt nur als Einstieg: Nach 30 Tagen oder verbrauchtem Startguthaben wird es deaktiviert, und die API geht offline, wenn du es nicht im Portal auf „Pay-As-You-Go“ umstellst.
- Das Umstellen kostet nichts. Die monatlichen Gratiskontingente für Container Apps und Log Analytics gelten weiter, deshalb bleibt die Rechnung bei 0 €.

Dann in der Cloud Shell:

```bash
az provider register --namespace Microsoft.App
az provider register --namespace Microsoft.OperationalInsights
```

Die Registrierung dauert ein, zwei Minuten. Prüfen, bis beide `Registered` melden:

```bash
az provider show --namespace Microsoft.App --query registrationState -o tsv
az provider show --namespace Microsoft.OperationalInsights --query registrationState -o tsv
```

### 2. Budget-Warnung bei 5 €

Im Portal oben nach **Budgets** suchen → **Hinzufügen** → Bereich: dein Abonnement → Betrag `5` → Warnungen bei 80 % und 100 % an deine E-Mail-Adresse.

Ein Budget stoppt nichts, es warnt nur. Im normalen Betrieb bleibt die Rechnung bei 0 €.

### 3. Ressourcengruppe und Zugang für GitHub

```bash
az group create --name rg-rascio --location germanywestcentral

# App-Registrierung, unter der GitHub Actions sich anmeldet
APP_ID=$(az ad app create --display-name github-rascio-deploy --query appId -o tsv)
SP_ID=$(az ad sp create --id "$APP_ID" --query id -o tsv)

# Vertrauen nur für Läufe auf main in ratioAI/rascio (genau so geschrieben wie auf GitHub)
az ad app federated-credential create --id "$APP_ID" --parameters '{
  "name": "github-main",
  "issuer": "https://token.actions.githubusercontent.com",
  "subject": "repo:ratioAI/rascio:ref:refs/heads/main",
  "audiences": ["api://AzureADTokenExchange"]
}'

# Rechte nur auf die Ressourcengruppe, nicht aufs ganze Abonnement
az role assignment create --assignee-object-id "$SP_ID" --assignee-principal-type ServicePrincipal \
  --role Contributor --scope "$(az group show --name rg-rascio --query id -o tsv)"
```

Meldet einer der Befehle nach `az ad app create`, dass es die App oder den Principal nicht gibt, ist Azure noch nicht so weit. Eine Minute warten und den Befehl wiederholen.

### 4. IDs als GitHub-Variablen eintragen

```bash
# Falls die Cloud Shell zwischendurch neu gestartet ist:
APP_ID=$(az ad app list --display-name github-rascio-deploy --query "[0].appId" -o tsv)

echo "AZURE_CLIENT_ID       $APP_ID"
az account show --query "{AZURE_TENANT_ID: tenantId, AZURE_SUBSCRIPTION_ID: id}" -o table
```

Auf GitHub im Repo: **Settings → Secrets and variables → Actions → Tab „Variables“ → New repository variable**. Drei Variablen anlegen:
- `AZURE_CLIENT_ID`
- `AZURE_TENANT_ID`
- `AZURE_SUBSCRIPTION_ID`

Als **Variablen**, nicht als Secrets: Die IDs sind nicht geheim, ohne die föderierte Anmeldung aus Schritt 3 kann niemand etwas damit anfangen.

### 5. Image öffentlich machen

Azure lädt das Image ohne Anmeldung aus der GitHub Container Registry. Dafür muss das Paket öffentlich sein:

1. Auf GitHub die Organisation **ratioAI** öffnen → **Packages** → **rascio-api**.
2. **Package settings** → **Danger Zone** → **Change visibility** → **Public**.

**Achtung, nicht umkehrbar:** Ein öffentliches Paket lässt sich laut GitHub nicht wieder privat machen. Das Image enthält nur die gebaute API, die ohnehin Open Source ist, und keine Zugangsdaten.

Fehlt die Option, erlaubt die Organisation keine öffentlichen Pakete. Das lässt sich in den Einstellungen der Organisation unter **Packages** ändern.

### 6. Erster Deploy

Auf GitHub: **Actions → Infrastruktur → Run workflow** (Branch `main`). Vorher prüfen, dass der letzte CI-Lauf auf `main` grün ist: Er baut das Image, das hier eingespielt wird. Fehlt es, schlägt der Lauf fehl.

Der Lauf legt Log Analytics, die Umgebung und die Container App an und dauert einige Minuten. Am Ende stehen in seiner **Zusammenfassung** zwei Werte:
- die Azure-Adresse der App für den CNAME-Eintrag;
- die Verifizierungs-ID für den TXT-Eintrag.

Die API ist ab jetzt unter der Azure-Adresse erreichbar: `https://<azure-adresse>/health`.

### 7. DNS-Einträge bei one.com

Im Kundenbereich von one.com: **DNS-Einstellungen** für `fink-alexander.de` → zwei neue Einträge:

| Typ | Hostname | Wert |
| --- | --- | --- |
| CNAME | `rascio` | die Azure-Adresse aus Schritt 6 |
| TXT | `asuid.rascio` | die Verifizierungs-ID aus Schritt 6 |

Die bestehenden Einträge für die Website (A-Einträge und `www`) bleiben unverändert. Ob die neuen Einträge schon sichtbar sind:

```bash
nslookup rascio.fink-alexander.de
nslookup -type=TXT asuid.rascio.fink-alexander.de
```

### 8. Domain und Zertifikat

1. Auf GitHub eine vierte Variable anlegen: `RASCIO_CUSTOM_DOMAIN` = `rascio.fink-alexander.de`.
2. **Actions → Infrastruktur → Run workflow** erneut starten. Azure bindet die Domain und stellt das kostenlose Zertifikat aus. Das kann 5 bis 20 Minuten dauern.
3. Prüfen:

```bash
curl https://rascio.fink-alexander.de/health
```

Antwortet das mit `Healthy`, ist die Einrichtung fertig. Bricht der Lauf ab, weil Azure die Domain nicht prüfen konnte, sind die DNS-Einträge noch nicht überall angekommen. Etwas warten und **Run workflow** neu starten.

Nicht **Re-run** nehmen: Ein Re-run spielt das Image des alten Laufs ein. Wurde inzwischen etwas gemergt, läuft danach wieder die ältere Version.

**Optional, Rate-Limit pro Nutzer prüfen:** Die Tests können den Azure-Eingang nur nachbilden. Ob das Limit pro Nutzer greift, zeigt dieser Versuch:

```bash
for i in $(seq 61); do curl -s -o /dev/null -w "%{http_code} " https://rascio.fink-alexander.de/api/v1/events; done
```

Die letzte Antwort muss `429` sein. Danach eine Anfrage aus einem anderen Netz, etwa im Handy-Browser über mobile Daten, an `https://rascio.fink-alexander.de/api/v1/events`: Sie muss Daten liefern. Kommt auch dort „zu viele Anfragen“, teilen sich alle Nutzer ein Limit, und die Auswertung von `X-Forwarded-For` greift nicht.

## Im Betrieb

**Neue Versionen:** Jeder Merge auf `main` baut ein Image mit dem Commit-SHA als Tag. Der Job `deploy` setzt die Container App darauf.

**Änderungen an `infra/`:** Nach dem Merge warten, bis die CI auf `main` grün ist, dann **Actions → Infrastruktur → Run workflow** starten, nicht Re-run. Dabei wird die Domain kurz ohne Zertifikat gebunden und dann wieder mit. HTTPS über die eigene Domain kann also für ein, zwei Minuten ausfallen.

**Kaltstart:** Ohne Anfragen fährt die App auf null herunter. Die erste Anfrage danach braucht einige Sekunden. Dauerhaft laufen lassen: in [`app.bicep`](app.bicep) `minReplicas: 1` setzen und `infra.yml` starten. Das kostet dann laufend Geld.

**Kosten prüfen:** Im Portal nach **Kostenanalyse** suchen, Bereich `rg-rascio`.

**Logs:** Im Portal die Container App `ca-rascio-api` → **Protokollstream**. Log Analytics behält Logs 30 Tage, höchstens 0,15 GB pro Tag.

**Alles abbauen:**
- `az group delete --name rg-rascio` entfernt alle Ressourcen.
- `az ad app delete --id "$(az ad app list --display-name github-rascio-deploy --query "[0].appId" -o tsv)"` entfernt den Zugang für GitHub.
- Die DNS-Einträge bei one.com und die vier GitHub-Variablen danach von Hand löschen.

## Wenn etwas nicht klappt

| Meldung | Ursache |
| --- | --- |
| `AADSTS70021` beim Anmelden | Das Subject aus Schritt 3 passt nicht zum Lauf. Es gilt nur für `main`, Groß- und Kleinschreibung zählen. |
| Container startet nicht, Fehler beim Laden des Images | Das Paket aus Schritt 5 ist nicht öffentlich, oder das Image zum Commit fehlt, weil die CI noch läuft. |
| `AuthorizationFailed` | Die Rolle aus Schritt 3 fehlt oder ist noch nicht aktiv. Ein paar Minuten warten. |
| `MissingSubscriptionRegistration` | Schritt 1 ist noch nicht abgeschlossen. |
