# Manual de Usuario

**Sistema de Gestión para Taller Mecánico** · Versión 1.0.0

Esta guía explica, paso a paso, cómo usar cada módulo del sistema en la recepción del taller.

---

## 1. Pantalla principal

![Pantalla principal](capturas/es_01_principal.png)

Al abrir el sistema verá:

1. **Menú superior** — Archivo, Módulos, Archivos CSV y Ayuda.
2. **Selector de idioma** — cambia toda la aplicación entre Español e Inglés.
3. **Barra lateral** — acceso rápido a cada módulo.
4. **Indicadores del día** — órdenes pendientes, en proceso, retrasadas y ventas del día. Se actualizan solos cada vez que se guarda una orden (o con **F5**).
5. **Barra de estado** — nombre del negocio y fecha/hora.

Los módulos se abren en ventanas independientes: puede tener abiertos, por ejemplo, el Tablero y
Clientes al mismo tiempo.

### Atajos de teclado

| Tecla | Acción |
|---|---|
| Ctrl+1 … Ctrl+5 | Clientes, Nueva orden, Tablero, Catálogo, Técnicos |
| Ctrl+N | Nuevo registro |
| Ctrl+S | Guardar |
| Ctrl+I / Ctrl+E | Importar CSV / Exportar reportes |
| F5 | Actualizar |
| Supr | Dar de baja / quitar renglón |
| Esc | Cerrar la ventana |
| F1 | Ver todos los atajos |

---

## 2. Cambiar el idioma

En la barra superior, despliegue **Idioma** y elija **Español** o **English**. Todos los textos de
todas las ventanas abiertas (menús, botones, columnas, mensajes) cambian **al instante**, sin
reiniciar.

| Antes (Español) | Después (English) |
|---|---|
| ![Tablero en español](capturas/es_14_tablero_antes_cambio.png) | ![Tablero en inglés](capturas/es_15_tablero_despues_cambio_en.png) |

Para cambiar el idioma con el que **arranca** el sistema, vaya a *Configuración → Idioma por defecto*.

---

## 3. Clientes y vehículos

![Clientes](capturas/es_02_clientes.png)

**Buscar:** escriba en *Buscar* el nombre, teléfono, correo o la **placa** de un vehículo; la lista se
filtra mientras escribe.

**Registrar un cliente:**
1. Pulse **Nuevo (Ctrl+N)**.
2. Capture nombre, teléfono (10 dígitos; solo acepta números) y correo (opcional).
3. Marque *Cliente con membresía* si aplica (obtiene descuento en mano de obra).
4. Pulse **Guardar (Ctrl+S)**. Si falta un dato, aparece un ícono rojo junto al campo con la explicación.

**Agregar un vehículo:** con el cliente seleccionado, capture placa, marca, modelo, año y color en
*Vehículos del cliente* y pulse **Guardar vehículo**. La placa no puede repetirse.

**Dar de baja / reactivar:** **Dar de baja** oculta al cliente y sus vehículos (no se borra su
historial). Marque *Mostrar inactivos* para verlos y pulse **Reactivar**.

**Eliminar:** borra definitivamente al cliente; solo es posible si **no tiene órdenes**.

---

## 4. Órdenes de servicio

![Nueva orden](capturas/es_04_orden_edicion.png)

1. Abra **Nueva orden** (Ctrl+2).
2. Elija el **cliente**; la lista de **vehículos** muestra solo los suyos.
3. Elija el **técnico**, la **fecha** y el horario **De / A**.
4. Elija el **tipo de servicio**:
   - **Estándar** — tarifa normal.
   - **Urgente / Express** — agrega un recargo sobre la mano de obra.
   - **Garantía** — la mano de obra no se cobra; las refacciones sí.
5. Escriba el **diagnóstico**.
6. Agregue servicios y refacciones: elíjalos en la lista, indique la cantidad y pulse **Agregar** (o Ctrl+Enter). Para quitar un renglón selecciónelo y pulse **Supr**.
7. El **Resumen de costos** se recalcula al instante y muestra las **reglas aplicadas** (descuento por volumen de refacciones, membresía, recargos).
8. Opcional: **Verificar agenda del técnico** indica si el horario está libre.
9. Pulse **Guardar orden (Ctrl+S)**.

> El sistema **no permite** guardar una orden si el técnico ya tiene otra cita que se cruza con ese
> horario, y avisa cuál es. Una cita que empieza justo cuando termina otra sí se permite.

---

## 5. Tablero de órdenes

![Tablero](capturas/es_05_tablero.png)

- **Mostrar:** activas (por defecto), todas o un estatus específico. **Buscar** filtra por folio, cliente, vehículo o técnico.
- **Código de colores:**

| Color | Significado |
|---|---|
| Amarillo | Pendiente |
| Azul | En proceso |
| Verde | Finalizada |
| Gris | Cancelada |
| Rojo claro | **Retrasada**: sigue activa y su hora de término ya pasó |
| Texto rojo en negrita | Servicio **urgente** |

