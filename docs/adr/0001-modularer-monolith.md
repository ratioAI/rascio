# 0001 Ein modularer Monolith statt Microservices

**Kontext:** Rascio hat einen Entwickler, eine fachliche Domäne (Himmel und Wetter) und wenig Last. Wetter, Kalender und Score hängen eng zusammen.

**Entscheidung:** Eine API in einem Container, intern sauber getrennt: `Domain` (reine Logik ohne Abhängigkeiten), `Infrastructure` (externe Quellen, Cache), `Api` (Endpunkte), `Contracts` (DTOs für API und App).

**Folgen:** Ein Deployment, ein Log, keine Netzwerkaufrufe zwischen Diensten. Die Score-Logik ist ohne HTTP und Datenbank testbar. Sollte ein Teil später unabhängig skalieren müssen, lässt er sich entlang dieser Grenzen herauslösen.
