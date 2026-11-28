# 0002 Abfragen und Cache pro Rasterzelle von 0,1°

**Kontext:** Wetterdaten ändern sich auf wenigen Kilometern kaum. Externe Quellen haben Limits, und genaue Standorte sind persönliche Daten.

**Entscheidung:** Koordinaten werden auf 0,1° (etwa 11 km) gerundet. Diese `GridCell` ist der Schlüssel für Abfragen und Cache. Gespeicherte Orte in der App werden auf 0,01° (etwa 1 km) gerundet.

**Folgen:** Nutzer in der Nähe teilen sich eine Abfrage pro Stunde; die Last hängt an der Zahl der Zellen, nicht der Nutzer. Der genaue Standort verlässt das Handy nie. Die Ungenauigkeit von ein paar Kilometern ist für Wolken und Mond bedeutungslos.
