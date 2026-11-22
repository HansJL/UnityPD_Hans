# `LibPdInstance`

`LibPdInstance` verbindet einen Unity-`AudioSource` mit einer Pure-Data-Instanz.
Das Skript lädt einen `.pd`-Patch, startet dessen DSP und verarbeitet Audio im
`OnAudioFilterRead`-Callback. Nachrichten und MIDI-Ereignisse des Patches können
über die bereitgestellten Events empfangen werden; umgekehrt kann Unity über die
öffentlichen Methoden Nachrichten an den Patch senden.

> Im Projekt heißt die Datei `Assets/Monobehavior/LibPdInstance.cs` (Singular),
> obwohl die Komponente im Unity-Inspector als `LibPdInstance` erscheint.

## Patch einrichten

- Lege den Patch in `Assets/StreamingAssets/PdAssets/` ab.
- Weise ihn im Inspector der Komponente im Feld **Patch** zu. Der Patchname
  wird ohne `.pd` gespeichert; `LibPdInstance` öffnet die Datei aus
  `StreamingAssets`.
- Auf demselben GameObject muss eine `AudioSource` liegen. Das Skript ergänzt
  diese bei Bedarf automatisch (`RequireComponent`).
- Bei erfolgreichem Laden initialisiert das Skript libpd, aktiviert den
  Pure-Data-DSP und startet die `AudioSource`. Es setzt `loop` und
  `playOnAwake` auf `true` sowie `mute` auf `false`.
- Für jede `LibPdInstance` wird eine eigene libpd-Instanz angelegt. Mehrere
  Komponenten können daher unterschiedliche Patches unabhängig ausführen.

## Verwendung in `GehFett Mic`

Im Prefab `Assets/Prefabs/GehFett Mic.prefab` liegt das Kind **`patch`** unter
dem Spielerobjekt. Auf diesem Kind befinden sich:

- `AudioSource` mit **Volume = 1** und **Mute = aus**.
- `LibPdInstance` mit dem Patch `EnvPitchTrigSender` aus
  `Assets/StreamingAssets/PdAssets/`.
- `MicrophoneInput` mit leerem Gerätenamen (erstes verfügbares Mikrofon),
  automatischem Start und **Silence Output = aus**.

`MicrophoneInput` startet die Mikrofonaufnahme und spielt den geloopten
Mikrofon-Clip über die `AudioSource` ab. `LibPdInstance` verarbeitet den
Audio-Puffer und übergibt ihn an libpd. Im Patch wird das Signal unter anderem
über `adc~` analysiert. `MicrophoneInput` und `LibPdInstance` müssen deshalb
auf demselben GameObject beziehungsweise im selben Audio-Verarbeitungspfad
liegen.

## Wo wird die Lautstärke eingestellt?

Das hängt davon ab, welche Lautstärke gemeint ist:

| Ziel | Einstellung |
|---|---|
| **Gesamten Unity-Ausgabepegel** der `AudioSource` ändern | Auf dem Kind `patch` im Inspector **AudioSource > Volume** ändern. `LibPdInstance` überschreibt diesen Wert nicht. Das wirkt auf die Audioausgabe dieser Quelle insgesamt. |
| **Pegel eines bestimmten Sounds oder Signals im Patch** ändern | Im Pure-Data-Patch den passenden Signalweg anpassen, zum Beispiel mit einem Gain-Regler vor `dac~`. Das ist sinnvoll, wenn nur ein bestimmter Patch-Sound leiser oder lauter werden soll. |
| **Mikrofonaufnahme verstärken/absenken** | Den Eingangspegel am Betriebssystem, Mikrofon oder Audio-Interface einstellen. Alternativ kann im Patch ein Gain direkt nach `adc~` eingefügt werden. Die `AudioSource`-Lautstärke ist kein verlässlicher Regler für die Mikrofon-Empfindlichkeit. |
| **Reaktion der Analyse auf leise/laute Geräusche** ändern | Die Verstärkung oder Schwellenwerte im Patch anpassen. Das ändert die Analyse/Trigger-Erkennung, nicht einfach den Unity-Ausgabepegel. |

Im aktuellen `GehFett Mic`-Prefab ist **AudioSource > Volume = 1**. Die Option
**Silence Output** ist ausgeschaltet; dadurch wird die Audioausgabe nicht durch
`MicrophoneInput` stummgeschaltet. Ist sie eingeschaltet, löscht
`MicrophoneInput` den Audio-Ausgabepuffer nach der libpd-Verarbeitung. Das
Mikrofonsignal steht libpd dabei weiterhin für die Analyse zur Verfügung.

**Kurz gesagt:** Für die allgemeine Wiedergabelautstärke zuerst
`AudioSource > Volume` auf dem Kind `patch` einstellen. Für den Klang oder
Pegel innerhalb des Pure-Data-Patches dessen Signalweg ändern. Für die
Mikrofon-Empfindlichkeit Eingangspegel, Patch-Gain oder Analyse-Schwellen
anpassen.

Für das aktuelle Setup sollte LibPdInstance auf dem Kind patch bleiben – zusammen mit MicrophoneInput und der AudioSource. Das Script verarbeitet den Audiopuffer der AudioSource auf demselben GameObject. Auf einem anderen leeren GameObject würde es durch [RequireComponent] eine eigene AudioSource bekommen und damit nicht automatisch das Mikrofonsignal verarbeiten.
Ein separates GameObject wäre möglich, wenn du das Mikrofonsignal ausdrücklich dorthin routest und die Audio-Verarbeitung entsprechend anpasst. Ohne solches Routing: alle drei Komponenten auf patch lassen.
