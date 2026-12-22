# Diagnóstico consolidado de los anexos A, B y C

**Periodo analizado: octubre de 2026.** Este diagnóstico reúne únicamente los datos y análisis compartidos en la conversación. No se consultaron los anexos originales. Los horarios del Anexo B se conservan tal como aparecen porque su zona horaria no está especificada; solo se convierten a hora Colombia los horarios cuya referencia UTC está confirmada.

## 1. ¿Qué pasó? Línea de tiempo

La hora principal es UTC. La hora de Colombia corresponde a UTC−5. Por eso, los eventos del 17 de octubre en UTC ocurrieron durante la noche del 16 de octubre en Colombia.

### Eventos con hora UTC confirmada

| Fecha y hora UTC | Hora Colombia (UTC−5) | Evento |
|---|---|---|
| **15 oct., 10:04** | 15 oct., 05:04 | Primer mensaje reportado en la DLQ de Facturación electrónica. |
| **17 oct., 01:50** | 16 oct., 20:50 | Inicio de la ventana reportada del incidente de Radicación EPS. La ventana no equivale a la duración exacta de la ejecución. |
| **17 oct., 02:14:08** | 16 oct., 21:14:08 | Memoria del servidor en 91 % (14,6 GB / 16 GB). |
| **17 oct., 02:18:52** | 16 oct., 21:18:52 | Se reportan 780 registros procesados. |
| **17 oct., 02:22:40** | 16 oct., 21:22:40 | Memoria en 96 % (15,4 GB / 16 GB). |
| **17 oct., 02:24:17** | 16 oct., 21:24:17 | Se registra una respuesta del portal EPS de 8,4 segundos, frente a un p50 habitual de 1,2 segundos. |
| **17 oct., 02:26:03** | 16 oct., 21:26:03 | Se reportan 812 registros procesados y una medición puntual de 11 registros por minuto. |
| **17 oct., 02:29:58** | 16 oct., 21:29:58 | Memoria en 99 % (15,9 GB / 16 GB). |
| **17 oct., 02:31:14** | 16 oct., 21:31:14 | Se registra Out of memory y el sistema termina el proceso Python. El worker registra que el proceso terminó inesperadamente. |
| **17 oct., 02:34:30–03:02:11** | 16 oct., 21:34:30–22:02:11 | Se reportan 187 líneas repetidas de timeout de conexión a la base de datos, con timeout de 30 segundos. |
| **17 oct., 03:02:11** | 16 oct., 22:02:11 | Se registra un timeout de conexión a la base de datos. |
| **17 oct., 03:02:12** | 16 oct., 22:02:12 | El supervisor registra el reinicio del worker en el quinto intento de cinco. |
| **17 oct., 03:02:19** | 16 oct., 22:02:19 | Se registra otro timeout de conexión de 30 segundos. |
| **17 oct., 03:02:49** | 16 oct., 22:02:49 | El supervisor indica que se alcanzó el máximo de reintentos, detiene Radicación EPS e informa 812 de 1.842 facturas radicadas. |
| **17 oct., 03:02:50** | 16 oct., 22:02:50 | La ejecución termina con estado `FAILED`. |
| **17 oct., 03:10** | 16 oct., 22:10 | Fin de la ventana general reportada para el incidente de Radicación EPS. |
| **19 oct., 11:58** | 19 oct., 06:58 | Último mensaje reportado en la DLQ de Facturación electrónica. |
| **19 oct., 12:15** | 19 oct., 07:15 | El Cliente A reporta que sus cuentas no aparecen radicadas, observa tres días sin movimiento y comunica que su cierre de facturación es el miércoles 21 de octubre. |
| **19 oct., 12:20** | 19 oct., 07:20 | Corte confirmado del estado de las colas de mensajes. |

### Hallazgos del Anexo B: fecha conocida, hora y zona horaria no especificadas

El tablero no aporta horas de ejecución ni especifica la zona horaria de sus fechas y horarios programados. Se conservan por fecha tal como aparecen:

| Fecha del tablero | Hallazgo |
|---|---|
| **13–16 oct.** | Radicación EPS registra una ejecución exitosa cada día. |
| **14 oct.** | Primer fallo observado de Informes internos. |
| **15 oct.** | Comienzan los fallos recurrentes de Facturación electrónica: una ejecución fallida diaria del 15 al 19. |
| **16–19 oct.** | Informes internos registra fallos consecutivos. |
| **17–19 oct.** | Radicación EPS registra una ejecución fallida cada día. |
| **17–19 oct.** | Autorizaciones mantiene el 100 % de éxito mientras su duración indicada aumenta de 38 a 44 minutos. |
| **17 y 18 oct.** | Kardex registra cero ejecuciones esperadas; son sábado y domingo y su programación es de lunes a viernes. |

