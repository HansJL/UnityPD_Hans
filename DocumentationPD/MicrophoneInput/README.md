# MicrophoneInput und PdMicBridge

Diese beiden Unity-Komponenten bilden gemeinsam den Mikrofon-Eingang und die
Steuerungsbrücke zu Pure Data. `MicrophoneInput` stellt das Mikrofonsignal als
Audioquelle bereit. `PdMicBridge` verarbeitet die von Pure Data gesendeten
Messwerte und löst daraus Unity-Events aus.

## Zusammenspiel

Der Signal- und Ereignisfluss sieht so aus:

```text
Mikrofon
  -> MicrophoneInput
  -> AudioSource mit gelooptem Mikrofon-Clip
  -> LibPdInstance / libpd_process_float
  -> Pure-Data-Patch (adc~ und Analyse)
  -> Pure-Data-Empfänger: pitch_tracking, envelope_follow, trigger
  -> PdMicBridge
  -> OnSpeedChanged(float) / OnJumpBang
  -> abonnierende Unity-Komponenten
```

Die Skripte rufen einander nicht direkt auf. Sie verbinden sich über den
Audiofluss durch Unity und LibPd sowie über die von `PdMicBridge` angebotenen
statischen C#-Events. Der Pure-Data-Patch muss die genannten Empfänger senden;
`PdMicBridge` erzeugt diese Werte nicht selbst.

## `MicrophoneInput`

`MicrophoneInput` nimmt das Live-Mikrofonsignal mit Unitys `Microphone`-API auf
und spielt den entstehenden, geloopten `AudioClip` über die `AudioSource` auf
demselben GameObject ab. Damit kann die LibPd-Integration das Signal als
Audioeingang (`adc~`) verarbeiten.

### Einstellungen im Inspector

| Einstellung | Bedeutung |
|---|---|
| `Device Name` | Exakter oder teilweiser Gerätename. Bei leerem Namen wird das erste verfügbare Gerät gewählt. |
| `Buffer Length Sec` | Länge des Mikrofon-Ringpuffers in Sekunden (mindestens 1). |
| `Silence Output` | Löscht nach der LibPd-Audioverarbeitung den Audioausgabepuffer, damit ein Analyse-Patch das Mikrofon nicht über die Lautsprecher wiedergibt. Das Mikrofonsignal für die Analyse bleibt erhalten. |
| `Start On Awake` | Startet die Aufnahme automatisch beim Start der Komponente. Trotz des Namens erfolgt der Start in `Start()`, nicht in `Awake()`. |

Beim Start fordert das Skript auf Android und iOS gegebenenfalls die
Mikrofonberechtigung an, sucht ein passendes Gerät und wählt eine unterstützte
Samplerate anhand der Unity-Ausgaberate und der Gerätegrenzen. Es wartet
anschließend auf die ersten aufgenommenen Samples und startet dann die
`AudioSource`.

Die öffentlichen Methoden `StartMicrophone()` und `StopMicrophone()` erlauben
einen manuellen Start und Stopp. Beim Deaktivieren des GameObjects wird die
Aufnahme ebenfalls beendet. Ein erneutes Aktivieren startet sie nicht
automatisch erneut; dafür kann `StartMicrophone()` aufgerufen werden.

## `PdMicBridge`

`PdMicBridge` wartet beim Start bis zu fünf Sekunden auf eine geladene
`LibPdInstance`. Wenn im Inspector keine Instanz gesetzt ist, sucht es zuerst
auf demselben GameObject, dann in den Elternobjekten und zuletzt in der Szene.
Nach dem Laden bindet es die Pure-Data-Empfänger `trigger`,
`pitch_tracking` und `envelope_follow` und registriert Listener für Float- und
Bang-Nachrichten.

### Geschwindigkeitssteuerung

`Speed Source` bestimmt, welcher kontinuierliche Wert die
`OnSpeedChanged(float)`-Events auslöst:

