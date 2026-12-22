# Mejora: alerta por consumo de memoria

Durante el diagnóstico encontré que la memoria del servidor aumentó del 91 % al 96 % y luego al 99 %, antes de que el proceso Python terminara por falta de memoria.

Elegí este problema porque considero importante identificar señales de riesgo antes de que un bot deje de funcionar, especialmente cuando afecta a un cliente Elite.

Agregué al programa un análisis independiente del consumo de memoria, con tres estados: normal, advertencia desde el 90 % y crítico desde el 95 %.

También incorporé el cálculo de aumentos y disminuciones en puntos porcentuales entre mediciones consecutivas del mismo servidor, manteniendo sus identificadores anonimizados.

Comprobé la mejora mediante nueve pruebas adicionales con datos ficticios y una ejecución local con los anexos originales. Las 35 pruebas pasaron correctamente.

La ejecución local identificó el 91 % como advertencia y el 96 % y 99 % como críticos, con aumentos de 5 y 3 puntos porcentuales.

La primera medición clasificada como advertencia por el chequeo retrospectivo precede en 17 minutos y 6 segundos a la terminación del proceso Python.

Queda pendiente validar los umbrales con el equipo responsable e integrar el chequeo a un monitoreo periódico que permita notificar las alertas. Actualmente analiza logs existentes y no realiza acciones sobre la infraestructura.