La programación del tablero incluye horarios, pero no es posible convertirlos ni ubicar las ejecuciones en la cronología horaria sin conocer la zona horaria de origen.

## 2. ¿Cuál es la causa raíz?

### Hechos reportados

- La memoria del servidor se registró en 91 %, 96 % y 99 % entre las 02:14:08 y las 02:29:58 UTC.
- A las 02:31:14 UTC se registraron Out of memory y la terminación del proceso Python.
- Se reporta para el proceso un valor de memoria residente anónima de `15502112kB`.

### Cálculos y conclusión principal

La memoria reportada por servidor subió **8 puntos porcentuales**, de 91 % a 99 %, en **15 minutos y 50 segundos**. El evento Out of memory y la terminación ocurrieron **1 minuto y 16 segundos** después de la lectura de 99 %.

La conversión de memoria residente anónima es:

`15.502.112 kB ÷ 1024 ÷ 1024 ≈ 14,78 GiB`

Si la capacidad del servidor corresponde a 16 GiB, el valor equivale aproximadamente al **92,4 %** de esa capacidad: `14,78 ÷ 16 × 100`.

El **agotamiento de memoria es la causa principal mejor sustentada para la interrupción inicial del proceso de Radicación EPS**. Las lecturas crecientes y el evento Out of memory sustentan esa conclusión. La terminación inesperada del proceso Python es una consecuencia comprobada del agotamiento de memoria: el registro de Out of memory coincide con la terminación del proceso y el worker registra que este terminó inesperadamente.

### Límites de la conclusión

La evidencia no explica por qué aumentó la memoria. **No permite determinar la distribución completa del consumo de memoria entre los diferentes procesos del servidor ni por qué Python alcanzó ese nivel de consumo**. No hay evidencia suficiente para afirmar que hubo una fuga de memoria.

La demora del portal EPS se registró antes de la terminación, pero no se ha demostrado que causara el agotamiento. Los timeouts de base de datos y el agotamiento de reintentos forman parte de la recuperación fallida posterior: se registraron errores de conexión, el supervisor llegó al quinto intento de cinco y finalmente detuvo el bot. Se desconoce el origen de esos timeouts. No hay evidencia de que fueran provocados por el agotamiento de memoria ni de que todos los problemas compartan una única causa.

## 3. ¿Qué hallazgos pertenecen al mismo incidente y cuáles son independientes?

Agrupar hallazgos en casos distintos facilita su investigación; no descarta que pudiera haber dependencias técnicas compartidas.

### Radicación EPS: incidente principal

**Hechos reportados**

- **Anexo A:** memoria elevada, demora puntual del portal EPS, terminación del proceso Python, timeouts y reintentos agotados.
- **Anexo B:** una ejecución fallida diaria del 17 al 19; antes, una ejecución exitosa diaria del 13 al 16.
- **Anexo C:** 1.030 mensajes listos, cero consumidores y una antigüedad de 2 días y 9 horas para el mensaje más antiguo de la cola principal; el Cliente A informa tres días sin movimiento y cuentas que no aparecen radicadas.

**Cálculos y observaciones derivadas**

En A, `1.842 − 812 = 1.030` registros restantes. C reporta 1.030 mensajes listos. También coinciden las fechas de fallos del tablero con el incidente del día 17 y la recurrencia reportada para el 18 y 19.

**Interpretación pendiente**

Los datos se agrupan como un incidente operativo de Radicación EPS. La coincidencia numérica no confirma que los mensajes sean exactamente los registros restantes ni que un mensaje represente una factura. El cero de consumidores corresponde solo al corte del 19 de octubre a las 12:20 UTC; no establece desde cuándo se daba esa condición.

### Facturación electrónica: incidente independiente

**Hechos reportados**

- **Anexo B:** una ejecución fallida diaria del 15 al 19.
- **Anexo C:** 3.200 mensajes en la DLQ, con una antigüedad de 4 días y 2 horas para el mensaje más antiguo. El resumen automático atribuye un error de validación del NIT al conjunto y señala a Cliente B.
- El primer mensaje se reporta el 15 de octubre a las 10:04 UTC y el último el 19 a las 11:58 UTC.

**Interpretación pendiente**

El problema comienza antes del incidente principal de Radicación EPS, afecta a otro cliente y tiene un error de validación de negocio identificado. Se mantiene como caso independiente. No está demostrado que las cinco ejecuciones fallidas generaran los 3.200 mensajes, ni se cuenta con una correlación por ejecución.

### Informes internos: incidente independiente

**Hechos reportados**