| Quelle | Eingang und Berechnung |
|---|---|
| `Off` | Es wird keine Geschwindigkeitsänderung ausgelöst. |
| `EnvelopeFollow` | Float von `envelope_follow` wird auf 0 bis 1 begrenzt. Optional wird die Quadratwurzel für höhere Empfindlichkeit gebildet. Danach wird mit `Envelope Speed Multiplier` multipliziert. |
| `PitchTracking` | Float von `pitch_tracking` wird auf 0 bis 1 begrenzt, kubisch gekrümmt und mit `Pitch Speed Multiplier` multipliziert. |

Das Event enthält den berechneten Wert; `PdMicBridge` bewegt kein Objekt
unmittelbar. Eine andere Komponente muss `OnSpeedChanged` abonnieren und den
Wert anwenden.

### Trigger / Sprung

Bei aktiviertem `Use Trigger` löst ein Bang auf `trigger` das Event
`OnJumpBang` aus. Ist `Use Volume Threshold` eingeschaltet, wird der Bang nur
weitergegeben, wenn der zuletzt empfangene `envelope_follow`-Wert mindestens
`Trigger Volume Threshold` erreicht. Ohne diese Option wird die Lautstärke für
den Trigger nicht geprüft.

`SetSpeedSource()` und `SetTriggerEnabled()` erlauben, die jeweilige
Konfiguration zur Laufzeit zu ändern. Beim Zerstören entfernt die Komponente
ihre Event-Listener und hebt die Bindings auf, die sie selbst erfolgreich
angelegt hat.

## Einrichtung in Unity

1. Füge `MicrophoneInput` zu einem GameObject mit einer `AudioSource` hinzu.
   Die `AudioSource` wird durch `[RequireComponent]` bei Bedarf ergänzt.
2. Stelle sicher, dass die LibPd-Audioverarbeitung das Mikrofonsignal dieser
   `AudioSource` erhält und der verwendete Pure-Data-Patch `adc~` sowie die
   passenden Sendeziele für `pitch_tracking`, `envelope_follow` und `trigger`
   verwendet.
3. Füge `PdMicBridge` auf einem GameObject hinzu und weise nach Möglichkeit
   die dazugehörige `LibPdInstance` im Inspector zu. Ohne Zuweisung verwendet
   das Skript seine automatische Suche.
4. Wähle die gewünschte `Speed Source`, passe Multiplikatoren und
   Trigger-Einstellungen an und abonniere `PdMicBridge.OnSpeedChanged` bzw.
   `PdMicBridge.OnJumpBang` in den Komponenten, die darauf reagieren sollen.

Für eine zuverlässige Einrichtung sollten `MicrophoneInput`, die
Audioverarbeitung von `LibPdInstance` und der von Pure Data erwartete
Audioeingang dieselbe Audioquelle beziehungsweise denselben Signalweg nutzen.
`PdMicBridge` kann sich dagegen auf einem anderen GameObject befinden, solange
es die richtige `LibPdInstance` erreicht.

## Fehlersuche

- **Kein Mikrofon verfügbar:** Unity meldet dies in der Konsole; Gerät und
  Berechtigung prüfen.
- **Gerätename stimmt nicht:** Bei einer Teilübereinstimmung wird das passende
  Gerät verwendet. Andernfalls wird eine Warnung ausgegeben und das erste
  Mikrofon gewählt.
- **Mikrofon bleibt still:** Prüfen, ob die Aufnahme Samples liefert und ob
  die Audioquelle in den LibPd-Eingang geroutet ist.
- **Keine Reaktion auf Ton:** Prüfen, ob die Pure-Data-Patches die
  Empfängernamen exakt senden und die `LibPdInstance` geladen ist.
- **Kein Geschwindigkeits-Event:** Sicherstellen, dass `Speed Source` nicht
  `Off` ist und der ausgewählte Eingang tatsächlich Float-Nachrichten sendet.
- **Kein Trigger-Event:** `Use Trigger` prüfen. Bei aktiviertem
  `Use Volume Threshold` zusätzlich den Envelope-Wert und die Schwelle prüfen.
