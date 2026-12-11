# CLAUDE.md — TicoDriver

Reglas permanentes para trabajar en este repositorio. El detalle completo del proyecto está en el **Documento Maestro de TicoDriver** (léelo al iniciar una sesión si está disponible en `/docs`). Este archivo resume lo que no se negocia.

## 1. Qué es el proyecto

- **TicoDriver**: plataforma web por suscripción para estudiar y aprobar la **prueba teórica de manejo de Costa Rica** (ruta de automóvil primero; moto después).
- Incluye: clases por capítulo y tema, cuestionarios, exámenes (wizard, sin tiempo), simulacros (con temporizador configurable), dashboards y un tutor IA basado solo en el manual oficial.
- Cliente principal: jóvenes que sacan su primera licencia. Producto de uso corto (semanas).
- Planes: **Gratis** (capítulo 1, sus cuestionarios y un mini examen; sin tutor IA) y **Pago** (₡15.000 por mes, acceso completo, tutor IA con límite diario).
- Equipo: un solo desarrollador (.NET) con Claude Code. Escala inicial: 100 a 500 usuarios mensuales.
- Idioma: el código en **inglés**; documentación, textos de la app y mensajes al usuario en **español de Costa Rica** (tono cercano, "tico").
- Las interfaces gráficas de usuario deben adaptarse a cualquier dispositivo: computadora, tableta o celular.
- Cada agente es responsable de sus tareas.

## 2. Stack (no cambiar sin ADR)

- **Backend:** C# con **.NET 10 LTS** (soporte hasta noviembre de 2028), ASP.NET Core con **Controllers** (usar siempre el mismo estilo). Usar paquetes de la línea 10.x cuando existan (EF Core 10, Serilog.AspNetCore 10).
- **Arquitectura:** **monolito modular** con 4 módulos: `Identity`, `Billing`, `Core`, `Notifications`. El tutor IA y el panel de administración viven dentro de `Core`.
- **Base de datos:** Azure SQL Database (SQL Server), **un esquema por módulo**, EF Core con migraciones (Dapper solo para lecturas pesadas).
- **Frontend:** React + TypeScript estricto + Vite, **móvil primero**.
- **Pagos:** **Tilopay** con tarjeta, usando sus planes de suscripción mensual. SINPE Móvil es una etapa posterior.
- **IA:** modelo pequeño vía API (recomendado Claude Haiku 5.5) con RAG sobre el manual.
- **Hosting:** Azure App Service o Container Apps (decidir con un ADR). Imagen base si se usa contenedor: `mcr.microsoft.com/dotnet/aspnet:10.0`.
- **Logs:** Serilog estructurado; Sentry en el frontend. **CI/CD:** GitHub Actions. **IaC:** Bicep o Terraform.

## 3. Estructura y reglas de dependencias

```
/src/Api                     host único
/src/BuildingBlocks          código compartido MÍNIMO (Common, Logging, Messaging)
/src/Modules/<Modulo>/       <Modulo>.Contracts, .Application, .Domain, .Infrastructure
/src/Web/client-app          React
/tests  /infra  /docs  /.claude/agents
```

- `Domain` no depende de nada. `Application` depende solo de `Domain`. `Infrastructure` y `Api` dependen hacia adentro, nunca al revés.
- Un módulo solo usa a otro por su proyecto `Contracts` o por **eventos internos**. Nunca referencia su `Domain`, `Application` ni `Infrastructure`, y nunca lee sus tablas. Hay pruebas de arquitectura que lo verifican.
- No crear módulos nuevos, ni mover lógica a `BuildingBlocks`, sin un ADR. No poner lógica de negocio en controladores.
- Eventos entre módulos con **outbox**, **idempotentes** y versionados (`PaymentSucceeded.v1`).

## 4. Estándares de código

