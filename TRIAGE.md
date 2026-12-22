# Triage consolidado

## 1. Prioridades y orden de atención

Esta clasificación es un **criterio propuesto para el reto**, no una política oficial de DSI Factory. El Anexo C indica que el nivel de servicio determina la prioridad por defecto, pero no define cómo se traduce a P1, P2 o P3.

| Orden | Hallazgo | Nivel de servicio | Prioridad propuesta | Justificación |
|---:|---|---|---|---|
| 1 | Radicación EPS | Elite | P1 | Hay una interrupción del servicio, tres ejecuciones fallidas consecutivas y 1.030 mensajes listos sin consumidores en el corte. El cliente informa que sus cuentas no aparecen radicadas y cierra facturación en dos días. |
| 2 | Autorizaciones | Elite | P2 | Aunque mantiene 42 de 42 ejecuciones exitosas, la duración indicada se duplicó, de 22 a 44 minutos, y la cola muestra 268 mensajes listos y 4 sin confirmar. Conviene investigar antes de que un servicio Elite deje de funcionar. |
| 3 | Facturación electrónica | Critical | P2 | Registró una ejecución fallida diaria del 15 al 19 y tiene 3.200 mensajes en DLQ. El tipo de error de validación de negocio está identificado, aunque no su causa raíz. Mantengo su prioridad P2, después de Autorizaciones. |
| 4 | Informes internos | Standard | P3 | Registra cinco ejecuciones fallidas y 18 mensajes en DLQ. Tres mensajes de la muestra presentan un error de plantilla, pero no tenemos evidencia de impacto crítico sobre clientes externos u otros procesos. |
| — | Kardex | Standard | Sin incidente | Las cinco ejecuciones programadas aparecen exitosas; los días sin ejecución esperada corresponden al fin de semana y la cola no muestra mensajes pendientes en el corte. Mantendría su monitoreo habitual. |

Las prioridades pueden cambiar si aparece evidencia de un impacto mayor. El orden de atención tampoco impide investigar casos en paralelo cuando sea posible.

## 2. Plan de las primeras dos horas

Estos tiempos son una guía para organizar el trabajo, **no un SLA contratado ni una promesa de resolución**.

| Tiempo | Enfoque |
|---|---|
| **0–15 min** | Revisar logs, tablero de ejecuciones y colas de Radicación EPS. Escalar al RPA Developer y a la Dirección de Operaciones de Producto tan pronto tenga información suficiente sobre el fallo, sin esperar a completar los 15 minutos. |
| **15–30 min** | Informar al cliente sobre el estado de la investigación y dar seguimiento al escalamiento. |
| **30–60 min** | Mientras espero respuesta, revisar Autorizaciones y seguir monitoreando Radicación EPS. |
| **60–90 min** | Actualizar al cliente, continuar el seguimiento con los equipos responsables y revisar Facturación electrónica si la atención del P1 lo permite. |
| **90–120 min** | Evaluar el estado de los incidentes, documentar avances y definir las siguientes acciones. |

**Responsabilidades según el contexto del reto:**

- **Operación:** revisar y documentar evidencias, monitorear el comportamiento de los procesos y colas, coordinar el seguimiento y mantener informado al cliente.
- **RPA Developer:** realizar cambios de código mediante un ticket previo.
- **Dirección de Operaciones de Producto:** coordinar el escalamiento o reinicio de infraestructura.

Para Radicación EPS no esperaría hasta el final de este plan para iniciar la recuperación. Cuando haya una corrección disponible y autorización para probarla, haría una prueba controlada con pocos registros. Antes de procesar todos los pendientes, verificaría el estado de los registros, el resultado de la prueba, la ausencia de duplicados y la estabilidad del proceso. Luego coordinaría una recuperación gradual. Si vuelve a fallar, detendría el reprocesamiento y reportaría los resultados. No asumiría que el incidente quedará resuelto dentro de las dos horas.

## 3. Qué no voy a hacer y por qué

- **No modificaría datos directamente en la base de datos:** podría alterar información o afectar su consistencia.
- **No cambiaría configuraciones ni reiniciaría servidores por mi cuenta:** una intervención no coordinada podría afectar otros procesos o empeorar el incidente.
- **No modificaría código:** según el contexto del reto, corresponde al RPA Developer y requiere un ticket previo.
- **No volvería a ejecutar el proceso sin revisar el fallo y validar las condiciones de recuperación:** una repetición prematura podría producir nuevos errores o duplicados.
- **No eliminaría ni vaciaría mensajes de las colas:** podría perderse información necesaria para procesar o investigar.
- **No reprocesaría todos los pendientes sin validar y obtener autorización:** existe riesgo de duplicados y de ampliar el impacto si las condiciones aún no son estables.
- **No daría al cliente una hora de solución sin información suficiente:** sería una estimación sin sustento.

Mi objetivo es identificar el problema y buscar posibles soluciones, no añadir retrasos mediante acciones apresuradas.

## 4. La llamada que nadie contesta

A las tres de la mañana, con Radicación EPS aún caído, el workaround sin funcionar y 40 minutos sin respuesta, el cierre de facturación del cliente está a **dos días**. Buscaría ayuda de otros compañeros e insistiría por los canales de escalamiento disponibles. Mientras tanto, seguiría monitoreando el proceso, buscaría alternativas dentro de mis responsabilidades y mantendría informado al cliente.

No haría cambios de código, datos o infraestructura ni iniciaría reprocesamientos sin autorización. Registraría a quién contacté, a qué hora, qué acciones intenté, sus resultados y el estado del incidente. Prefiero pedir ayuda e insistir antes que hacer un cambio por mi cuenta y empeorar el problema.
