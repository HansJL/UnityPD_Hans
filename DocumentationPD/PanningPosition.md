# `PanningPosition`

`PanningPosition` überträgt die horizontale Weltposition eines GameObjects als
Panoramawert an eine `LibPdInstance`. Der Pure-Data-Patch kann diesen Wert
verwenden, um seinen Klang zwischen linkem und rechtem Kanal zu verteilen.

## Funktionsweise

In jedem `Update()` berechnet das Script aus `transform.position.x` einen Wert
zwischen `0` und `1`:

```text
pan = Clamp((X + 10) / 20, 0, 1)
```

Damit gilt:

| Welt-X-Position | Gesendeter Wert | Panorama |
|---:|---:|---|
| `-10` oder kleiner | `0` | links |
| `0` | `0.5` | Mitte |
| `10` oder größer | `1` | rechts |

Der Wert wird über `LibPdInstance.SendFloat()` an den Pure-Data-Empfänger
gesendet, dessen Name im Inspector bei **Panning Receiver** steht. Standardmäßig
heißt dieser Empfänger `panning`. Der Patch muss diesen Namen empfangen und den
Wert für sein Audio-Panning nutzen; im Patch `EnvPitchTrigSender.pd` ist dafür
ein `r panning` vorhanden.

## Einrichtung in Unity

1. Füge `PanningPosition` zu dem GameObject hinzu, dessen Position das Panorama
   steuern soll, beispielsweise zum Spielerobjekt `GehFett Mic`.
2. Weise im Inspector die passende `LibPdInstance` bei **Pd Instance** zu.
   Wenn das Feld leer ist, sucht das Script beim Start mit
   `GetComponentInChildren<LibPdInstance>()` nach einer Instanz in diesem
   GameObject oder dessen Kindern.
3. Stelle sicher, dass **Panning Receiver** mit dem Empfangsnamen im Patch
   übereinstimmt. Für `EnvPitchTrigSender.pd` lautet er `panning`.
4. Bewege das GameObject entlang der Welt-X-Achse, um den Pan-Wert zu ändern.

Wird keine `LibPdInstance` zugewiesen oder in den Kindern gefunden, schreibt
das Script eine Fehlermeldung in die Unity-Konsole und kann keine Pan-Werte
senden. Eine Instanz, die nur auf einem Elternobjekt liegt, wird durch die
automatische Kindersuche nicht gefunden; weise sie in diesem Fall im Inspector
explizit zu.

## Abgrenzung

`PanningPosition` steuert ausschließlich das Panorama über den Pure-Data-
Empfänger. Das Script startet weder das Mikrofon noch lädt es einen Patch und
steuert auch nicht die Bewegungs- oder Lautstärkereaktion auf das
Mikrofonsignal. Diese Aufgaben übernehmen die jeweiligen Audio- und
Steuerungskomponenten.
