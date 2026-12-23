# Bitácora de uso de IA

## 1. Herramientas utilizadas

- **ChatGPT:** lo utilicé mediante chat para comprender el reto, revisar hallazgos, redactar los documentos a partir de mis respuestas, observaciones y decisiones, preparar instrucciones para Codex y entender el código.
- **Codex:** lo utilicé como agente con acceso al repositorio para analizar los datos proporcionados, crear los documentos aprobados, implementar funcionalidades, corregir errores y ejecutar compilaciones y pruebas.

Definí las instrucciones de trabajo mediante `AGENTS.md`, estableciendo restricciones sobre el acceso a los anexos, la protección de datos y los cambios en Git.

## 2. Tareas delegadas

Dividí el trabajo en etapas para revisar cada resultado antes de continuar:

- Análisis individual de los tres anexos y consolidación del diagnóstico.
- Organización de las prioridades, el plan de atención y los mensajes al cliente.
- Creación de la estructura del proyecto en C# con .NET 8.
- Implementación y pruebas de cada analizador por separado.
- Implementación del enmascaramiento de datos sensibles.
- Identificación y corrección de errores durante el desarrollo.
- Implementación de la mejora para detectar consumos elevados de memoria.
- Redacción y organización de los entregables.

## 3. Cómo verifiqué los resultados

ChatGPT redactó los documentos a partir de mis respuestas, observaciones y criterios. Revisé cada propuesta, solicité los ajustes necesarios y, una vez conforme con el contenido, autoricé a Codex para crear el archivo correspondiente. Algunas tareas me tomaron más tiempo porque quería entender los análisis, los cálculos y el código antes de dar por válido el resultado.

Comparé los hallazgos de la IA con mi propia revisión de los anexos. Durante el desarrollo, revisé el código, ejecuté el programa localmente y comprobé que los resultados fueran coherentes con los datos disponibles.

También revisé el enmascaramiento de la información sensible y ejecuté las pruebas automáticas. Al finalizar, pasaron las 35 pruebas implementadas.

Antes de realizar cada commit, revisé los cambios y los archivos que iba a guardar en Git.

## 4. Errores encontrados y correcciones

- **Rendimiento del bot:** identifiqué que la medición de 11 registros por minuto no tenía un intervalo de cálculo conocido. Al comparar dos registros de avance, obtuvimos 4,45 registros por minuto para ese intervalo específico. Ajustamos el análisis para no presentar ninguna de las dos cifras como rendimiento general confirmado.
- **Zonas horarias:** Codex convirtió las fechas del Anexo B a hora Colombia sin conocer su zona horaria original. Detecté esto al revisar el diagnóstico y solicité corregirlo.
- **Cronología:** encontré que faltaban eventos anteriores al 17 de octubre y que se incluían identificadores técnicos innecesarios. Solicité completar la cronología y retirar esos identificadores.
- **Lectura del CSV:** al ejecutar el programa localmente con los anexos originales, detecté un error de lectura cuya causa desconocía. Con ayuda de la IA identificamos que el archivo contenía comentarios antes del encabezado. Codex corrigió el código y agregó una prueba automática para verificar ese caso. Después ejecuté nuevamente el programa y comprobé que funcionaba.

Estos casos me ayudaron a entender la importancia de revisar los resultados de la IA y comprobarlos con los datos disponibles.

## 5. Decisiones propias

- Utilizar C# con .NET 8 porque es el lenguaje con el que tengo más experiencia y puedo explicar y modificar el código durante la entrevista.
- Priorizar Autorizaciones sobre Facturación electrónica, manteniendo ambos incidentes en P2, para investigar la degradación de un servicio Elite antes de que deje de funcionar.
- Realizar los commits manualmente para mantener el control sobre los cambios y los archivos incluidos en el repositorio.

Las demás decisiones las fui trabajando con apoyo de la IA, revisando sus propuestas y ajustándolas según mi criterio.

También consulté a un amigo con experiencia en soporte sobre los riesgos de la radicación manual, los posibles duplicados y el manejo de solicitudes de clientes. Además, busqué información sobre RabbitMQ y RPA para comprender mejor el contexto del reto.

## 6. Protección de datos

Guardé los anexos originales en una carpeta excluida de Git mediante `.gitignore` y restringí el acceso de Codex mediante `AGENTS.md`.

No compartí datos sensibles de pacientes con ChatGPT. Para el desarrollo y las pruebas utilicé datos ficticios.

Ejecuté el programa con los anexos originales únicamente de forma local y verifiqué que la salida enmascarara los datos de pacientes y generalizara los nombres de bots, colas y servidores antes de incluirla en el repositorio.

## Tres reglas

1. **Delegar tareas de apoyo:** utilizar la IA para revisar información sin datos sensibles, identificar errores, analizar o generar código y encontrar posibles soluciones que no haya considerado.
2. **Mantener el control:** no permitir que el agente acceda a información confidencial, modifique código sin autorización o realice cambios directamente en producción por su cuenta.
3. **Verificar antes de actuar:** revisar que los resultados tengan sentido, comprobar que no existan cambios no autorizados, realizar pruebas en un ambiente controlado como staging y consultar con los equipos responsables cuando puedan verse afectados otros procesos.
