# ADR 0002: Tilopay como procesador de pagos

**Estado:** Aceptado · **Fecha:** 2026-12-11

**Contexto:** el plan pago cuesta ₡15.000 por mes con tarjeta y no se deben guardar datos de tarjeta.

**Decisión:** usar Tilopay con sus planes de suscripción mensual: cobra cada ciclo, reintenta y actualiza tarjetas. Solo usamos su checkout o enlace de pago. SINPE Móvil queda para una etapa posterior.

**Reglas:** los webhooks se guardan tal cual y se procesan de forma idempotente. Su `orderHash` no tiene algoritmo público (se pide a sac@tilopay.com), así que se confirma el estado contra la API de Tilopay antes de activar o quitar acceso.

**Consecuencias:** no hay servidor de pruebas separado (el modo se cambia en la cuenta del comercio). El método de pago será un concepto propio de `Billing`.
