# Cantera Brava

Juego de construcción y minería para Android (Unity 6000.3.8f1, render Built-in).
Vehículos, terreno, interfaz y sonidos se generan por código. Árboles, rocas y plantas: Kenney Nature Kit (CC0).
Fuente: Barlow Condensed (licencia OFL). Las licencias están en `Assets/ThirdParty`.

## Compilar el APK en GitHub

1. Crea un repositorio y sube **el contenido** de esta carpeta a la rama `main` (incluida `.github`).
2. En *Settings → Secrets and variables → Actions* añade `UNITY_EMAIL` y `UNITY_PASSWORD`
   (cuenta gratuita de Unity, licencia Personal; no hace falta fichero `.ulf` ni ordenador).
3. Pestaña *Actions → Build Android APK → Run workflow*.
4. Descarga el artefacto `CanteraBrava-APK`, cópialo al móvil e instálalo (permite "orígenes desconocidos").

El APK va firmado con la clave de depuración. Para Google Play necesitas tu propio keystore.

## Cómo se juega

| Acción | Control |
|---|---|
| Conducir / caminar | Joystick izquierdo |
| Girar cámara / zoom | Arrastrar / pellizcar en la pantalla |
| Cavar | Palanca derecha hacia abajo (y avanzar) |
| Soltar tierra o vender | Palanca hacia arriba (junto a la trituradora, vende) |
| Hacer camino | Activar CAMINO y conducir |
| Cruzar el río | Soltar paladas de tierra en el agua hasta hacer un paso |
| Voladura | BAJAR → mantener TALADRO → DINAMITA → alejarse |
| Ajustes | Botón del engranaje (sonido, gráficos, cámara, FPS) |

La tierra suelta montones; la roca, piedras de varios tamaños (a veces carbón u oro).
La trituradora verde acepta tierra, piedra y carbón; la roja, solo oro.

## Estructura

- `Assets/Editor/MeshKit.cs`, `Modeler3D.cs`: mallas, materiales y prefabs
- `Assets/Editor/BuildMainScene.cs`: escena, luces, niebla, cámara y Canvas
- `Assets/Scripts/`: juego, interfaz, controles táctiles, efectos y sonido
- `Assets/Shaders/`: toon con color por vértice, agua, partículas y gradación de color
- `.github/workflows/build-android.yml`: compilación con las acciones de Buildalon
- `Assets/Editor/Screenshots.cs` y `preview.yml`: capturas automáticas al subir a la rama `preview`
