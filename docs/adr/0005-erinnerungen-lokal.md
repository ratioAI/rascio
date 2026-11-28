# 0005 Erinnerungen lokal auf dem Handy statt per Push

**Kontext:** Erinnerungen an Kalender-Ereignisse brauchen keine Serverdaten: Zeitpunkt und Text stehen schon fest, wenn der Nutzer sie setzt.

**Entscheidung:** `ReminderService` in `Rascio.App.Core` plant, Android zeigt sie über den `AlarmManager`. Ein Boot-Receiver plant nach einem Neustart neu; verschobene Raketenstarts werden beim Laden des Kalenders nachgezogen.

**Folgen:** Funktioniert ohne Server, ohne Firebase und offline. Push bleibt für den Gute-Nacht-Alarm nötig, weil nur der Server den Score des Abends kennt.
