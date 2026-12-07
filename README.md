# IGP_Soft

Programa para mostrar las pantallas de monitoreo del **IGP (Instituto Geofísico del Perú)** a pantalla completa, eligiendo qué se ve en cada monitor.

## Descargar e instalar

Descarga la última versión desde [Releases](https://github.com/LCV2107/IGP_Soft/releases/latest). Hay dos formas de usarlo; elige la que prefieras:

| Archivo | Cuándo usarlo |
|---------|---------------|
| **`IGP_Soft-x.y.z.msi`** — instalado | Para el equipo de monitoreo de siempre. Se instala como cualquier programa: queda en el menú Inicio y en el escritorio, y se desinstala desde *Configuración → Aplicaciones*. |
| **`IGP_Soft-x.y.z-portable.exe`** — portable | Para llevarlo en una USB o usarlo sin instalar nada. Cópialo a cualquier carpeta y ábrelo. |

**Instalado:**

1. Abre `IGP_Soft-x.y.z.msi`.
2. Pulsa **Siguiente**, elige la carpeta (o deja la que viene) y pulsa **Instalar**. Windows pedirá permiso de administrador.
3. Al terminar, deja marcada **Abrir IGP_Soft** y pulsa **Finalizar**.

**Portable:**

1. Copia `IGP_Soft-x.y.z-portable.exe` a una carpeta propia (por ejemplo, en una USB). Puedes renombrarlo como quieras, por ejemplo `IGP_Soft.exe`.
2. Haz doble clic en él. No necesita instalación.

> Si Windows muestra «Windows protegió su PC», pulsa **Más información → Ejecutar de todas formas**.

## 1. Abrir el programa

1. Abre **IGP_Soft** desde el menú Inicio o el escritorio (instalado), o con doble clic en el `.exe` (portable).
2. Aparece el panel: a la izquierda, el **menú**; a la derecha, la página **Pantallas** con **un cuadro por cada monitor**, ubicado como están físicamente. Cada cuadro muestra su número (el principal dice «Principal») y una vista previa de lo que muestra.

> Si no sabes qué monitor es cuál, pulsa **Identificar monitores**: cada pantalla mostrará su número durante 3 segundos.

## 2. Poner una pantalla en un monitor

1. Haz clic en el cuadro del monitor (o en una de sus zonas).
2. En el panel de la zona, haz clic en lo que quieres mostrar. Se abre al instante a pantalla completa en ese monitor.
3. La zona muestra una etiqueta con el nombre del enlace: punto **verde** cuando ya está en pantalla, **amarillo** mientras se abre. El borde del monitor se pone verde cuando tiene algo en vivo.

Para cambiarlo, vuelve a hacer clic en la zona y elige otra cosa. Para quitarlo, pulsa **✕ Cerrar**.

### El panel de una zona

Al hacer clic en una zona se abre un panel junto al mouse:

- **Arriba**: el monitor, la zona (con un dibujito de la grilla donde la zona elegida está en azul) y lo que muestra ahora.
- **Botones grandes** con lo más usado:

| Botón | Qué hace |
|-------|----------|
| **✕ Cerrar** | Cierra lo que muestra la zona (en una ventana adjunta dice *Soltar ventana* y la devuelve al escritorio). |
| **⤢ Ampliar** / **⤡ Volver a la grilla** | Muestra la zona en todo el monitor, o la devuelve a su lugar. |
| **◀ Atrás** · **▶ Adelante** · **⟳ Recargar** | Solo en páginas web. El panel queda abierto para pulsarlos varias veces. |
| **▤ Pestañas** | Solo en páginas web: cambiar, abrir o cerrar pestañas (ver punto 4). |
| **▦ Grilla** | *Diseñar grilla de este monitor…*, *Volver a 1 zona*, *Volver todos los monitores a 1 zona* y *No usar esta zona*. |
| **🖥 Monitor** | *Bloquear proyección*, *Omitir esta pantalla*, *Cerrar todo en este monitor* y, si hay varios monitores o corresponde, *Bloquear todos los monitores*, *Separar monitores combinados* y *Restablecer numeración*. |

- **Qué mostrar**: tu lista de enlaces como tarjetas, con una vista previa: la miniatura de las imágenes, videos y documentos (también desde IGPDesk) y, en páginas web y ventanas, una captura de la última vez que se mostraron en una zona. Las páginas web que nunca se mostraron también tienen vista previa: IGP_Soft la prepara en segundo plano, sin abrir ventanas, la primera vez que aparecen en el panel (si la página pide iniciar sesión, la vista previa muestra esa pantalla hasta que se muestre en una zona). Las ventanas que nunca se mostraron llevan un icono. Escribe para **buscar** y usa los filtros **Todo**, **Páginas web**, **Imágenes**, **Videos**, **Documentos** y **Ventanas**. Lo que ya está en esta zona dice *✓ En esta zona*; lo que está abierto en otra zona aparece atenuado con *En monitor N · zona N*.
- **Junto a Grilla y Monitor**, más botones: **⇥ Seguir a la siguiente**, **▶ Mostrar archivo** (uno o varios archivos, o una dirección web; si eliges varios se reparten en el monitor), **＋ Agregar a la lista** (agrega archivos o una dirección web a las tarjetas sin mostrarlos todavía), **▣ Adjuntar ventana** y, en páginas web y ventanas adjuntas, **⌨ Escribir**.

**Mover el panel:** arrástralo desde su parte de arriba (la franja oscura). La próxima vez se abre en el mismo lugar; si ese lugar ya no está en ninguna pantalla, se abre junto al mouse.

**Escribir en una página (por ejemplo, un inicio de sesión):** en el equipo de las pantallas, haz clic en la zona sobre el campo y escribe con el teclado. Desde otro equipo con IGPDesk usa **⌨ Escribir** (en el panel de la zona): escribe el texto y pulsa **Enviar texto** (o Enter); **⇥ Tab** pasa al campo siguiente y **↵ Enter** envía el formulario. Funciona aunque la zona no esté al frente y, si en la página no hay ningún campo elegido, escribe en el primero. El texto no se guarda en ningún lado. Si el navegador de las pantallas ya estaba abierto antes de actualizar IGP_Soft, pulsa una vez **⚙ Ajustes → Rendimiento → ⟳ Recargar todo ahora** para que **⌨ Escribir** use esta forma.

**Llenar un monitor sin volver a abrir el panel:** activa **⇥ Seguir a la siguiente** (se ve marcado en azul). Cada vez que eliges algo, el panel pasa solo a la siguiente zona libre del monitor (el dibujito de arriba marca cuál). Cuando no quedan zonas libres, se cierra. La opción se recuerda.

**Con el teclado:** escribe para buscar, **↓** o **Enter** para pasar a las tarjetas, flechas para moverte, **Enter** para elegir y **Esc** para cerrar el panel. El panel también se cierra al hacer clic fuera de él.

### Bloquear la proyección mientras organizas (candado)

Arriba a la izquierda de cada monitor hay un **🔓 candado**. Haz clic para cerrarlo (**🔒**):

- Todo lo que hagas en ese monitor (abrir, cerrar, cambiar la grilla, usar o no usar zonas, abrir un perfil) se arma **solo en el panel**: la pantalla real sigue mostrando lo de antes.
- El monitor se marca con borde **ámbar** y la etiqueta **«Sin proyectar»**; las zonas armadas muestran un punto **naranja**.
- Cuando termines, haz clic otra vez en el candado: **todo aparece de una vez** en la pantalla. Lo que no cambió no se toca (los videos no vuelven a empezar).

Para bloquear o desbloquear **todos** los monitores a la vez: clic en una zona → **🖥 Monitor → Bloquear todos los monitores**. Mientras un monitor está bloqueado no se puede ampliar una zona. El candado se olvida al cerrar IGP_Soft; si sales con monitores bloqueados, se avisa que lo armado sin proyectar se perderá.

Puedes hacer clic y usar normalmente lo que se muestra en cada zona (desplazarte, abrir menús, escribir), pero las ventanas quedan fijas en su lugar: no se pueden mover ni cambiar de tamaño.

Un enlace solo se puede abrir en un lugar a la vez: si ya está abierto, en el panel de las demás zonas aparece atenuado con el monitor donde está. La lista de enlaces no guarda dos veces el mismo archivo o la misma dirección: si abres algo con «Agregar a la lista» y ya estaba, se usa el que ya existe.

## 3. Dividir un monitor en una grilla

Arriba a la derecha de cada cuadro está el botón **⊞ 1×1 ▾**. Al hacer clic aparece una cuadrícula de 4 × 4:

1. Pasa el mouse sobre los cuadritos: se marcan en azul las **columnas × filas** que vas a usar (por ejemplo, 3 × 2 = 6 zonas).
2. Haz clic para aplicarla.

Puedes elegir cualquier combinación, desde **1 × 1** (pantalla completa) hasta **4 × 4** (16 zonas).

- Lo que ya estaba abierto **se queda en su lugar** si esa zona sigue existiendo en la nueva grilla.
- Las zonas que dejan de existir se cierran.
- Para dividir **todos los monitores igual**, usa **▦ Dividir todos…** arriba de los monitores.

**Volver al estado inicial (1 zona):** en el **⊞** de un monitor, pulsa **↺ Volver a 1 zona**; para todos los monitores, **▦ Dividir todos → ↺ Volver todos a 1 zona**. También está en el panel de la zona → **▦ Grilla**. Quedan en 1 zona, sin uniones, con todas las zonas en uso y sin zona ampliada. Se conserva lo que había en la zona de arriba a la izquierda; si se cerraría algo más, IGP_Soft pregunta antes cuántas zonas se cerrarían.

Cada zona funciona como una pantalla aparte: haz clic en ella y elige qué mostrar. La grilla de cada monitor se guarda en los perfiles.

### Diseñador de grilla: divisiones de un clic y vista previa

Para ver cómo quedará antes de cambiar las pantallas, o para armar zonas de distintos tamaños, abre el **diseñador de grilla**:

- Clic en **⊞** → **▦ Más divisiones y vista previa…**, o
- Clic en cualquier zona → **▦ Grilla → ▦ Diseñar grilla de este monitor…**

En el diseñador **nada cambia en las pantallas hasta que pulsas Aplicar**. El lienzo muestra cómo quedará el monitor: en verde las zonas que conservan lo que tienen abierto y, a la derecha, lo que se cerraría.

1. **Dividir en:** un clic en el dibujo de la división que quieres: *1×1*, *2×1*, *1×2*, *2×2*, *3×1*, *3×2*, *2×3*, *3×3*, *4×2*, *4×3* o *4×4*. Al pasar el mouse por encima, el lienzo la muestra en amarillo sobre la actual. La división elegida queda marcada en azul.
2. **Videowall:** si el monitor es un grupo de monitores combinados del mismo tamaño, aparecen además **Una zona por monitor** (por ejemplo, un videowall de 3 × 2 monitores queda en 3 × 2) y **2 por monitor**. El lienzo dibuja con una línea discontinua dónde termina cada monitor, para ver si una zona quedaría cortada por el marco.
3. **Modelos:** distribuciones con una zona grande: *Grande a la izquierda + 2*, *Grande arriba + 3*, *Grande + 3*, *Grande + 5*, *Grande + 7*. También puedes escribir **Columnas** y **Filas** (hasta 4 × 4).
4. Para retocar, **arrastra el mouse** sobre las celdas para seleccionarlas (se marcan en amarillo), o haz clic en una zona, y usa los botones:

| Botón | Qué hace |
|-------|----------|
| **⊞ Unir en una zona** | Junta las celdas seleccionadas en una sola zona más grande. |
| **⊟ Separar en celdas** | Vuelve a dividir una zona unida en sus celdas. |
| **⊘ No usar estas zonas** | Deja esas zonas vacías (se ven rayadas). Vuelve a pulsarlo para usarlas otra vez. |
| **↺ Restablecer cuadrícula** | Deshace las uniones y vuelve a la cuadrícula simple. |

5. Pulsa **Aplicar**, o **Cancelar** (o `Esc`) para dejar todo como estaba.

Las zonas en **verde** tienen algo abierto. Al unir zonas, lo que estaba abierto en la zona de **arriba a la izquierda** se queda y se agranda; antes de aplicar, el diseñador te avisa qué se cerraría.

Las zonas **sin usar** no se pueden elegir, y **Abrir en orden** las salta. También puedes desactivar una zona directamente: clic en ella → **▢ Zona → ⊘ No usar esta zona** (y para volver a usarla: clic → **✓ Usar esta zona**).

## 4. Mostrar una imagen, un video, un documento u otra página

En el panel de cualquier zona, pulsa **▶ Mostrar archivo**:

1. Elige un archivo de tu PC (imagen, video, PDF, Word o PowerPoint), o pega una dirección web.
2. Si quieres tenerlo siempre disponible, deja activado *Agregar también a la lista de enlaces*.
3. Acepta: se muestra en esa zona.

Los archivos de tu PC se **copian a la carpeta `Assets`**, junto al programa. Así siguen funcionando aunque muevas o borres el archivo original, o lleves el programa a otra PC.

### Zoom en imágenes

Una imagen se puede **acercar** y **mover** dentro de su zona:

| En la pantalla | Qué hace |
|----------------|----------|
| **Rueda del mouse** | Acerca o aleja poco a poco, hacia el punto donde está el mouse (de 100 % a 1000 %). |
| **Arrastrar** | Mueve la imagen para ver otra parte. |
| **Doble clic** | Vuelve a encajar la imagen completa. |
| **Barra al pasar el mouse** | Abajo a la derecha: **−**, el porcentaje, **+** y **Encajar**. Se oculta sola. |
| **Teclado** (después de un clic en la imagen) | `+` y `−` acercan y alejan, `0` encaja, las flechas mueven. |

Desde el panel (también manejando otro equipo con IGPDesk): clic en la zona → **🔍 Zoom**: **−**, **+**, **Encajar** y flechas para mover la vista.

El zoom y la posición **se guardan** con la zona: en la **Última sesión**, en los **perfiles** y al cambiar la grilla. Al volver a abrir el perfil, la imagen aparece igual que la dejaste. En las imágenes `.webp`, `.avif` y `.svg`, los botones del panel vuelven a cargar la imagen con la vista nueva, por eso se nota un parpadeo breve.

### Videos

Los videos empiezan solos, **sin sonido y en bucle**. Al mover el ratón sobre el video aparece una barra de controles, que se oculta sola a los pocos segundos:

| Control | Teclado |
|---|---|
| ▶ / ⏸ Reproducir o pausar (también con clic en el video) | Espacio o K |
| −10 s / +10 s y la barra de avance | ← / → (5 s; con Mayús, 30 s) |
| 🔇 / 🔊 Sonido y volumen | M · ↑ / ↓ |
| Velocidad (de 0,25× a 3×; clic derecho para bajar) | < / > |
| ↻ Bucle sí o no | L |

Para usar el teclado, haz clic una vez en el video.

### PDF y PowerPoint en modo presentación

- **PDF:** se muestra una página a la vez, ajustada a la zona y sin barras.
- **PowerPoint** (`.pptx` o `.ppsx`): se abre directamente como **presentación**, dentro de la zona, con sus animaciones.

Para pasar de página o de diapositiva, **haz clic una vez** en la zona y usa las **flechas** (→ ↓ avanzan, ← ↑ retroceden). En el PDF también sirven la rueda del ratón, Inicio y Fin. En PowerPoint, un clic también avanza, como en una presentación normal.

### Word

Los documentos de Word (`.docx`) se abren en **Word**, dentro de la zona, en modo de solo lectura (el archivo de `Assets` no se modifica).

Para Word y PowerPoint, el equipo necesita tener Microsoft Office instalado. Por seguridad, no se abren documentos con macros (`.docm`, `.pptm`) ni los formatos antiguos `.doc` y `.ppt`. Al cerrar la zona se cierra también el documento.

### Varios archivos a la vez

Puedes elegir **varios archivos** y repartirlos en un monitor de una sola vez:

- Clic en una zona → **▶ Mostrar archivo → Examinar** y elige varios archivos.
- **Arrastra** varios archivos desde el Explorador de Windows sobre un monitor del panel (si arrastras uno solo sobre una zona, se abre directamente ahí).
- En la **Galería**, elige varios y pulsa **Organizar en un monitor…** (ver punto 12).

Se abre la ventana **Organizar en un monitor**:

1. Arriba eliges el **monitor** y la **grilla**. La primera opción es la **recomendada**: la más chica donde entran todos (si la grilla actual alcanza, se queda la actual).
2. Cada archivo ya aparece en una zona libre. **Arrastra** cada uno a la zona que quieras; si lo sueltas sobre otro, se intercambian.
3. Lo que no tenga zona queda abajo, en **Sin asignar**, y no se muestra. También puedes arrastrar ahí lo que no quieras mostrar.
4. Las zonas que ya muestran algo dicen *«Se queda: …»*; si sueltas un archivo encima, dice *«Reemplaza: …»*.
5. Pulsa **Mostrar**: los archivos se copian a `Assets` y aparecen **todos a la vez** en la pantalla.

### Pestañas en las páginas web

Una zona con una **página web** puede tener hasta **6 pestañas**. Todas ocupan la zona completa (no la dividen) y se ve una a la vez:

1. Pasa el ratón por el **borde izquierdo** de la zona, en la pantalla: se despliega la barra **Pestañas**.
2. Pulsa **＋ Nueva pestaña**, escribe una dirección (por ejemplo `www.igp.gob.pe`) o elige un enlace web de la lista, y pulsa **Abrir**. Se abre en la misma zona y queda al frente.
3. Clic en una pestaña de la barra para verla; **✕** la cierra. La barra se oculta sola al quitar el ratón.

Arriba de la barra están **◀ Atrás**, **▶ Adelante** y **⟳ Recargar**, para moverte por la página como en un navegador normal. Después de hacer clic en la página, también funcionan **`Alt + ←`** (atrás) y **`Alt + →`** (adelante) en la zona que está bajo el mouse. Los mismos botones están en el panel de la zona y se les puede asignar un atajo de teclado propio (punto 13).

Desde el panel, las pestañas están en clic en la zona → **▤ Pestañas**. La zona muestra cuántas pestañas tiene (*«· 3 pestañas»*). Las pestañas solo admiten páginas web: imágenes, videos y documentos se muestran siempre uno por zona. Elegir otra cosa en el panel de la zona reemplaza la zona completa, con todas sus pestañas. Los perfiles y la sesión guardan las pestañas de cada zona.

## 5. Adjuntar una ventana de otra aplicación

Puedes poner en una zona cualquier programa que ya tengas abierto (Excel, un visor, otra aplicación de monitoreo, etc.):

1. Abre primero el programa que quieres mostrar.
2. En el panel, haz clic en la zona y pulsa **▣ Adjuntar ventana** (abajo en el panel de la zona).
3. Elige la ventana de la lista. Se coloca sin bordes y se adapta al tamaño de la zona.

Para quitarla, haz clic en la zona y pulsa **✕ Soltar ventana**: vuelve al escritorio con su tamaño y posición originales. Al salir de IGP_Soft también se devuelven todas; **nunca se cierran**.

Si guardas un perfil con ventanas adjuntas, al abrirlo se vuelven a adjuntar, siempre que esos programas ya estén abiertos.

Algunos programas cambian solos su tamaño o su posición. Si uno lo hace una y otra vez, IGP_Soft deja de acomodarlo para que no tiemble y lo deja como el programa quiere dentro de su zona; al cambiar la grilla lo vuelve a intentar.

> Las aplicaciones de la Tienda de Windows (Configuración, Calculadora…) no se pueden adjuntar. Si un programa se ejecuta como administrador, abre IGP_Soft también como administrador.

## 6. Menú y páginas

Todo se maneja desde **una sola ventana**. El menú de la izquierda cambia la página, sin abrir ventanas nuevas:

| Página | Para qué sirve |
|--------|----------------|
| **▦ Pantallas** | Los monitores y sus zonas. Arriba tiene los botones rápidos (ver abajo). |
| **☰ Enlaces** | La lista de lo que se puede mostrar (ver punto 7). |
| **▤ Galería** | Tus imágenes, videos y documentos (ver punto 12). |
| **★ Perfiles** | Guardar y abrir configuraciones completas de pantallas (ver punto 8). |
| **⇪ Exportar y copias** | .zip, versión portable, copias de seguridad y restaurar (ver punto 11). |
| **⚙ Ajustes** | Navegador, fondo de las zonas, vista previa, pantalla principal, atajos de teclado, rendimiento, qué abrir al iniciar y sesiones guardadas. Todo se aplica al instante. |

Botones rápidos de la página **Pantallas**:

| Botón | Para qué sirve |
|-------|----------------|
| **▶ Abrir en orden** | Llena todas las zonas de una vez con los enlaces de la lista, en orden. |
| **▦ Dividir todos…** | Aplica la misma grilla a todos los monitores (ver punto 3). |
| **⧉ Combinar monitores** | Une varios monitores en una sola pantalla grande (ver abajo). |
| **◎ Identificar monitores** | Muestra el número de cada monitor sobre la pantalla real. |
| **⟳ Actualizar** | Vuelve a detectar los monitores (se hace solo al conectar o desconectar uno). |
| **✖ Cerrar todas** | Quita todo lo que se está mostrando. |

Para no usar la laptop como pantalla de monitoreo, activa en **Ajustes** *No usar la pantalla principal*. Para omitir cualquier otro monitor, haz clic en su cuadro y elige **🖥 Monitor → Omitir esta pantalla**.

**Fondo de las zonas:** en **⚙ Ajustes → Pantallas → Fondo** elige **Negro** (el predeterminado) o **Blanco**. Es el color que se ve alrededor de una imagen o un video que no llena toda su zona, en las zonas vacías y en las capturas de los perfiles. Las imágenes que muestra IGP_Soft cambian al instante; las que se abren en el navegador (webp, avif, svg) y los videos lo toman al volver a abrirse.

### Cambiar el número de los monitores

Los monitores se numeran como los numera Windows. Para cambiarlo, **arrastra un monitor sobre otro** en la página **Pantallas**: el de destino se pinta de azul con *«⇄ Intercambiar con el monitor N»* y, al soltar, intercambian sus números.

El nuevo orden se guarda y se usa en todo: los nombres «Monitor 1 / 2…», **Identificar monitores**, **Abrir en orden**, la galería, los perfiles y los títulos en Alt+Tab. La posición de cada cuadro no cambia (sigue mostrando dónde está físicamente cada pantalla).

Para volver al orden de Windows: clic en una zona → **🖥 Monitor → ↺ Restablecer numeración de monitores**.

### Combinar monitores en una sola pantalla

Puedes unir **dos o más monitores** para que funcionen como **una sola pantalla grande**. Por ejemplo, dos de 1920 × 1080 lado a lado forman una de 3840 × 1080: una página puede ocupar ambos, o puedes dividirla en zonas que crucen de un monitor a otro.

1. En **Pantallas**, pulsa **⧉ Combinar monitores**.
2. Haz clic en los monitores que quieres unir (se marcan en azul). Abajo se indica el tamaño de la pantalla resultante.
3. Pulsa **Combinar seleccionados**.

En el panel aparecen como un solo cuadro, **«Monitor N · Combinado (2)»**, y funciona como cualquier otro: lo divides con **⊞**, unes zonas, amplías una zona con los atajos y lo guardas en perfiles. **Identificar monitores** muestra el mismo número en cada pantalla física del grupo.

Para volver a separarlos: clic en una zona → **🖥 Monitor → ⊟ Separar monitores combinados** (o **⧉ Combinar monitores → Separar todos**). Los perfiles recuerdan las combinaciones: al abrir un perfil, los monitores se combinan o separan solos según cómo estaban al guardarlo.

> Los monitores combinados deben formar un **rectángulo sin huecos** (por ejemplo 2 lado a lado, 2 uno sobre otro o 4 en 2 × 2) y conviene que tengan la **misma resolución**. Al combinar, se cierra lo que estaba abierto en esos monitores. Si uno se desconecta, los demás vuelven a funcionar por separado hasta que se reconecte.

### Cerrar solo un monitor

Clic en cualquier zona de ese monitor → **🖥 Monitor → ✕ Cerrar todo en este monitor**. Se cierran solo sus zonas; los demás monitores siguen igual. (**✖ Cerrar todas**, arriba, cierra todos los monitores.)

## 7. Editar la lista de enlaces

En la página **☰ Enlaces**, edita la tabla directamente. **Los cambios se guardan solos**, no hay que pulsar nada.

- Para agregar un enlace, escribe en la **última fila** (la del asterisco): un **Título** y su **dirección web**.
- **➕ Archivo de mi PC…** agrega una o varias imágenes, videos o documentos de una vez (se copian a la carpeta `Assets`).
- **▲ Subir / ▼ Bajar** cambia el orden (es el orden que usa **Abrir en orden**).
- **✖ Eliminar fila** quita el enlace seleccionado.

La primera vez la lista trae estos enlaces:

| Pantalla | Dirección |
|----------|-----------|
| Último sismo | https://ultimosismo.igp.gob.pe/ultimo-sismo |
| Reportes sísmicos | https://ultimosismo.igp.gob.pe/productos/reportes-sismicos |
| Última información volcánica (CENVUL) | https://cenvul.igp.gob.pe/ultima-informacion |
| Lahares y huaicos | https://grd.igp.gob.pe/lahares-huaicos/ |

## 8. Perfiles: guardar y abrir configuraciones

Un **perfil** recuerda cómo dejaste todo: qué monitores se usan, en cuántas zonas está dividido cada uno y qué enlace va en cada zona.

**Guardar un perfil**

1. Deja las pantallas como las quieres.
2. En la página **★ Perfiles**, escribe un nombre (por ejemplo, «Sala de monitoreo»).
3. Pulsa **★ Guardar pantallas actuales** (o Enter).

**Abrir un perfil**

- En **★ Perfiles**, haz **doble clic** en el perfil (o elígelo y pulsa **▶ Abrir este perfil**). Te lleva a **Pantallas** con todo abierto.
- También desde el icono de la bandeja: clic derecho → **Abrir perfil** (los perfiles en carpetas aparecen en un submenú con el nombre de la carpeta).

**Ver qué tiene un perfil sin abrirlo**

Pulsa la flecha **▾** a la derecha del perfil: la tarjeta se despliega y muestra la **captura de cada monitor** tal como se veía proyectado cuando guardaste el perfil (o cuando pulsaste **⟳ Reemplazar con lo actual**). La captura se toma sola al guardar y solo incluye lo que está en las zonas: las ventanas que estén encima (como el propio IGP_Soft) no aparecen, y lo que una imagen o un video no llena se ve con el fondo elegido en Ajustes. Un monitor que no proyectaba nada se muestra como **Vacío**. Si la tarjeta de video no deja capturar un video, se usa lo que se ve en la pantalla o, si algo lo tapaba, la miniatura del video. Los perfiles guardados antes de esta versión, y la **Última sesión**, no tienen captura: en su lugar se dibuja un esquema de cada monitor con su grilla y lo que se abriría en cada zona; para tener la captura, abre el perfil y pulsa **⟳ Reemplazar con lo actual**. **▴** la vuelve a cerrar. Con el teclado: **→** o **Espacio** la despliegan y **←** la cierra.

**Ordenar perfiles en carpetas**

A la izquierda está el panel **Carpetas**, como en la Galería:

| Acción | Cómo |
|--------|------|
| Crear una carpeta | **＋ Nueva carpeta** (o clic derecho en el panel). Si guardas un perfil nuevo mientras miras una carpeta, se guarda en esa carpeta. |
| Ver una carpeta | Clic en ella. **Todos** muestra todos los perfiles (y **Última sesión**); **Sin carpeta**, los que no están en ninguna. |
| Mover un perfil | **Arrástralo** a una carpeta, o elígelo y pulsa **▤ Mover a carpeta** (también con clic derecho en el perfil). |
| Renombrar o eliminar una carpeta | Clic derecho en la carpeta. Eliminarla **no borra** sus perfiles: pasan a **Sin carpeta**. |

Reemplazar un perfil con lo actual lo deja en su carpeta. **Última sesión** no va en carpetas.

**Última sesión**

El programa guarda solo lo que tienes abierto en el perfil **Última sesión**. Si cierras el programa o se apaga la PC, puedes recuperar todo abriendo ese perfil.

**Abrir algo automáticamente al iniciar**

En **⚙ Ajustes**, en *Al iniciar el programa → Abrir*, elige:

- **Nada**: el panel arranca vacío.
- **Última sesión**: vuelve a abrir lo que tenías la última vez.
- **Un perfil**: abre siempre ese perfil.

Si además activas **Iniciar IGP_Soft al encender Windows**, las pantallas se abren solas al prender la PC, sin que tengas que hacer nada.

**Acceso directo para cada perfil**

Crea un acceso directo a `IGP_Soft.exe` y, en *Destino*, agrega al final el nombre del perfil:

```
"C:\ruta\IGP_Soft.exe" --perfil="Sala de monitoreo"
```

## 9. Mantener las sesiones iniciadas

Si alguna página pide usuario y contraseña, en **⚙ Ajustes** activa **Recordar cookies e inicios de sesión de las páginas**. Así solo tendrás que iniciar sesión una vez y el programa lo recordará las siguientes veces.

Para olvidar esos datos, pulsa **Borrar sesiones guardadas**.

## 10. Usar otras ventanas, ocultar y salir

Cada monitor con contenido funciona como una **aplicación a pantalla completa**:

- Puedes abrir o pasar a otro programa con **Alt+Tab**, la barra de tareas o un clic: ese programa aparece **delante** de la pantalla de monitoreo.
- Para volver, usa **Alt+Tab** o su botón en la barra de tareas. Cada pantalla aparece como **«IGP_Soft — Monitor N · lo que muestra»**.
- Mientras usas otro monitor, la pantalla de monitoreo sigue cubriendo todo el suyo (sin la barra de tareas encima).

- La **X** del panel no cierra el programa: lo oculta junto al reloj (icono azul **IGP**). Las pantallas siguen mostrándose.
- **Doble clic** en ese icono vuelve a mostrar el panel.
- Para cerrar el programa y todas las pantallas: clic derecho en el icono → **Salir**.
- Si abres `IGP_Soft.exe` cuando ya está abierto, solo aparece el panel que ya estaba abierto.

## 11. Exportar, versión portable y copias de seguridad

En la página **⇪ Exportar y copias**. Todo incluye tus enlaces, perfiles, ajustes y la carpeta `Assets`, con la misma estructura de carpetas.

| Opción | Qué hace |
|--------|----------|
| **Comprimir en .zip…** | Crea un solo archivo `.zip` para guardar o enviar. |
| **Crear versión portable…** | Crea una carpeta con el programa y todo lo necesario. Cópiala a otra PC (o a una USB) y abre `IGP_Soft.exe`: funciona tal cual. |
| **Copia de seguridad…** | Copia todo en una carpeta nueva con la fecha y hora en el nombre (por ejemplo `IGP_Soft_Copia_2026-10-06_1530`). Nunca sobrescribe nada. |
| **Restaurar…** | Recupera enlaces, perfiles, ajustes y Assets desde un `.zip`, una copia de seguridad o una versión portable. |

Antes de exportar puedes activar, en *Incluir también*:

- **Sesiones guardadas**: incluye las cookies e inicios de sesión del punto 9. Viene desactivado porque son datos sensibles.
- **El programa dentro del .zip**: agrega `IGP_Soft.exe` al `.zip`, para poder usarlo directamente en otra PC.

Si algún enlace apunta a una imagen o video que todavía está fuera de `Assets`, el programa te ofrece copiarlo antes de exportar.

**Al restaurar**, el programa cierra las pantallas abiertas y, antes de reemplazar nada, guarda una copia automática de lo que tenías en la carpeta `Copias de seguridad`. Si te equivocaste, puedes volver atrás restaurando esa copia.

## 12. Galería de recursos

En la página **▤ Galería** ves todo lo que hay en la carpeta `Assets` con su miniatura (imágenes y videos).

- **➕ Agregar archivos…**: elige imágenes, videos o documentos de tu PC; se copian a `Assets`. También puedes **arrastrarlos** a la galería. Si tienes una carpeta elegida, lo agregado entra en esa carpeta.
- **Buscar** por nombre y **filtrar** por Imágenes, Videos o Documentos y otros.
- Al elegir un elemento ves su **vista previa** grande, su tamaño, la fecha y si se usa en algún enlace o perfil. Los que están en uso aparecen en **verde**.
- Para elegir **varios**, usa **Ctrl** o **Mayús** (o **Ctrl + A** para todos).

### Carpetas

A la izquierda está la lista de **Carpetas**: *Todos*, *Sin carpeta*, las tuyas y, si llegaron archivos desde otro equipo, *Recibidos del otro equipo*.

- **＋ Nueva carpeta** crea una. Con clic derecho sobre una carpeta puedes **renombrarla** o **eliminarla** (sus archivos no se borran: pasan a *Sin carpeta*).
- Para **mover** archivos, arrástralos sobre una carpeta, o usa **Mover a carpeta ▾** (también con clic derecho sobre los archivos).
- Las carpetas son propias de IGP_Soft: los archivos no se mueven en el disco, así que los enlaces y perfiles que los usan siguen funcionando.

Con los elementos elegidos puedes:

| Botón | Qué hace |
|-------|----------|
| **Organizar en un monitor…** | Abre la ventana para repartirlos en las zonas de un monitor (ver punto 4, *Varios archivos a la vez*). |
| **Mostrar en una zona ▾** | Con uno solo: elige el monitor y la zona y se abre ahí al instante. |
| **Mover a carpeta ▾** | Los pasa a otra carpeta o a *Sin carpeta*. |
| **Agregar a la lista de enlaces** | Lo suma a la lista, para usarlo desde cualquier zona o con **Abrir en orden**. |
| **Abrir con el reproductor / visor** | Lo abre con el programa de Windows (útil para ver un video completo). También con doble clic. |
| **Eliminar de Assets** | Los borra (también con la tecla **Supr**). Si se usan en enlaces o perfiles, te avisa antes. |

## 13. Ampliar una zona a todo el monitor (atajos de teclado)

Cuando un monitor está dividido, puedes **ampliar una zona** para que ocupe **todo el monitor** y verla en detalle. Las demás zonas siguen funcionando detrás. Después la vuelves a su lugar.

**Con el teclado** (funciona desde cualquier programa, aunque el panel esté oculto):

1. Pon el mouse sobre la zona que quieres ver en grande.
2. Pulsa el atajo:

| Atajo | Qué hace |
|-------|----------|
| `Ctrl + Alt + Enter` | Amplía la zona que está bajo el mouse a todo el monitor. |
| `Ctrl + Alt + Retroceso` | Vuelve a la grilla (cada zona a su lugar). |
| `Ctrl + Alt + AvPág` | Amplía la zona siguiente de ese monitor. |
| `Ctrl + Alt + RePág` | Amplía la zona anterior. |
| `Ctrl + Alt + P` | Muestra u oculta el panel (también cuando está oculto en la bandeja). |

**Con el mouse:** clic en la zona (en el panel) → **⤢ Ampliar**. Para volver: clic → **⤡ Volver a la grilla**.

En el panel, la zona ampliada se marca con la etiqueta amarilla **«Ampliada al monitor»** y las demás aparecen como **«detrás»**.

**Cambiar los atajos:** en **⚙ Ajustes → Atajos de teclado**:

1. Haz clic en el atajo que quieres cambiar (dice *Pulsa la combinación…*).
2. Pulsa la nueva combinación. Debe incluir **Ctrl** o **Alt**.
3. Se guarda al instante. Con **Retroceso** lo dejas *Sin asignar*; con **Esc** cancelas.

También puedes asignar atajos a **Abrir en orden**, **Cerrar todas las ventanas**, **Cerrar todo en el monitor bajo el mouse**, **Bloquear o desbloquear el monitor bajo el mouse**, **Bloquear o desbloquear todos los monitores** y, para la página web bajo el mouse, **atrás**, **adelante** y **recargar** (vienen sin asignar). Si la combinación ya la usa otra acción, el programa pregunta si quieres pasársela; si la usa otro programa de Windows, aparece en rojo como **Ocupado**. **↺ Restaurar atajos predeterminados** vuelve a los de la tabla.

> En teclados en español, `Ctrl + Alt` funciona como `AltGr`. Evita combinaciones con letras o números que escriben símbolos (por ejemplo `AltGr + Q` escribe **@**), porque dejarían de escribirse.

## 14. Rendimiento y memoria

IGP_Soft está pensado para muchas pantallas abiertas a la vez sin agotar la memoria del equipo:

- **Un solo navegador para todas las zonas.** Cada zona es una ventana del mismo navegador, en lugar de un navegador completo por zona. Si cierras una zona, las demás siguen funcionando.
- **Navegador «liviano».** Se desactivan servicios que no hacen falta para mostrar pantallas (telemetría, sincronización, actualizaciones de componentes, precarga de páginas) y se limita la cantidad de procesos internos.
- **Imágenes y PDF sin navegador.** Las imágenes de tu PC (JPG, PNG, GIF, BMP) y los PDF se muestran directamente en IGP_Soft, sin abrir un navegador. Los videos y las páginas web siguen usando el navegador.
- **Lo que no se ve, no trabaja.** Cuando amplías una zona (punto 13), las de detrás se ocultan y el navegador deja de dibujarlas hasta que vuelves a la grilla. Lo mismo pasa con las pestañas que no están al frente: siguen cargadas, pero no consumen al dibujar.
- **Videos vigilados.** Si un video pierde muchos cuadros (va a tirones), IGP_Soft lo anota en el archivo `IGP_Soft.diagnostico.log`, con el monitor, la zona y el tamaño del video.
- **Videos sin imagen.** Si a los pocos segundos de abrirse un video no muestra ninguna imagen (la zona queda en negro), IGP_Soft lo anota en el diagnóstico y vuelve a abrir esa zona una vez. Si sigue igual, la deja como está y te avisa en el panel.

Si algo falla con los videos, en **⚙ Ajustes → Rendimiento** pulsa **▤ Abrir el diagnóstico**: se abre la carpeta con el archivo `IGP_Soft.diagnostico.log` seleccionado, listo para enviarlo. Conviene reproducir el problema una vez antes de enviarlo.

En la página **Pantallas**, el chip **Memoria navegador** muestra cuánta RAM usan las pantallas en este momento (también aparece en la tarjeta de estado del menú). Se pone **amarillo** si pasa de la mitad de la RAM del equipo.

En **⚙ Ajustes → Rendimiento**:

| Opción | Para qué sirve |
|--------|----------------|
| **Usar la tarjeta de video** | Viene activada. Desactívala solo si la tarjeta de video es débil o da problemas. Si hay páginas abiertas, IGP_Soft pregunta si quieres reabrirlas ahora para que el cambio se aplique. |
| **Recargar** | *Nunca*, o *cada 6, 12 o 24 horas*. Cierra y vuelve a abrir todas las pantallas en el mismo lugar, para liberar la memoria que las páginas acumulan con los días. Útil en equipos que pasan días encendidos. |
| **⟳ Recargar todo ahora** | Hace esa recarga en el momento. Las pantallas desaparecen unos segundos y vuelven solas. |
| **▤ Abrir el diagnóstico** | Abre la carpeta del archivo `IGP_Soft.diagnostico.log`, para enviarlo cuando algo falla. |

## 15. Actualizaciones

IGP_Soft revisa si hay una versión nueva al iniciar y cada 6 horas. **Nunca se actualiza solo:** te avisa y tú decides cuándo.

Cuando hay una versión nueva:

- Aparece un aviso junto al reloj y una barra azul en **Pantallas**: *«Hay una versión nueva de IGP_Soft»*.
- Pulsa **Ver novedades y actualizar** (o haz clic en el aviso). Se abre **⚙ Ajustes → Actualizaciones** con lo que trae la versión nueva.
- Pulsa **⇩ Descargar e instalar**. IGP_Soft descarga la versión, comprueba que el archivo esté intacto, guarda una copia de tus datos, se cierra y **vuelve a abrirse solo con las mismas pantallas**.
- Si lo tienes **instalado**, Windows pedirá permiso de administrador antes de instalar la versión nueva. Si lo tienes **portable**, se actualiza el mismo `.exe`.
- Tus enlaces, perfiles, ajustes, imágenes y sesiones **no se tocan**.

Si no quieres actualizar todavía, cierra la barra con **✕**: no volverá a aparecer para esa versión (seguirá disponible en Ajustes).

En **⚙ Ajustes → Actualizaciones** también puedes:

| Opción | Para qué sirve |
|--------|----------------|
| **Canal** | **Estable**: solo versiones aprobadas (recomendado). **Experimental**: también versiones de prueba, para quien prueba las novedades antes. |
| **Avisarme cuando haya una versión nueva** | Apágalo si no quieres avisos (puedes seguir buscando a mano). |
| **⟳ Buscar actualizaciones** | Revisa en el momento. |
| **↶ Volver a la versión anterior** | Si la versión nueva da problemas, vuelve a la que tenías con un clic (solo en la versión portable). |

> Si IGP_Soft está en una carpeta donde no se puede escribir (por ejemplo, una USB bloqueada), te ofrecerá abrir la página de descarga para actualizar a mano.

## 16. Manejar las pantallas de otro equipo (con LCVDesk)

Desde LCVDesk puedes manejar las pantallas de otro PC con IGP_Soft como si estuvieras sentado frente a él. Los dos equipos deben tener IGP_Soft instalado y **con la misma versión**.

1. En LCVDesk, conéctate al otro equipo y, en **Complementos**, elige **IGP_Soft**.
2. Se abre un panel de IGP_Soft con el nombre del otro equipo arriba a la izquierda (*«Controlando PC-SALA»*). Ahí ves sus monitores, sus enlaces y sus perfiles.
3. Lo que hagas en ese panel ocurre en las pantallas del otro equipo: abrir y cerrar enlaces, dividir en grillas, **Abrir en orden**, **Cerrar todas**, guardar y abrir perfiles. La vista previa de cada monitor muestra lo que tiene en pantalla.
4. Cierra ese panel cuando termines. Las pantallas del otro equipo **siguen abiertas**.

Mientras alguien lo maneja a distancia, el panel del otro equipo muestra **«Controlado desde [equipo]»** y queda bloqueado. Se libera solo al terminar la conexión.

A distancia también funcionan el **candado** de cada monitor, las **pestañas** de las páginas web (desde **▤ Pestañas** en el menú de la zona) y **Organizar en un monitor**. Los avisos (por ejemplo, *«El enlace ya está abierto en otra zona»*) aparecen en **tu** panel, abajo a la derecha, y no en las pantallas del otro equipo.

### Enviar imágenes, videos y documentos al otro equipo

Desde el panel remoto puedes usar archivos de **tu** equipo en las pantallas del otro:

- **Galería → Enviar a la reserva…** (o arrastra los archivos a la Galería): los copia al otro equipo sin abrirlos todavía. Así los tienes listos para cuando los necesites.
- **➕ Agregar → Archivo o URL…** en una zona, con un archivo de tu equipo: lo copia y lo abre en esa zona. Con **Varios archivos** o con **Organizar en un monitor**, copia cada uno y los muestra todos juntos al final. Mientras se copia, la zona muestra *«Copiando al otro equipo… 45 %»*.
- **Enlaces → Archivo de este equipo**: lo copia y lo agrega a la lista de enlaces del otro equipo.

Cada archivo se copia **una sola vez**. Si el otro equipo ya lo tiene, se usa al instante, y los perfiles que lo usan se abren sin volver a copiar nada, aunque no haya conexión. Si la copia se corta, al volver a enviarlo sigue desde donde quedó. Con **Cancelar** se detiene y no queda nada a medias.

Los archivos recibidos se guardan en la carpeta `Assets\Remoto` del otro equipo y no se borran solos. Se pueden eliminar desde la Galería remota, salvo los que use alguna zona, enlace o perfil.

Solo se pueden enviar imágenes (jpg, png, gif, webp, bmp, avif, svg), videos (mp4, m4v, mov, webm, mkv, ogv), PDF, Word (docx) y PowerPoint (pptx, ppsx). Los documentos con macros, los programas y los scripts **nunca** se envían. Para abrir Word o PowerPoint, el otro equipo necesita tener Office instalado. En el equipo controlado, en **Ajustes → Control remoto**, se elige el tamaño máximo por archivo (2 GB si no se cambia).

> Por seguridad, a distancia solo se pueden abrir direcciones web (http o https), imágenes, videos, PDF y documentos de Word o PowerPoint de la carpeta `Assets` del otro equipo, o enlaces que ya estén en su lista.

Para pasar diapositivas o manejar un video del otro equipo, haz clic en esa zona dentro de LCVDesk y usa el teclado como si estuvieras allí.

> Si las versiones no coinciden, IGP_Soft te dirá qué versión tiene cada equipo. Actualiza el que esté atrasado (punto 15).

## Dónde se guardan tus datos

- **Instalado:** en `%LocalAppData%\IGP_Soft` (cada usuario de Windows tiene los suyos). Desinstalar el programa **no** borra tus datos.
- **Portable:** en la misma carpeta que el `.exe`. Si copias la carpeta completa a otra PC, se conservan tus enlaces, perfiles y ajustes.

Para pasar tus datos de una forma a la otra, usa **⇪ Exportar y copias → Copia de seguridad** en una y **Restaurar** en la otra.

| Archivo | Contiene |
|---------|----------|
| `IGP_Soft.enlaces.txt` | La lista de enlaces |
| `IGP_Soft.perfiles.json` | Los perfiles guardados |
| `IGP_Soft.config.txt` | Navegador elegido y otros ajustes |
| `IGP_Soft.galeria.json` | Las carpetas de la galería |
| `IGP_Soft.perfiles.capturas\` | Las capturas de los monitores que muestra la vista previa de cada perfil |
| `IGP_Soft.enlaces.capturas\` | Las vistas previas de las páginas web y ventanas que muestran las tarjetas del panel de zona |
| `Assets\` | Imágenes, videos y documentos que agregaste |
| `IGP_Soft_Datos\` | Sesiones iniciadas (solo si activaste el punto 9) |
| `Copias de seguridad\` | Copias automáticas hechas antes de restaurar o actualizar |
