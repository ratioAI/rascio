# 0004 In-Memory-Cache statt Redis

**Kontext:** Ursprünglich war Redis als Cache geplant. Die API läuft aber als eine Instanz.

**Entscheidung:** `IMemoryCache` als Decorator vor jeder Quelle (Wetter 1 h, Seeing 3 h, Starts 30 min). Fehler und leere Fallbacks werden nicht gecacht, damit die nächste Anfrage es erneut versucht.

**Folgen:** Eine Abhängigkeit weniger im Betrieb. Nach einem Neustart ist der Cache leer, was bei diesen Lebensdauern unkritisch ist. Laufen später mehrere Instanzen, wird der Decorator gegen einen verteilten Cache getauscht, ohne dass sich Domain oder Endpunkte ändern.
