# Build Instructions

## Voraussetzungen

- [Godot 4.7 **.NET**-Version](https://godotengine.org/download) (nicht die Standard-Version, sondern "Godot .NET" / Mono)
- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- Grafikkarte mit Vulkan-Unterstützung (Renderer: Forward+)

## Projekt bauen und starten

### Über den Godot-Editor

Repository klonen:
   ```bash
   git clone <repo-url>
   cd ADVUR_KDTreeVis_RSS
   ```
Godot (.NET) starten, im Project Manager **Import** wählen und `project.godot` auswählen.

### Über die Kommandozeile

```bash
# C#-Projekt bauen
dotnet build KDTreeVis.sln

# Projekt im Editor öffnen
godot --path . --editor

# Projekt direkt starten
godot --path .
```

`godot` muss dafür auf die Godot-.NET-Binary im `PATH` zeigen