- **Anexo B:** cinco ejecuciones fallidas; primer fallo observado el 14 y fallos consecutivos desde el 16 hasta el 19.
- **Anexo C:** 18 mensajes en DLQ, con una antigüedad de 5 días y 1 hora para el mensaje más antiguo. Tres de la muestra presentan un error de plantilla no encontrada. No se conocen los errores de los otros 15 mensajes.
- Los identificadores de los jobs de la muestra parecen referirse a ciertos días, pero su convención no está confirmada.

**Interpretación pendiente**

La muestra no permite atribuir el error de plantilla a los 18 mensajes ni confirmar qué fallos del tablero corresponden a esos tres mensajes.

### Autorizaciones: posible degradación del servicio

**Hechos reportados**

- **Anexo B:** 42 de 42 ejecuciones exitosas. La duración indicada sube de 22 minutos el 16 a 44 minutos el 19.
- **Anexo C:** 268 mensajes listos, 4 sin confirmar, 2 consumidores y una antigüedad de 1 hora y 12 minutos para el mensaje más antiguo.

**Interpretación pendiente**

El aumento de duración junto con los mensajes listos y sin confirmar justifica investigar posible degradación. El corte puntual no demuestra que la cola estuviera creciendo ni explica la causa. Se mantiene separado de Radicación EPS, aunque ambos correspondan al Cliente A.

### Kardex: sin incidente identificado en estos datos

**Hechos reportados**

- **Anexo B:** cinco ejecuciones esperadas exitosas de cinco. Los días 17 y 18, sábado y domingo, no había ejecuciones esperadas.
- **Anexo C:** cero mensajes en la cola y un consumidor conectado.

**Interpretación pendiente**

Los datos no identifican un incidente de Kardex durante el periodo analizado y el corte disponible. No garantizan disponibilidad permanente.

## 4. ¿Qué parece un problema y qué no lo es, y qué no lo parece y sí lo es?

### Situaciones que pueden parecer fallos sin serlo

- **Kardex en 0 %:** el tablero consigna 0 % en los días 17 y 18, pero también registra cero ejecuciones esperadas y cero fallidas. Como la programación es de lunes a viernes, esos días sin ejecución no son fallos. Excluyéndolos, el resultado es 5 de 5, **100 %**.
- **DLQ sin consumidores:** las DLQ de Facturación electrónica e Informes internos no muestran consumidores. Esto no demuestra por sí solo un fallo, pues falta conocer cómo se gestionan esas colas.
- **Mensajes sin confirmar:** Facturación electrónica tiene 1 y Autorizaciones tiene 4. No equivalen automáticamente a errores; falta conocer cuánto tiempo llevan así y el comportamiento esperado del consumidor.

### Situaciones que podrían pasar desapercibidas

- **Autorizaciones:** mantiene el 100 % de éxito, pero duplica la duración indicada entre el 16 y el 19: `(44 − 22) ÷ 22 × 100 = 100 %`. Es una señal de posible degradación.
- **Facturación electrónica:** la tasa acumulada es `79 ÷ 84 = 94,0 %`, pero hubo una ejecución fallida diaria del 15 al 19 y se reportan 3.200 mensajes en la DLQ. El porcentaje acumulado oculta la repetición diaria y el volumen de mensajes acumulados.
- **Informes internos:** se registran duraciones de 2 minutos en días fallidos frente a 4 minutos en los dos días exitosos. Sin conocer cómo se calcula la duración, un valor menor no implica una mejora.
- **Radicación EPS:** el tablero muestra duraciones promedio similares entre días exitosos y fallidos. Eso no explica los fallos ni invalida la evidencia de Out of memory.
- **Tasa general:** `132 ÷ 145 = 91,0 %`. Puede ocultar problemas por proceso, como Informes internos con `2 ÷ 7 = 28,6 %` y Radicación EPS con `4 ÷ 7 = 57,1 %`, además de los fallos repetidos de Facturación electrónica. Los días sin ejecución esperada de Kardex no se cuentan en el denominador.

**Falso positivo destacado:** Kardex durante los días sin ejecución programada.  
**Señal de posible degradación destacada:** Autorizaciones, por el aumento de duración pese a mantener éxito completo.

## 5. ¿Cómo comprobaste los hallazgos?

Las comprobaciones se hicieron revisando los datos compartidos y realizando cálculos aritméticos. **No se desarrolló ni ejecutó un script de validación.**

### A. Agotamiento de memoria

