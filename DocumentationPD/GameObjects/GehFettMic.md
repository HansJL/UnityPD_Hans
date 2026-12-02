# GameObject „GehFett Mic“

Das Prefab `Assets/Prefabs/GehFett Mic.prefab` ist ein 2D-Spieler, dessen
Bewegung und Sprung über Mikrofonanalyse in Pure Data gesteuert werden. Es
kombiniert die Spielfigur, die LibPd-Instanz, die Mikrofonaufnahme und die
Verarbeitung der Pure-Data-Nachrichten.

## Aufbau des Prefabs

Das Root-GameObject `GehFett Mic` ist mit dem Tag `Player` versehen. Es enthält
die Spielfigur mit `SpriteRenderer`, `Animator`, `Rigidbody2D` und
`BoxCollider2D` sowie diese Skripte:

- **`PdMicBridge`** empfängt die Pure-Data-Nachrichten für Tonhöhe, Envelope
  und Trigger und stellt sie als Unity-Events bereit.
- **`CharacterWalker2D`** abonniert diese Events und setzt sie in Bewegung und
  Sprünge um.
- **`PanningPosition`** sendet die Position zur LibPd-Instanz, damit Pure Data
  den Klang entsprechend im Stereo-Panorama platzieren kann.

Als Kind des Spielerobjekts befindet sich `patch`. Darauf liegen die
`AudioSource`, `LibPdInstance` und `MicrophoneInput`. Die LibPd-Instanz lädt den
Patch `EnvPitchTrigSender` aus `Assets/StreamingAssets/PdAssets/`.
`MicrophoneInput` verwendet im Prefab den ersten verfügbaren Eingang
(Gerätename leer), startet automatisch und hat `Silence Output` ausgeschaltet.

## Ablauf

1. `MicrophoneInput` startet die Mikrofonaufnahme und spielt den geloopten
   Mikrofon-Clip über die `AudioSource` des Kindes `patch` ab.
2. Der geladene Pure-Data-Patch verarbeitet den Eingang (`adc~`) und sendet
   Werte an `envelope_follow`, `pitch_tracking` und `trigger`.
3. `PdMicBridge` bindet diese Empfänger an der LibPd-Instanz und veröffentlicht
   die passenden Unity-Events.
4. `CharacterWalker2D` reagiert auf die Events: Pitch oder Envelope verändert
   die Bewegungsgeschwindigkeit; ein Trigger-Bang fordert einen Sprung an.

Die Komponenten kommunizieren nicht direkt miteinander: Der Audioeingang läuft
über die LibPd-Instanz, die Steuerung über die Events von `PdMicBridge`.

## Was macht `CharacterWalker2D`?

Im Projekt gibt es kein Skript namens `CharacterWalker.cs`; das im Prefab
verwendete Skript heißt `Assets/Monobehavior/CharacterWalker2D.cs`.

- Die Figur bewegt sich mit ihrem `Rigidbody2D` horizontal und wechselt an den
  Grenzen `leftBoundary` und `rightBoundary` die Richtung.
- Bei einer Kollision mit einem Objekt mit Tag `Sphere` dreht sie um und sendet
  den Bang `sahOn` an Pure Data.
- `OnSpeedChanged` von `PdMicBridge` setzt die Zielgeschwindigkeit. Die
  Änderung wird mit `speedChangeSmoothness` geglättet.
- `OnJumpBang` sowie – wenn aktiviert – die Leertaste beziehungsweise der
  Unity-Button `Jump` lösen einen Sprung aus.
- Die Animationsgeschwindigkeit wird mit `baseAnimationSpeed` und dem aktuellen
  Geschwindigkeitsmultiplikator skaliert.

Im Prefab sind unter anderem `baseMoveSpeed = 20`, `minSpeed = 0.2`,
`maxSpeed = 20`, `speedChangeSmoothness = 3`, `jumpForce = 10` und
`useMicSpeed = true` gesetzt. Das Rigidbody muss dynamisch sein, damit die
Bewegung in `FixedUpdate` ausgeführt wird.

## Wo stelle ich die Lautstärke ein?

„Lautstärke“ kann hier drei verschiedene Dinge meinen:

| Was soll verändert werden? | Stelle |
|---|---|
| **Wiedergabepegel der AudioSource** | Im Inspector das Kind `patch` auswählen und bei **AudioSource > Volume** anpassen. Im Prefab steht der Wert auf `1`. Das verändert den Wiedergabepegel, nicht gezielt den Mikrofon-Eingangspegel. |
| **Mikrofon-Eingangspegel** | `MicrophoneInput` hat keinen Gain-/Lautstärke-Regler. 
Den Aufnahmepegel am Betriebssystem beziehungsweise am Mikrofon/Interface einstellen. `MicrophoneInput` wählt Gerät und Samplerate, aber verstärkt das Signal nicht. |
| **Empfindlichkeit der Steuerung** | Im Inspector am Root `GehFett Mic` bei **PdMicBridge** die `Pitch Speed Multiplier` beziehungsweise `Envelope Speed Multiplier` anpassen. Im Prefab ist `Speed Source = PitchTracking`, `Pitch Speed Multiplier = 132.45` und `Envelope Speed Multiplier = 133.5`. Für die tatsächliche Bewegung begrenzt `CharacterWalker2D` den eingehenden Wert mit `minSpeed` und `maxSpeed`; `baseMoveSpeed` setzt die Grundgeschwindigkeit. |

Der `trigger` wird im Pure-Data-Patch über Schwellenwerte erkannt. Wenn Klatschen
oder laute Geräusche nicht zuverlässig auslösen, müssen die Erkennungsschwellen
im Patch `EnvPitchTrigSender.pd` angepasst werden. In `PdMicBridge` ist
`Use Volume Threshold` im Prefab ausgeschaltet; der zusätzliche
`Trigger Volume Threshold` filtert den Trigger daher aktuell nicht.

`AudioSource > Volume` ist folglich nicht der Regler für die Empfindlichkeit,
mit der die Figur auf leise oder laute Mikrofoneingaben reagiert. Für diese
Reaktion zuerst den Eingangspegel am Mikrofon/Interface und danach bei Bedarf
den passenden Multiplikator oder die Pure-Data-Schwellen prüfen.

LibPdInstance im Child

Für das aktuelle Setup sollte LibPdInstance auf dem Kind patch bleiben – zusammen mit MicrophoneInput und der AudioSource. 
Das Script verarbeitet den Audiopuffer der AudioSource auf demselben GameObject. 
Auf einem anderen leeren GameObject würde es durch [RequireComponent] eine eigene AudioSource bekommen und damit nicht automatisch das Mikrofonsignal verarbeiten.
Ein separates GameObject wäre möglich, wenn du das Mikrofonsignal ausdrücklich dorthin routest und die Audio-Verarbeitung entsprechend anpasst. 
Ohne solches Routing: alle drei Komponenten auf patch lassen.

Wichtig ist: MicrophoneInput holt sich mit GetComponent<AudioSource>() die AudioSource auf demselben GameObject und spielt dort den Mikrofon-Clip ab. 
LibPdInstance verarbeitet ebenfalls den Audiopuffer seiner AudioSource. 
Daher müssen MicrophoneInput, LibPdInstance und die zugehörige AudioSource für dieses Setup auf demselben GameObject liegen – das kann auch ein anderes oder neu angelegtes GameObject sein.
Liegt LibPdInstance allein auf einem leeren Objekt, erhält es nicht automatisch das Mikrofonsignal. 
Dafür wäre zusätzliches Audio-Routing nötig.