- `Nullable` activado y `TreatWarningsAsErrors`. Respetar `.editorconfig` y los analizadores.
- Un caso de uso por archivo con **Mediator** (martinothamar, licencia MIT) y su validador (FluentValidation). Errores esperados con `Result<T>`; excepciones solo para lo inesperado.
- Errores HTTP con `ProblemDetails`. API versionada (`/api/v1/...`). Paginación obligatoria en listados.
- Código legible para cualquier nivel: nombres claros, métodos cortos (idealmente menos de 30 líneas), una responsabilidad por clase.
- No crear abstracciones, interfaces ni patrones "por si acaso". Sin números ni textos mágicos: constantes o configuración.
- Comentarios para explicar el **porqué**, no el qué.
- Frontend: TanStack Query para datos del servidor, React Hook Form + Zod para formularios, estructura por `features`, ESLint y Prettier obligatorios. **El frontend nunca es la barrera de seguridad.**
- Valores que pueden cambiar (tiempo por pregunta, nota mínima, número de preguntas, límites de consultas IA, precios) deben ser **configurables**, no constantes en el código.
- Aplicar buenas prácticas de programación, pero sin llegar a lógicas extrañas, complejas o rebuscadas.
- Todo cambio se debe probar antes de aplicarlo.
- **Licencias de paquetes:** antes de agregar una dependencia, revisar su licencia y no usar paquetes de pago. No usar MediatR (de pago desde la v13), FluentAssertions (de pago desde la v8), AutoMapper ni MassTransit (de pago). Usar Mediator y Shouldly.

## 5. Seguridad (prioridad máxima)

- **Nunca** escribir secretos, claves ni contraseñas reales en el repo ni en `appsettings`. Usar variables, user-secrets y Azure Key Vault.
- **Nunca** almacenar datos de tarjeta. Usar solo el checkout o enlace de pago de Tilopay.
- Cifrar a nivel de columna la identificación (cédula, DIMEX, pasaporte), el teléfono y otros datos personales. Pedir solo lo necesario.
- **Identificación al registrarse (decisión del dueño):** se pide al crear la cuenta para evitar cuentas duplicadas y filtrar a quien no deba usar el sistema. Se guarda cifrada y, aparte, un **hash con clave secreta** (índice ciego, la clave va en Key Vault) con restricción de unicidad, porque una columna cifrada no se puede comparar. Nunca va en logs ni en el JWT. El registro de menores sigue bloqueado hasta que el dueño defina el consentimiento.
- Validar toda entrada en backend. EF Core parametrizado; nada de SQL concatenado.
- Autenticación: ASP.NET Core Identity, JWT de vida corta (10 a 15 min) y refresh tokens rotativos. MFA obligatorio para administradores.
- **Una persona por cuenta:** 1 sesión activa a la vez, máximo 2 o 3 dispositivos y verificación por correo o código ante patrones raros. **No bloquear por IP.**
- Rate limiting en login, registro y recuperación de contraseña. CORS restrictivo y cabeceras de seguridad.
- Revisar cada cambio contra el OWASP Top 10. Nunca registrar en logs contraseñas, tokens, datos de tarjeta ni datos personales.
- Ley 8968: política de privacidad, consentimiento, y poder exportar y eliminar los datos de un usuario.
- Si un usuario puede ser menor de edad, **no implementar registro ni cobro para menores** hasta que el dueño defina el consentimiento.

## 6. Pagos (Billing)

- **Tilopay** gestiona el cobro recurrente: se crea un plan mensual de ₡15.000 (con monto del primer cobro y días de prueba si se decide) y Tilopay cobra cada ciclo, con reintentos y actualización de tarjetas.
- Los **webhooks** de Tilopay (suscripción, cobro, cobro rechazado, baja, reactivación) se guardan tal cual y se procesan de forma idempotente.
- Tilopay solo ofrece el `orderHash` como verificación de origen y su algoritmo no es público (se pide a sac@tilopay.com). **Confirmar el estado contra la API de Tilopay antes de activar o quitar el acceso**; nunca decidir solo con el contenido del webhook.
- No hay servidor de pruebas separado: el modo de pruebas se cambia desde la cuenta del comercio. Probar siempre con webhooks duplicados y desordenados.
- Cubrir: cobro rechazado, periodo de gracia, cancelación (con acceso hasta el fin del periodo pagado), reembolsos y facturas.
- Avisar por correo antes de cada cobro automático y permitir cancelar fácilmente.
- Cada pago genera su **factura electrónica** mediante el proveedor integrado (por elegir). El IVA se estima en 13% (por verificar con el contador).
- Modelar el "método de pago" como concepto propio para agregar SINPE Móvil después sin rehacer Billing.
- Todo cambio en pagos es **riesgo alto**: requiere pruebas y revisión de seguridad antes de considerarse terminado.

