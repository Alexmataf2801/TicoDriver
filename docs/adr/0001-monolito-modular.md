# ADR 0001: Monolito modular con 4 módulos

**Estado:** Aceptado · **Fecha:** 2026-12-11

**Contexto:** un solo desarrollador (.NET) con Claude Code, 100 a 500 usuarios mensuales y un producto de uso corto.

**Decisión:** un único host (`/src/Api`) con los módulos `Identity`, `Billing`, `Core` y `Notifications` (el tutor IA y el panel de administración van en `Core`). Cada uno tiene `Domain`, `Application`, `Infrastructure` y `Contracts`, con un esquema de base de datos por módulo.

**Reglas:** un módulo usa a otro solo por su `Contracts` o por eventos internos con outbox, nunca por su dominio ni sus tablas. Las pruebas de arquitectura (NetArchTest) lo verifican. Crear módulos nuevos requiere un ADR.

**Consecuencias:** un solo despliegue y menos costo operativo; los límites quedan listos por si un módulo se separa algún día.
