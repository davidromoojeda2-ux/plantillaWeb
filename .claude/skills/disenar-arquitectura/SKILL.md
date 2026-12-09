---
name: disenar-arquitectura
description: Diseña o revisa la arquitectura de un proyecto, fase o módulo grande con método - impulsores (requisitos clave, restricciones, escenarios de atributos de calidad), diseño guiado por atributos (ADD), vistas C4 y de despliegue, tácticas, riesgos con una evaluación tipo ATAM ligera, funciones de aptitud (fitness functions) y ADR. Úsala al iniciar una fase o proyecto, al agregar un canal, integración o módulo transversal, o cuando un atributo de calidad (offline, seguridad, rendimiento, costo) esté en riesgo.
argument-hint: <proyecto, fase o tema>
---

# /disenar-arquitectura

Argumento: proyecto, fase o tema (`$ARGUMENTS`). Resultado en el documento de diseño del sistema (o un documento de arquitectura de la fase enlazado desde él), `docs/adr/` y los diagramas (rutas según el `CLAUDE.md`).

## 1. Impulsores de arquitectura
- **Requisitos funcionales clave:** los CU que más pesan en la forma (no todos).
- **Restricciones:** presupuesto e infraestructura, tamaño del equipo, normativa aplicable (tributaria, de protección de datos), conectividad, tecnologías ya decididas (ADR vigentes). Tómalas de la skill `dominio` y de la especificación.
- **Escenarios de atributos de calidad**, uno por fila y medibles:

| ID | Atributo | Fuente | Estímulo | Entorno | Respuesta | Medida | RNF |
|---|---|---|---|---|---|---|---|
| QA-1 | Disponibilidad offline | Operador | Se cae internet | Hora punta | El sistema sigue registrando operaciones | N h sin conexión, 0 operaciones perdidas | RNF-… |

Prioriza los escenarios por valor para el negocio y dificultad técnica (alta/alta primero).

## 2. Diseño guiado por atributos (ADD)
Por iteración, empezando por los escenarios prioritarios:
1. Elige el elemento a descomponer (sistema, contenedor o módulo).
2. Elige conceptos de diseño: estilos (monolito modular, hexagonal, eventos con outbox, BFF, offline-first), tácticas (caché, cola, reintento idempotente, circuit breaker, cifrado, firma) y tecnologías ya probadas en el proyecto antes que nuevas.
3. Instancia elementos, asigna responsabilidades y define interfaces (API pública o eventos, nunca tablas ajenas).
4. Registra cada decisión relevante en un ADR (skill `adr`) con al menos dos opciones comparadas.
5. Revisa qué escenarios quedaron cubiertos y cuáles siguen abiertos.

## 3. Vistas
- **C4:** contexto (nivel 1) y contenedores (nivel 2) los dibuja el `arquitecto`; componentes (nivel 3) en el diagrama de componentes; el detalle (clases, datos, secuencias) lo modela `disenador-sistema` con `/modelar-sistema`.
- **Despliegue:** diagrama de despliegue (sitios, servidores, backups, terceros).
- **Dinámica:** al menos una secuencia por escenario de calidad crítico (corte de red, proveedor externo caído, revocación de un dispositivo o credencial).
- Cada vista en PlantUML con su imagen regenerada y enlazada desde el documento.

## 4. Evaluación (ATAM ligera)
| Escenario | Decisiones que lo cubren | Punto sensible | Compromiso (trade-off) | Riesgo | No riesgo |
|---|---|---|---|---|---|

Los riesgos pasan a la tabla de riesgos del plan o al ADR con su mitigación y responsable (cargo).

## 5. Funciones de aptitud
Convierte las reglas en pruebas automáticas que el CI ejecuta:
- Límites de módulo: verificación de módulos (por ejemplo `ApplicationModules.verify()`); ArchUnit para "el dominio no depende del framework ni del ORM" y "todo puerto de entrada declara su permiso".
- Contratos: pruebas de contrato contra la carpeta de contratos.
- Rendimiento y offline: umbrales de los RNF en pruebas de carga y de corte de red.
- Seguridad: análisis de dependencias, DAST (por ejemplo ZAP) en staging.

## 6. Entrega
- Documento de arquitectura actualizado con impulsores, decisiones, vistas, riesgos y funciones de aptitud; ADR nuevos con estado "Propuesta" hasta que una persona los acepte.
- Trabajo dividido para los demás: `disenador-sistema` (modelos detallados), `contract-designer` (contratos), `devops-agent` (infraestructura), `spec-writer` (historias).
- `/revisar-consistencia` sobre lo tocado, commits atómicos `docs(arch): ...` o `docs(adr): ...` y aviso por el canal del proyecto si el `CLAUDE.md` define uno.
