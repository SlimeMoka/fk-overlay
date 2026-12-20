<div align="center">

<img src="FRSearch/Assets/icon.png" alt="FRSearch" width="160">

# FRSearch

**Who killed you in the three-team battles? Now you know.**
**¿Quién te ha matado en las batallas de tres equipos? Ahora lo sabrás.**

[![Release](https://img.shields.io/github/v/release/SlimeMoka/fk-overlay?label=version)](https://github.com/SlimeMoka/fk-overlay/releases/latest)
![Dalamud API](https://img.shields.io/badge/Dalamud%20API-15-blue)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

[Español](#español) · [English](#english)

**Instalación / Installation:** [en castellano](#instalación) · [in English](#installation)

</div>

---

## Español

### Descripción

**FRSearch** es un plugin de [Dalamud](https://github.com/goatcorp/Dalamud) para FINAL FANTASY XIV. Cada vez que caes en las batallas de tres equipos, una ventana pequeña y discreta registra quién te ha dado el golpe final:

```
14:32:07  [icono]  Nombre Apellido  Ragnarok  12.345!
```

| Dato | Detalle |
| --- | --- |
| **Hora** | Momento exacto de la muerte (HH:MM:SS). |
| **Trabajo** | Icono del trabajo del asesino; al pasar el ratón muestra su nombre. |
| **Nombre** | Nombre del jugador que te ha matado. Si fue su mascota o torreta, se atribuye al jugador. |
| **Servidor** | Servidor de origen del asesino. |
| **Daño** | Daño del golpe final. `!` indica crítico y `!!` crítico directo. Al pasar el ratón muestra la habilidad usada. |

#### Opciones adicionales

Se activan con **clic derecho** sobre la ventana y están desactivadas por defecto:

- **Mostrar asesinatos**: añade una segunda lista con los jugadores que has derrotado tú, con los mismos datos y el daño de tu golpe final. Cada lista lleva su encabezado (*Muertes* / *Asesinatos*).
- **Mostrar marcador K/D/A**: asesinatos, muertes y asistencias de la partida en curso.

Desde ese mismo menú puedes bloquear la posición, elegir cuántas filas se muestran, ajustar la opacidad del fondo y vaciar las listas.

#### Privacidad

Solo lo ves tú. El plugin **no escribe nada en el chat** ni envía nada al servidor: únicamente lee los datos de combate que tu cliente ya recibe.

### Instalación

#### Requisitos

- FINAL FANTASY XIV iniciado con [XIVLauncher](https://goatcorp.github.io/), que incluye Dalamud.

#### Paso 1: añadir el repositorio

1. Con el juego abierto, escribe `/xlsettings` en el chat.
2. Entra en la pestaña **Experimental**.
3. Baja hasta **Custom Plugin Repositories** y pega esta dirección en el campo vacío:
   ```
   https://raw.githubusercontent.com/SlimeMoka/fk-overlay/main/repo.json
   ```
4. Pulsa el botón **+** que hay a la derecha.
5. Comprueba que la casilla **Enabled** de la nueva entrada está marcada.
6. Pulsa **Save and Close** (abajo a la derecha).

> Dalamud puede mostrar un aviso sobre los repositorios de terceros. Léelo y acéptalo para continuar.

#### Paso 2: instalar el plugin

1. Escribe `/xlplugins` en el chat.
2. Ve a **All Plugins** (Todos los plugins) y escribe `FRSearch` en el buscador.
3. Pulsa **Install**.
4. Escribe `/fkill test` para ver un ejemplo. Arrastra la ventana a donde prefieras y, con **clic derecho**, marca **Bloquear posición**.

#### Actualizaciones

Dalamud comprueba las actualizaciones al iniciar el juego y las instala automáticamente. No tienes que hacer nada.

#### Desinstalar

Escribe `/xlplugins`, ve a **Installed Plugins** (Plugins instalados), despliega **FRSearch** y pulsa el icono de la papelera.

#### Si añadiste una dirección anterior

La dirección del repositorio ha cambiado. Si añadiste el plugin antes del cambio, Dalamud ya no encuentra nada en la dirección vieja (da error 404) y el plugin no aparece ni se actualiza. Para arreglarlo:

1. Escribe `/xlsettings` y ve a **Experimental** → **Custom Plugin Repositories**.
2. Borra la dirección antigua del plugin con el icono de la papelera.
3. Añade la dirección nueva, marca **Enabled** y pulsa **Save and Close**:
   ```
   https://raw.githubusercontent.com/SlimeMoka/fk-overlay/main/repo.json
   ```
4. Si tenías instalada una versión anterior con otro nombre, desinstálala en `/xlplugins` → **Installed Plugins** e instala **FRSearch** desde **All Plugins**.

Tus opciones y la posición de la ventana vuelven a los valores por defecto una vez.

#### Si no aparece el plugin

- Revisa que la dirección del repositorio está copiada entera y que la casilla **Enabled** está marcada.
- Cierra y vuelve a abrir `/xlplugins`, o reinicia el juego.
- Si lo tenías cargado como plugin de desarrollo, quita su ruta en `/xlsettings` → **Experimental** → **Dev Plugin Locations** antes de instalarlo desde el repositorio.

### Comandos

| Comando | Acción |
| --- | --- |
| `/fkill` | Muestra u oculta la ventana. |
| `/fkill test` | Añade una muerte y un asesinato de ejemplo (vista previa de 30 s fuera de partida). |
| `/fkill clear` | Vacía las listas y pone el marcador a cero. |

### Limitaciones conocidas

- Si el golpe final es un **daño en el tiempo** (DoT), el juego no envía su daño como un golpe normal: el nombre del asesino es correcto, pero el daño que se muestra es el de su último golpe directo, o no aparece.
- El marcador **K/D/A** usa los avisos de derrota del propio juego, así que los asesinatos y las muertes son los mismos que en el marcador final. Las asistencias cuentan las muertes de jugadores a los que dañaste en los últimos 15 segundos; pueden variar en algún caso suelto si el juego también cuenta curas o apoyos.

---

## English

### Description

**FRSearch** is a [Dalamud](https://github.com/goatcorp/Dalamud) plugin for FINAL FANTASY XIV. Every time you fall in the three-team battles, a small, discreet overlay records who landed the killing blow:

```
14:32:07  [icon]  First Last  Ragnarok  12,345!
```

| Field | Details |
| --- | --- |
| **Time** | Exact time of death (HH:MM:SS). |
| **Job** | The killer's job icon; hover to see the job name. |
| **Name** | The player who killed you. Kills by pets or turrets are credited to their owner. |
| **World** | The killer's home world. |
| **Damage** | Damage of the killing blow. `!` marks a critical hit, `!!` a direct critical hit. Hover to see the action used. |

#### Extra options

Enabled with a **right-click** on the overlay; both are off by default:

- **Show kills**: adds a second list with the players you defeated, showing the same details and the damage of your killing blow. Each list gets its own header (*Deaths* / *Kills*).
- **Show K/D/A score**: kills, deaths and assists for the current match.

The same menu lets you lock the position, choose how many rows are shown, adjust the background opacity and clear the lists.

#### Privacy

Only you can see it. The plugin **never writes to chat** and sends nothing to the server: it only reads combat data your client already receives.

### Installation

#### Requirements

- FINAL FANTASY XIV launched through [XIVLauncher](https://goatcorp.github.io/), which includes Dalamud.

#### Step 1: add the repository

1. With the game running, type `/xlsettings` in chat.
2. Open the **Experimental** tab.
3. Scroll down to **Custom Plugin Repositories** and paste this URL into the empty field:
   ```
   https://raw.githubusercontent.com/SlimeMoka/fk-overlay/main/repo.json
   ```
4. Click the **+** button on the right.
5. Make sure the new entry's **Enabled** checkbox is ticked.
6. Click **Save and Close** (bottom right).

> Dalamud may show a warning about third-party repositories. Read it and accept it to continue.

#### Step 2: install the plugin

1. Type `/xlplugins` in chat.
2. Go to **All Plugins** and type `FRSearch` in the search box.
3. Click **Install**.
4. Type `/fkill test` to see a sample. Drag the overlay wherever you like, then **right-click** it and tick **Lock position**.

#### Updates

Dalamud checks for updates when the game starts and installs them automatically. You don't need to do anything.

#### Uninstall

Type `/xlplugins`, go to **Installed Plugins**, expand **FRSearch** and click the trash-can icon.

#### If you added an older URL

The repository URL has changed. If you added the plugin before the change, Dalamud no longer finds anything at the old URL (it returns a 404 error), so the plugin doesn't show up or update. To fix it:

1. Type `/xlsettings` and go to **Experimental** → **Custom Plugin Repositories**.
2. Delete the plugin's old URL with the trash-can icon.
3. Add the new URL, tick **Enabled** and click **Save and Close**:
   ```
   https://raw.githubusercontent.com/SlimeMoka/fk-overlay/main/repo.json
   ```
4. If you had an older version installed under a different name, uninstall it under `/xlplugins` → **Installed Plugins** and install **FRSearch** from **All Plugins**.

Your settings and window position go back to their defaults once.

#### If the plugin doesn't show up

- Check that the repository URL was copied in full and that the **Enabled** checkbox is ticked.
- Close and reopen `/xlplugins`, or restart the game.
- If you had it loaded as a dev plugin, remove its path under `/xlsettings` → **Experimental** → **Dev Plugin Locations** before installing it from the repository.

### Commands

| Command | Action |
| --- | --- |
| `/fkill` | Show or hide the overlay. |
| `/fkill test` | Add a sample death and kill (30 s preview outside a match). |
| `/fkill clear` | Clear the lists and reset the score. |

### Known limitations

- If the killing blow is **damage over time** (DoT), the game does not send its damage as a regular hit: the killer's name is correct, but the damage shown is their last direct hit, or none.
- The **K/D/A** score uses the game's own defeat notices, so kills and deaths are the same as on the final scoreboard. Assists count deaths of players you damaged in the last 15 seconds; they may be off in the odd case if the game also counts heals or support.

---

<div align="center">

Creado por / Made by **SlimeMoka**

Licencia / License: [MIT](LICENSE)

<sub>FINAL FANTASY XIV © SQUARE ENIX CO., LTD. Este proyecto no está afiliado a Square Enix. / This project is not affiliated with Square Enix.</sub>

</div>
