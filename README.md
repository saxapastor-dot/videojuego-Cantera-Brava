# Cantera Brava

Juego de construcción y minería para Android (Unity 6000.3.8f1, render Built-in).
Todos los modelos, texturas de color, interfaz y sonidos se generan por código.

## Compilar el APK en GitHub

1. Crea un repositorio y sube **el contenido** de esta carpeta a la rama `main` (incluida `.github`).
2. En *Settings → Secrets and variables → Actions* añade:
   - `UNITY_LICENSE`: contenido completo de tu fichero `.ulf`
   - `UNITY_EMAIL` y `UNITY_PASSWORD`
   La licencia Personal se activa una vez en un ordenador con Unity Hub; ver https://game.ci/docs/github/activation
3. Pestaña *Actions → Build Android APK → Run workflow*.
4. Descarga el artefacto `CanteraBrava-APK`, cópialo al móvil e instálalo (permite "orígenes desconocidos").

El APK va firmado con la clave de depuración. Para Google Play necesitas tu propio keystore.

## Cómo se juega

| Acción | Control |
|---|---|
| Conducir / caminar | Joystick izquierdo |
| Girar cámara / zoom | Arrastrar / pellizcar en la pantalla |
| Cavar o empujar tierra | Mantener CAVAR / EMPUJAR |
| Hacer camino | Activar CAMINO y conducir |
| Puente | Mirar al río desde la orilla y pulsar PUENTE ($150 por tramo de 4 m) |
| Voladura | BAJAR → mantener TALADRO → DINAMITA → alejarse |
| Vender | Recoger rocas con la cargadora o el volquete, ir a la trituradora y DESCARGAR |

La tierra suelta montones; la roca, piedras de varios tamaños (a veces carbón u oro).
La trituradora turquesa acepta tierra, piedra y carbón; la dorada, solo oro.

## Estructura

- `Assets/Editor/MeshKit.cs`, `Modeler3D.cs`: mallas, materiales y prefabs
- `Assets/Editor/BuildMainScene.cs`: escena, luces, niebla, cámara y Canvas
- `Assets/Scripts/`: juego, interfaz, controles táctiles, efectos y sonido
- `Assets/Shaders/`: toon con color por vértice, agua, partículas y gradación de color
- `.github/workflows/build-android.yml`: GameCI
