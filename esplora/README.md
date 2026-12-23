# /esplora — modalità 3D

Build WebGL del progetto Unity in `../esplora-unity/` (Unity 6000.6.5f1). Si apre da `esplora/index.html`.

La versione 3D legge gli stessi file di `/data` (vedi `data/SCHEMA.md`), senza dati nel codice:

- `../data/luoghi.json` per costruire la voragine (profondità, raggio, angolo);
- `../data/inferno/canto-NN.json` per sapere quali scene accadono in quale luogo e quale tavola le illustra;
- per aprire la lettura di una scena: `../index.html#inferno/1/scena-3`.

## Rifare la build

Aprire `esplora-unity/` con Unity 6000.6.5f1 e usare il menu **Esplora > Costruisci WebGL**. Scrive in questa cartella (`index.html` da `Assets/WebGLTemplates/Esplora/`, file compressi in `Build/`). Compressione gzip con «Decompression Fallback», perché GitHub Pages non manda le intestazioni di compressione.

I file in `Build/` sono binari (circa 12 MB): ogni nuova build li aggiunge alla cronologia di git.

## Come è fatto l'Inferno

La scena si costruisce all'avvio, dal codice di `esplora-unity/Assets/Scripts/`:

- `Voragine.cs`: il terreno (ripiani, pareti, rampe, bolge, ponti) e il cammino dei poeti; `Superficie.cs`: selva, colle e rupe della porta;
- `Gironi.cs`: le scene cerchio per cerchio; `Statue.cs`: le figure, unite a gruppi;
- `Livelli.cs`: tre livelli di dettaglio per figure, alberi e terreno, scelti secondo la distanza (nell'FBX i nomi con `_L` e `_M` sono le versioni leggere);
- `Assets/Resources/Inferno/Roccia.shader`: roccia, terra, ghiaccio e brace; le varianti `FUORI` (luna, erba, foglie) e `COPERCHIO` (la terra che brucia) si accendono solo sui pezzi che le usano, perché è qui che le schede integrate spendono quasi tutto il tempo;
- `Atmosfera.cs`: colore dell'aria per profondità e luci fisse calcolate nei vertici; `PostEffetti.cs`: bagliore e toni; `Meteore.cs`: pioggia, nevischio, faville;
- `Esplora.cs`: inquadrature (`SCATTI`), viaggio, etichette, comandi della pagina.

Le figure stanno in `Assets/Resources/Modelli/Anime/Anime.fbx`, generato con Blender 5.2 (circa un minuto e mezzo):

```
blender -b --factory-startup -P strumenti/figure_inferno.py -- esplora-unity/Assets/Resources/Modelli/Anime/Anime.fbx
```

Per provarne solo alcune, con un'anteprima: `... -- prova.fbx prova.png solo=Minosse,Pluto`.

## Come è fatto il Purgatorio

La versione 3D del Purgatorio è in `../esplora-purgatorio/` (stesso progetto Unity, scena `Assets/Scenes/Purgatorio.unity`). Legge `../data/luoghi-purgatorio.json` e `../data/purgatorio/canto-NN.json`. Menu **Esplora > Costruisci WebGL Purgatorio** (la scena c'è già; **Crea scena Purgatorio** la rifà). Anche qui si costruisce tutto all'avvio:

- `Montagna.cs`: il monte (balze, cornici, scale tagliate nella roccia, i due fiumi con le cascate, il mare) e il cammino dei poeti;
- `Selva.cs`: la foresta del Paradiso terrestre, la macchia dell'Antipurgatorio, il prato e i giunchi della riva; `Vita.cs`: uccelli, foglie che cadono, la nuvola di fiori attorno al carro;
- `Cornici.cs`: le scene luogo per luogo; le figure sono in `Assets/Resources/Purgatorio/Figure/`;
- `Giorno.cs`: le ore dei tre giorni di salita, con sole, luna, stelle e foschia; ogni luogo ha la sua ora;
- `Assets/Resources/Purgatorio/`: gli shader, con le parti comuni in `Purgatorio.cginc`;
- `EsploraPurgatorio.cs`: inquadrature (`SCATTI`), viaggio, etichette, suono generato, comandi della pagina.

Le figure si rifanno con Blender 5.2 a gruppi, per esempio `blender -b --factory-startup -P strumenti/figure_purgatorio.py -- uscita.fbx anteprima.png solo=Dante,Virgilio`.

Tutto ciò che sta in una cartella `Resources` entra nella build: per questo ogni build sposta un momento in `Assets/Esclusi/` quello che serve solo all'altra cantica e poi lo rimette a posto (`Editor/EsclusioneModelli.cs`). Se Unity si chiude a metà di una build, i file vanno riportati a mano da `Assets/Esclusi/` alle cartelle di partenza.
