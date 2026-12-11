# ADR 0003: Mediator (martinothamar) en lugar de MediatR

**Estado:** Aceptado · **Fecha:** 2026-12-11

**Contexto:** se quiere un caso de uso por archivo con su validador. MediatR es de pago desde la versión 13 y el proyecto no usa paquetes de pago.

**Decisión:** usar Mediator de martinothamar (licencia MIT) con FluentValidation. Los errores esperados se devuelven con `Result<T>`; las excepciones quedan para lo inesperado.

**Consecuencias:** los controladores solo envían el comando o la consulta, sin lógica de negocio. Queda pendiente decidir, con otro ADR, dónde vive `Result<T>`, porque `Application` depende solo de `Domain`.
