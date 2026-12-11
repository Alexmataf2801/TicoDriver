# ADR 0004: Shouldly en lugar de FluentAssertions

**Estado:** Aceptado · **Fecha:** 2026-12-11

**Contexto:** las pruebas necesitan aserciones legibles. FluentAssertions es de pago desde la versión 8 y el proyecto no usa paquetes de pago.

**Decisión:** usar Shouldly (licencia BSD-3-Clause) con xUnit para todas las aserciones. Ya se usa en las pruebas de arquitectura.

**Consecuencias:** un solo estilo de aserciones en todo el repositorio. Cualquier paquete de pruebas nuevo se revisa por licencia antes de agregarlo.
