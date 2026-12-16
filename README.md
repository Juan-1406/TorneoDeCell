# Torneo de Cell

Videojuego de acción en 2D desarrollado en Unity, con combates contra jefes, disparos, esquives y parrys. Incluye juego individual y cooperativo local, selección de niveles y guardado de progreso.

## Requisitos de Desarrollo

- Un equipo con Windows de 64 bits.
- [Unity Hub](https://unity.com).
- Unity Editor **6000.3.26f1**, instalado desde Unity Hub
- Soporte de compilación para Windows en la instalación de Unity.
- Git únicamente si deseas clonar el repositorio.
- Conexión a internet durante la primera apertura para descargar dependencias.

Una vez generado el ejecutable, no necesitas mantener Unity abierto ni tenerlo instalado en el equipo donde vayas a jugar.

## Descargar el proyecto

Descarga este repositorio desde **Code > Download ZIP** y descomprime el archivo.

También puedes clonarlo con Git:

  ```bash
git clone https://github.com/Juan-1406/TorneoDeCell.git
```
## Abrir el proyecto en Unity

1. Abre Unity Hub.
2. En **Projects**, selecciona **Add > Add project from disk**.
3. Selecciona la carpeta del proyecto que contiene las carpetas `Assets`, `Packages` y `ProjectSettings`.
4. Abre el proyecto con Unity **6000.3.26f1**.
5. Espera a que termine la importación de recursos y la compilación de scripts. La primera apertura puede tardar varios minutos.

Para probar el juego dentro del editor, abre la escena `Assets/_Project/Escenas/MainMenu.unity` y presiona **Play**.

Para generar una versión que puedas ejecutar fuera de Unity, continúa con la siguiente sección.

## Generar el ejecutable para Windows

1. En Unity, abre **File > Build Profiles**.
2. Selecciona la plataforma **Windows** y activa el perfil mediante **Switch Profile**, si corresponde.
3. Selecciona la arquitectura **Intel 64-bit** (compatible con procesadores Intel y AMD de 64 bits).
4. Conserva las escenas incluidas en la configuración del proyecto. Comprueba que `MainMenu` sea la primera escena habilitada.
5. Desmarca **Development Build**.
6. Presiona **Build**.
7. Crea o selecciona la carpeta `Build/Windows` como destino. Si se solicita un nombre para el ejecutable utiliza `TorneoDeCell.exe`.
8. Espera a que finalice la compilación.

Si Unity muestra errores rojos en la ventana **Consola** deben resolverse antes de generar el ejecutable.

## Jugar

Abre la carpeta `Build/Windows` y ejecuta `TorneoDeCell.exe`.

Desde el menú principal podrás acceder a la selección de niveles y configurar los dispositivos para jugar individualmente o en cooperativo local.

## Compartir el jeugo

Comprime la carpeta `Build/Windows` compelta en un archivo ZIP. La persona que lo reciba debe descomprimirlo antes de abrir `TorneoDeCell.exe`.

**Importante:** no compartas únicamente el archivo `.exe`. El juego necesita la carpeta `TorneoDeCell_Data`, `UnityPlayer.dll` y los demás archivos generados junto al ejecutable.

La persona que reciba la compilación no necesita instalar Unity.

## Controles

### Teclado y ratón

| Acción | Control |
| --- | --- |
| Moverse | A / D o flechas izquierda / derecha |
| Saltar | W o flecha arriba |
| Agacharse | S, flecha abajo o C |
| Dash | Espacio |
| Disparar | Clic izquierdo, Ctrl izquierdo o E |
| Parry | Clic derecho o Q |
| Apuntar | Ratón |
| Pausar | Esc |

### Mando y cooperativo local

El juego también permite utilizar mandos. Puedes consultar sus controles desde el menú de pausa.

Para jugar en cooperativo local, asigna los dispositivos a cada jugador desde la selección de jugadores. Puedes utilizar teclado y mando, o dos mandos.


## Estructura del Proyecto

- `Assets/_Project/`: Escenas, scripts y recursos del videojuego.
- `Assets/Editor/`: Herramientas de preparación y validación para Unity Editor.
- `Packages/`: Dependencias del proyecto.
- `ProjectSettings/`: Configuración y versión de Unity.
- `Builds/`: Compilaciones locales. Esta carpeta está excluida del repositorio.
