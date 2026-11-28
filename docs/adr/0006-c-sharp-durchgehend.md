# 0006 C# durchgehend: ASP.NET Core und .NET MAUI

**Kontext:** Für Android wäre Kotlin mit Jetpack Compose der Standard.

**Entscheidung:** App in .NET MAUI. Die DTOs aus `Rascio.Contracts` nutzen API und App gemeinsam; die App-Logik liegt in `Rascio.App.Core` ohne MAUI-Abhängigkeit und ist mit xUnit getestet.

**Folgen:** Eine Sprache und ein Build für alles; Vertragsänderungen fallen beim Kompilieren auf, nicht erst zur Laufzeit. MAUI ist auf Android weniger verbreitet als Compose, die Oberfläche ist deshalb bewusst schlicht gehalten. Eine iOS-Version ist mit demselben Code möglich.