- **Hipótesis inicial:** la interrupción inicial de Radicación EPS estuvo asociada al agotamiento de memoria.
- **Método:** comparar horas y porcentajes, revisar el evento Out of memory y convertir la memoria residente anónima.
- **Datos:** 91 % a las 02:14:08, 96 % a las 02:22:40, 99 % a las 02:29:58; Out of memory y terminación a las 02:31:14; memoria residente anónima de 15.502.112 kB.
- **Resultado:** aumento de 8 puntos en 15:50; terminación 1:16 después del 99 %; conversión a aproximadamente 14,78 GiB y, bajo la capacidad supuesta de 16 GiB, 92,4 %.
- **Limitaciones:** sustenta la causa de la terminación inicial, pero no el origen del consumo ni causalidad con el portal o la base de datos.

### B. Validación del rendimiento

- **Hipótesis inicial:** el valor reportado de 11 registros por minuto podría diferir del promedio entre dos lecturas de procesados.
- **Método:** dividir registros adicionales por el intervalo exacto.
- **Datos:** 780 a las 02:18:52 y 812 a las 02:26:03; diferencia de 32 registros y 431 segundos.
- **Cálculo:** `32 × 60 ÷ 431 ≈ 4,45 registros por minuto`.
- **Resultado:** 4,45 por minuto para ese intervalo, frente a una medición puntual reportada de 11 registros por minuto.
- **Limitaciones:** se desconoce el intervalo, fórmula y origen de los 11; no se declara incorrecto. Los dos valores son insuficientes para representar el rendimiento de toda la ejecución o estimar recuperación.

### C. Comparación de registros pendientes con la cola principal de Radicación EPS

- **Hipótesis inicial:** el saldo no procesado del Anexo A podría corresponder a los mensajes listos de la cola principal de Radicación EPS.
- **Método:** restar el total inicial y el procesado, y comparar con el conteo de la cola.
- **Datos:** 1.842 iniciales, 812 procesados y 1.030 mensajes listos.
- **Cálculo:** `1.842 − 812 = 1.030`.
- **Resultado:** coincidencia numérica exacta.
- **Limitaciones:** sin trazabilidad no se confirma correspondencia entre mensajes y registros o facturas.

### D. Rendimiento de Autorizaciones

- **Hipótesis inicial:** el servicio podría degradarse aunque mantenga una tasa de éxito alta.
- **Método:** comparar duración indicada y conteos de éxito.
- **Datos:** 22 minutos el 16 y 44 el 19; 42 de 42 ejecuciones exitosas.
- **Cálculo:** `(44 − 22) ÷ 22 × 100 = 100 %` de incremento.
- **Resultado:** duración duplicada sin caída observada en la tasa de éxito.
- **Limitaciones:** no se conoce la fórmula del promedio, ni hay suficientes datos para explicar la causa o establecer una tendencia de cola.

### E. Validación de Kardex

- **Hipótesis inicial:** las filas con 0 % podrían interpretarse como fallos, aunque no se esperara ejecución.
- **Método:** contrastar programación con días de semana y excluir días con cero ejecuciones esperadas.
- **Datos:** cinco ejecuciones programadas exitosas; sábado 17 y domingo 18 con cero esperadas.
- **Cálculo:** `5 ÷ 5 × 100 = 100 %`.
- **Resultado:** Kardex tuvo 100 % de éxito en las ejecuciones esperadas del periodo. Los días sin programación no cuentan como fallos.
- **Limitaciones:** el resultado se limita al periodo y los datos proporcionados.

## Conclusiones

El agotamiento de memoria es la causa principal mejor sustentada para la interrupción inicial de Radicación EPS. Los timeouts y el agotamiento de reintentos son eventos posteriores observados, pero su causa no está identificada ni vinculada causalmente al evento de memoria.

Radicación EPS muestra fallos del 17 al 19, una cola principal con 1.030 mensajes listos y un reporte del Cliente A. La coincidencia con los 1.030 registros restantes del Anexo A es exacta en número, pero no prueba correspondencia elemento por elemento. El cliente advierte un posible retraso de un mes en la cartera si no se cumple el cierre del 21 de octubre; no se ha confirmado pérdida financiera.

Facturación electrónica e Informes internos son casos separados. Para Facturación electrónica se reportan fallos diarios y 3.200 mensajes en DLQ, con un error de validación de NIT atribuido al conjunto por el resumen automático. Para Informes internos hay cinco fallos en el tablero y 18 mensajes en DLQ, pero el error de plantilla solo se observó en tres mensajes de la muestra.

Autorizaciones merece seguimiento por el aumento de duración del 100 % aunque mantenga el éxito completo. Kardex no presenta fallos en sus ejecuciones programadas dentro del periodo; sus ceros de fin de semana no son fallos. Las causas de los otros patrones y las relaciones exactas entre mensajes, ejecuciones y facturas requieren información adicional.