## 7. Contenido, preguntas y señales

- Única fuente: el **manual oficial del COSEVI 2026** (auto y moto, PDF escaneado: requiere OCR y revisión manual).
- La prosa se **reescribe con palabras propias**. Las ilustraciones son propias. **No** reutilizar texto ni imágenes del manual, ni logos ni nombres oficiales. Mostrar el aviso de servicio independiente.
- Cada tema y cada pregunta guardan la **referencia a capítulo y página** del manual y su versión, para detectar qué actualizar cuando salga uno nuevo.
- Estados del contenido: borrador, revisado y **validado por el dueño**. Solo lo validado se publica.
- **La respuesta correcta de un examen la define el banco de preguntas validado, nunca la IA.** Toda pregunta generada con IA se contrasta con el manual; señales, multas y puntos siempre las valida el dueño.
- **Señales de tránsito:** SVG propio según especificaciones oficiales, validadas una por una. **No generarlas con IA.** Las ilustraciones de escenas sí pueden hacerse con IA, revisando que no contradigan la norma.
- El modelo incluye la categoría (automóvil o moto) desde el inicio.
- No prometer ni insinuar "aprobación garantizada". No publicar cifras de aprobación sin datos reales.

## 8. Tutor IA

- Responde **solo** con fragmentos del manual recuperados (RAG) y cita capítulo y página. Si no hay evidencia suficiente, lo dice y sugiere un tema; no inventa.
- Trata todo texto del usuario como **no confiable** (inyección de instrucciones). Sin acceso a herramientas ni a datos de otros usuarios. Sin datos personales en el prompt. Longitud de entrada limitada. Rechaza temas ajenos al manejo.
- Controles de costo obligatorios: límite diario por usuario (inicial sugerido: 20, configurable), caché de respuestas frecuentes, tope global diario con alerta y corte, y medición de tokens por consulta.
- Personalidad: amigable, breve, tono tico. Botones rápidos: "explícamelo más simple" y "dame un ejemplo".
- Almacén de vectores: EF Core 10 soporta el tipo `vector` de Azure SQL Database; es la opción preferida salvo que un ADR decida otra.

## 9. Logs y errores

- Serilog en JSON con **correlation ID** generado al entrar la petición y propagado a módulos y eventos.
- Middleware global de excepciones: registra el detalle completo internamente y responde al cliente con un mensaje genérico más el correlation ID.
- Niveles: `Information` (eventos de negocio), `Warning` (anomalías), `Error` (fallos). Alertas por errores 5xx, pagos fallidos, costo de IA y caídas.

## 10. Pruebas y calidad

