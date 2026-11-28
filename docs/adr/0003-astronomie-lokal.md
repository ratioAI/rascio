# 0003 Astronomie lokal berechnen statt per API

**Kontext:** Sonnen- und Mondstand, Mondphasen, Finsternisse und Oppositionen sind deterministisch berechenbar.

**Entscheidung:** Die [Astronomy Engine](https://github.com/cosinekitty/astronomy) (MIT, ±1 Bogenminute) läuft im Backend. Abgesichert durch Tests gegen bekannte Ereignisse, etwa die Mondfinsternis vom 7.9.2025 und die Sonnenfinsternis vom 12.8.2026.

**Folgen:** Keine Abhängigkeit, kein Ausfall, keine Kosten für diesen Teil. Externe Dienste braucht es nur für Wetter, Seeing und Raketenstarts.