- Al **seleccionar una fila**, el panel derecho muestra el detalle completo de la orden.
- Botones: **Iniciar** (Pendiente → En proceso), **Finalizar y cobrar** (descuenta las refacciones del inventario), **Cancelar orden** y **Abrir / editar** (también con doble clic o Enter).
- Con *Actualizar cada minuto* el tablero se refresca solo.

---

## 6. Catálogo de servicios y refacciones

![Catálogo](capturas/es_06_catalogo.png)

Busque por código o descripción. Para agregar un elemento pulse **Nuevo**, capture código (ej.
`REF-020`), descripción, tipo, precio y existencia, y pulse **Guardar**. Las refacciones con menos de
5 piezas se resaltan en **naranja**. **Dar de baja** evita que el elemento aparezca al crear órdenes.

---

## 7. Importar el catálogo desde CSV

| Vista previa | Bitácora de errores |
|---|---|
| ![Vista previa](capturas/es_07_importar_csv.png) | ![Bitácora](capturas/es_08_bitacora_csv.png) |

1. Abra **Importar CSV** (Ctrl+I) y pulse **Seleccionar archivo…**, o **arrastre** el archivo a la ventana.
2. El archivo debe tener las columnas `Codigo,Descripcion,Tipo,Precio,Existencia` (la existencia es opcional; separador coma o punto y coma). Hay ejemplos en la carpeta `ejemplos`.
3. Revise la **Vista previa**. La columna *Acción* indica qué pasará con cada fila:
   - **Insertar nuevo** (verde) — el código no existe.
   - **Actualizar precio** (amarillo) — el código existe con otro precio; se muestra el precio actual.
   - **Sin cambios** — el código existe con el mismo precio.
4. Revise la **Bitácora de errores**: las filas con datos inválidos se descartan (con su número de línea y el motivo) **sin detener** la importación. Los códigos repetidos aparecen como advertencia (se toma la última aparición). Puede guardarla con **Exportar bitácora…**.
5. Pulse **Sincronizar con la base de datos**. Todo se guarda en una sola operación: si algo falla, no se guarda nada.

---

## 8. Reportes y exportación a CSV

| Órdenes cerradas | Corte de caja |
|---|---|
| ![Órdenes cerradas](capturas/es_09_reportes.png) | ![Corte de caja](capturas/es_10_corte_caja.png) |

1. Abra **Reportes** (Ctrl+E).
2. Elija **Órdenes cerradas** (rango *Desde / Hasta*) o **Corte de caja del día** (una fecha).
3. Pulse **Consultar (F5)** y después **Exportar CSV**. El archivo se abre correctamente en Excel (acentos incluidos) y los encabezados salen en el idioma activo.

---

## 9. Técnicos

![Técnicos](capturas/es_13_tecnicos.png)

Registre técnicos con su nombre y especialidad. Los técnicos dados de baja ya no aparecen al crear
órdenes.

---

## 10. Configuración

| General | Reglas de precio |
|---|---|
| ![General](capturas/es_11_configuracion.png) | ![Reglas](capturas/es_12_configuracion_reglas.png) |

- **General:** nombre comercial, tasa de impuesto, horario de atención, moneda, idioma por defecto y cadena de conexión (con botón **Probar conexión**).
- **Reglas de precio:** porcentajes de recargo urgente, recargo fuera de horario, descuento por membresía, cobertura de garantía y la tabla de **descuentos escalonados** (piezas mínimas → porcentaje). Puede agregar o borrar niveles directamente en la tabla.
- **Guardar** escribe los cambios en `appsettings.json`; se aplican de inmediato.
- **Valores por defecto** recarga los valores originales (pulse Guardar para aplicarlos).

---

## 11. Mensajes comunes y cómo resolverlos

| Mensaje | Qué significa | Qué hacer |
|---|---|---|
| *El técnico ya tiene la orden #N … de HH:MM a HH:MM* | El horario se cruza con otra cita | Cambie la hora o elija otro técnico |
| *El horario está fuera del horario de atención…* | La cita empieza antes de abrir o termina después de cerrar | Confirme para continuar (se cobra recargo) o cambie la hora |
| *El teléfono debe tener exactamente 10 dígitos* | Teléfono incompleto | Capture los 10 dígitos |
| *Ya existe un vehículo con la placa …* | Placa repetida | Verifique la placa o busque al cliente existente |
| *El cliente tiene historial de órdenes y no puede eliminarse* | Se intentó borrar un cliente con órdenes | Use **Dar de baja** |
| *Agregue al menos un servicio o refacción* | Orden sin renglones | Agregue elementos antes de guardar |
| *No se puede pasar una orden de «Finalizada» a …* | Las órdenes cerradas no cambian | Cree una nueva orden si es necesario |
| *N fila(s) tienen errores y se descartarán* | El CSV tiene filas inválidas | Revise la pestaña *Bitácora de errores* |
| *Atención: «…» solo tiene N pieza(s) en existencia* | Hay pocas piezas en inventario | Verifique el almacén; la orden puede guardarse |
| *No se pudo conectar con SQL Server* | El servidor no está disponible | Avise a TI o corrija la cadena en Configuración |
