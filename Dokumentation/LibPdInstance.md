#LibPdInstance

führt das Pure-Data-Patch aus und schickt seinen Sound an Unity. Pd-print-Meldungen siehst du in der Unity Console, wenn pipePrintToConsole aktiviert ist.
Du verwendest Pd 0.55.2. LibPdInstance muss nicht im Child sein – es braucht nur eine AudioSource auf demselben GameObject. 

Für Mikrofoninput müssen dort auch MicrophoneInput und LibPdInstance liegen.

LibPdInstance führt das Pd-Patch aus und verbindet dessen Audiopuffer mit Unity. 

Dazu verarbeitet es Audio in OnAudioFilterRead() und leert in Update() die Warteschlange mit Pd-Nachrichten, damit sie an Unity-Events wie pureDataEvents.

Float oder .Bang weitergegeben werden können. Update() ist also kein Anzeigefenster: Werte erscheinen nicht automatisch in der Game View oder im Inspector. 

Pd-print-Meldungen gehen bei aktiviertem pipePrintToConsole in die Unity Console; 

Werte kannst du über Event-Listener oder eigene Debug-Ausgaben anzeigen lassen.
Versionen in diesem Projekt: Unity Editor 6000.5.4f1. Für Windows x64 habe ich die tatsächlich vorhandene Assets\Plugins\x64\libpd.dll geprüft: Sie enthält Pd 0.55.2 und die Multi-Instance-Symbole. 

Die x86-DLL enthält ebenfalls Pd 0.55.2. Das ist die Pd-Version im libpd-Plugin; der Projektleitfaden pinnt den libpd-Build auf Commit 51b2cdc.


LibPdInstance muss nicht zwingend ein Child-Objekt sein. Es braucht aber eine AudioSource auf demselben GameObject (dafür sorgt [RequireComponent(typeof(AudioSource))]). 

Für den Mikrofonpfad sollten LibPdInstance, AudioSource und MicrophoneInput ebenfalls auf demselben GameObject liegen. 

Dieses GameObject darf ein Kind des Charakters sein oder an anderer Stelle in der Szene stehen – entscheidend sind die Komponenten und korrekten Referenzen, nicht die Parent-/Child-Beziehung.

Updates findest du im offiziellen libpd-GitHub-Repository. Dieses Projekt ist auf Pd 0.55.2 festgelegt; 

du musst nicht regelmäßig updaten. Aktualisiere nur, wenn du einen Fehler beheben oder eine benötigte Funktion bekommen willst – und teste danach deine Patches.

Nur die DLL austauschen? Für einen reinen Windows-x64-Build kann eine passende x64-libpd.dll genügen. Nutze keine beliebige DLL: Sie muss zur C#-Schnittstelle in LibPdInstance passen und Multi-Instance unterstützen. 

Wenn dein Spiel auch auf anderen Plattformen läuft, müssen deren libpd-Dateien ebenfalls passend aktualisiert werden, zum Beispiel die Android-.so. Die Build-Anleitung liegt unter Assets\Plugins\libpd-build-instructions.md.