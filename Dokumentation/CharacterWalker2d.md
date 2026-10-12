#CharacterWalker2D 

steuert die Bewegung des Charakters und reagiert auf die Events von PdMicBridge. 

Die Verbindung läuft über statische Events, nicht über eine direkte Referenz zwischen den Komponenten:

•
Bei PdMicBridge.OnSpeedChanged übernimmt der Walker den neuen Ziel-Geschwindigkeitswert und passt die Bewegung daran an. useMicSpeed muss dafür aktiviert sein.

•
Bei PdMicBridge.OnJumpBang fordert er einen Sprung an.

•
Bei einer Kollision mit einem Objekt mit dem Tag Sphere dreht er die Laufrichtung um und sendet selbst einen Bang namens sahOn an Pure Data.

Der Walker erzeugt also nicht selbst die Mikrofonwerte. PdMicBridge liefert die Steuerereignisse; 

CharacterWalker2D setzt sie in Bewegung und Sprünge um.