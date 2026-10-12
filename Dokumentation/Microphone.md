Microphone

Das Microphon funktioniert über PdMicBridge.cs 
Dies ist die Schnittstelle zu unity.
Das Mikrophon steuert Pitch, envelope (Volume) und Trigger
Jump.

PdMicBridge ist die Verbindung von Pure Data zu den Unity-Spielskripten. 

Es liest nicht direkt das Mikrofon ein – MicrophoneInput übernimmt das Erfassen des Mikrofons; 
das Pure-Data-Patch verarbeitet das Signal und sendet Werte an Unity.

Konkret wartet PdMicBridge darauf, 
dass die zugewiesene LibPdInstance geladen ist. Danach bindet es die Pd-Receiver pitch_tracking, 
envelope_follow und trigger und lauscht auf deren Nachrichten:
•
Bei Pitch oder Envelope wandelt es den 
empfangenen Wert in einen Geschwindigkeitswert um und meldet ihn über OnSpeedChanged. 

Welche Quelle verwendet wird, bestimmt SpeedSource.
•
Beim Trigger-Bang meldet es OnJumpBang – sofern der Trigger aktiviert ist. 

Optional kann es den Bang anhand des zuletzt empfangenen Envelope-Werts filtern.
Zum Abschalten meldet es die Listener ab und löst die Receiver-Bindungen, die es selbst angelegt hat.

Ja. MicrophoneInput ist die Schnittstelle vom physischen Mikrofon zu Unity – genauer: 

Es startet die Mikrofonaufnahme über Unitys Microphone-API und spielt den aufgenommenen Audioclip über einen AudioSource ab.

PdMicBridge macht etwas anderes: Es verarbeitet keine Audiodaten. 

Es hört auf Werte und Bangs, die das Pure-Data-Patch an Unity sendet, etwa pitch_tracking, envelope_follow und trigger, und leitet sie als Unity-Events weiter.

Der Signalweg ist also:

Mikrofon → MicrophoneInput → Unity-Audiopuffer / AudioSource → LibPdInstance → Pd-Patch

In die Gegenrichtung sendet PdMicBridge Pd-Steuerwerte an Unity. 

Der Bang für sahOn ist nochmal ein eigener Weg: Bei einer passenden Kollision sendet CharacterWalker2D ihn über LibPdInstance an Pd.

Kurz: MicrophoneInput transportiert Audio; PdMicBridge transportiert Steuerereignisse.

Audiosource und MicrophoneInput im selben Gameobjekt

Es muss aber auf demselben GameObject liegen wie die AudioSource, denn das Skript holt sie dort mit GetComponent<AudioSource>().

Damit LibPdInstance das Mikrofonsignal erhält, sollten MicrophoneInput, AudioSource und LibPdInstance ebenfalls auf demselben GameObject liegen. Im Prefab GehFett Mic sind sie auf dem Kindobjekt patch zusammengefügt.