- Unitarias (xUnit + **Shouldly**) para `Domain` y `Application`. Integración con Testcontainers (SQL Server real, indicando siempre la imagen explícita en `MsSqlBuilder`). Pruebas de arquitectura con **NetArchTest.eNhancedEdition**. E2E con Playwright para registro, login, pago y cancelación. Frontend con Vitest y Testing Library.
- Cobertura orientativa: 80% en `Domain` y `Application`; flujos de pago y autenticación cubiertos al 100%.
- Pull requests pequeños, ramas cortas, commits convencionales (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`).
- **Subir a GitHub (sin pull requests):** el dueño no aprueba PRs. Cuando un cambio sea relevante (una tarea del plan, una funcionalidad o una decisión importante), Claude lo integra a `main` y lo sube directamente, sin esperar a que se pida, pero solo después de verificar él mismo que es correcto:
  1. `dotnet build` termina sin warnings y `dotnet test` pasa completo.
  2. Revisó el diff completo: no hay secretos, datos personales, archivos de build ni cambios fuera del alcance de la tarea.
  3. `dotnet list package --vulnerable` no reporta nada nuevo, y los paquetes nuevos tienen licencia permitida.
  4. Si toca pagos, autenticación, migraciones o datos personales, es **riesgo alto**: no se integra hasta que el dueño lo revise.
  Si algo falla o no se pudo probar, no se sube. Nunca usar `--force` ni reescribir historia publicada. Se sube con commits convencionales y se informa al dueño qué se subió.
- Migraciones de BD solo desde CI/CD, nunca a mano en producción.
- Si un cambio es grande o puede tener un impacto amplio, pedir confirmación humana antes de aplicarlo.

## 11. Definición de "terminado"

Una tarea está terminada solo si: compila sin warnings, tiene pruebas que pasan, pasó revisión de seguridad si toca autenticación, pagos o datos personales, tiene documentación actualizada (README, OpenAPI, ADR si aplica), los logs no filtran datos sensibles y funciona en Staging.

## 12. Cómo trabajar (reglas para Claude y los agentes)

1. Pasos pequeños y revisables: un cambio, un propósito. Explica brevemente qué hiciste, cómo lo probaste y qué riesgos ves. Declara lo que no pudiste verificar.
2. **Pregunta antes de asumir** cuando un punto esté en la lista de preguntas abiertas del Documento Maestro o no esté definido aquí.
3. No cambies una decisión del stack o la arquitectura por tu cuenta: propón un ADR (`/docs/adr/NNNN-titulo.md`) y espera aprobación.
4. No agregues librerías o patrones nuevos sin justificarlo y sin revisar su licencia.
5. Marca como **riesgo** y pide revisión humana en cambios de pagos, autenticación, migraciones de BD, datos personales y cualquier contenido derivado del manual.
6. Quien escribe el código no es quien lo revisa: respeta la separación entre agentes que desarrollan y agentes que revisan (seguridad, código, rendimiento).
7. Los recursos del plan Pro son limitados: no lances muchos agentes en paralelo; usa pocos y con tareas claras.
8. No ejecutes comandos destructivos (borrar datos, reiniciar migraciones, `--force`) ni toques entornos de producción sin confirmación explícita.

## 13. Lo que NO debes hacer

- Crear servicios o módulos extra, o separar el monolito, sin un ADR.
- Compartir tablas entre módulos o referenciar el dominio de otro módulo.
- Guardar secretos o datos de tarjeta; confiar solo en validaciones del frontend.
- Dejar que la IA decida respuestas correctas de exámenes o dibuje señales de tránsito.
- Copiar texto o imágenes del manual oficial, o usar logos y nombres oficiales.
- Hacer procesos largos dentro de una petición HTTP (usar tareas en segundo plano).
- Bloquear cuentas por IP, o cobrar a menores sin consentimiento definido.
- Activar o quitar acceso solo por el contenido de un webhook, sin confirmar contra la API de Tilopay.
- Usar paquetes de pago (MediatR v13+, FluentAssertions v8+, AutoMapper, MassTransit).
- Sobreingeniería: Kubernetes, event sourcing, CQRS con bases separadas, sin necesidad demostrada.
- Registrar datos personales o sensibles en los logs.

## 14. Comandos habituales

Ajustar cuando exista el código (rutas y nombres de ejemplo):

```
dotnet build                      # compilar (debe terminar sin warnings)
dotnet test                       # pruebas unitarias, de integración y de arquitectura
dotnet list package --vulnerable  # revisar dependencias vulnerables
docker compose up                 # levantar el entorno local (app, SQL Server, Redis, Seq)
cd src/Web/client-app && npm run lint && npm test   # frontend
```

<!-- ## 15. Decisiones pendientes (no asumir)

 Comisiones de Tilopay y algoritmo del orderHash (pedirlo a sac@tilopay.com) · proveedor de factura electrónica · régimen tributario e IVA (contador) · edad mínima y consentimiento de menores (DGEV) · formato actual del examen 2026 (preguntas, nota mínima, tiempo) · respuesta del COSEVI y concepto de abogado de propiedad intelectual · almacén de vectores para el RAG (preferido: tipo vector de Azure SQL) · primer mes con descuento o prueba · login social · disponibilidad del dominio .cr y de la marca · verificar en Fase 0 que Polly, Playwright, Sentry, Dapper y xUnit funcionen en .NET 10. -->
