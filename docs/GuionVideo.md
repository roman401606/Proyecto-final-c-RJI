# Guion del video (5 a 10 minutos)

Duración objetivo: **8 minutos**. Participan los tres integrantes.

| Tiempo | Quién | Qué mostrar |
|---|---|---|
| 0:00 – 0:30 | Roman | Presentación del equipo y del problema: un taller mecánico que controla citas, órdenes e inventario en papel. |
| 0:30 – 1:30 | Roman | **Arquitectura:** abrir `TallerMecanico.sln` y mostrar las 4 capas + pruebas. Diagrama de capas del manual técnico. Abrir el repositorio en GitHub: ramas por integrante, historial de commits, `.gitignore`. |
| 1:30 – 2:15 | Roman | **Base de datos:** script SQL, diagrama entidad-relación, un repositorio con consulta parametrizada y una transacción (`OrdenRepositorio.Insertar`). |
| 2:15 – 3:00 | Josué | **Cambio de idioma:** pantalla principal → abrir Tablero y Clientes → cambiar a English y regresar a Español (todo cambia en vivo, incluso los mensajes). |
| 3:00 – 4:00 | Josué | **CRUD en SQL Server:** buscar cliente por placa, crear cliente con error de validación (teléfono), corregir y guardar, agregar vehículo, dar de baja y reactivar. |
| 4:00 – 5:15 | Isaac | **Retos lógicos 1 y 3:** crear una orden; mostrar cómo cambian los totales al cambiar a *Urgente* y a *Garantía*, y al agregar 5 o más refacciones (descuento escalonado). Intentar agendar al mismo técnico en un horario traslapado → mensaje de conflicto; horario contiguo → se permite. |
| 5:15 – 6:15 | Isaac | **Reto 2 – Importación CSV:** importar `ejemplos/catalogo_actualizacion.csv`: vista previa con acciones, bitácora de errores por línea, duplicado; sincronizar y volver a analizar (todo "sin cambios"). |
| 6:15 – 7:00 | Josué | **Tablero y exportación:** código de colores, panel de detalle, iniciar y finalizar una orden; exportar órdenes cerradas y corte de caja a CSV y abrirlos en Excel. |
| 7:00 – 7:45 | Isaac | **Pruebas:** Explorador de pruebas → ejecutar todas (121 aprobadas), agrupar por rasgo *Unitaria* / *Integracion*. |
| 7:45 – 8:00 | Todos | Cierre y conclusiones. |

Consejos: grabar a 1080p, aumentar el tamaño de fuente del editor, cerrar notificaciones y recrear la
base antes de grabar (`TallerMecanico.exe --recrear-bd`) para que los datos de prueba tengan fechas
del día.
