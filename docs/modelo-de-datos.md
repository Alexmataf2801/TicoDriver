# Modelo de datos inicial (propuesta)

**Estado:** borrador para revisión del dueño. No hay migraciones todavía.

Reglas que lo guían (CLAUDE.md §3, §5, §6, §7): un esquema por módulo, sin llaves foráneas entre esquemas
(un módulo solo guarda el `Id` de otro, sin leer sus tablas), datos personales cifrados por columna,
categoría (automóvil o moto) desde el inicio y referencia a capítulo y página del manual.

> Esto se armó desde CLAUDE.md, no desde la sección de datos del Documento Maestro (el PDF no se pudo leer).
> Si el Maestro dice otra cosa, manda el Maestro.

## Esquema `identity`
```mermaid
erDiagram
    User ||--o{ RefreshToken : tiene
    User ||--o{ UserDevice : usa
    User {
        guid Id
        string Email
        string PasswordHash
        string FullName
        string IdentificationEncrypted
        string IdentificationHash
        bool EmailConfirmed
        datetime CreatedAt
    }
    RefreshToken {
        guid Id
        guid UserId
        string TokenHash
        datetime ExpiresAt
        datetime RevokedAt
    }
    UserDevice {
        guid Id
        guid UserId
        string DeviceHash
        datetime LastSeenAt
    }
```
La tabla de usuarios la define ASP.NET Core Identity; arriba solo van los campos propios. La cédula se pide
al registrarse y vive aquí (ver la decisión al final). Máximo 2 o 3 dispositivos y 1 sesión activa.

## Esquema `billing`
```mermaid
erDiagram
    Customer ||--o{ Subscription : tiene
    Subscription ||--o{ Payment : genera
    Payment ||--o| Invoice : factura
    Customer {
        guid Id
        guid UserId
        string PhoneEncrypted
    }
    Subscription {
        guid Id
        guid CustomerId
        string PaymentMethod
        string Status
        string ExternalSubscriptionId
        datetime CurrentPeriodEnd
        datetime CanceledAt
    }
    Payment {
        guid Id
        guid SubscriptionId
        decimal Amount
        string Status
        string ExternalPaymentId
        datetime PaidAt
    }
    Invoice {
        guid Id
        guid PaymentId
        string ElectronicKey
        string Status
    }
    WebhookEvent {
        guid Id
        string ExternalEventId
        string RawBody
        datetime ReceivedAt
        datetime ProcessedAt
    }
```
`WebhookEvent` guarda el webhook tal cual para procesarlo de forma idempotente. `PaymentMethod` es un campo propio
(tarjeta hoy, SINPE Móvil después). Nunca se guardan datos de tarjeta.

## Esquema `core`
```mermaid
erDiagram
    Chapter ||--o{ Topic : contiene
    Chapter ||--o{ Quiz : tiene
    Quiz ||--o{ Question : usa
    Question ||--o{ Answer : ofrece
    Chapter {
        guid Id
        string Category
        int Number
        string Title
        bool IsFree
    }
    Topic {
        guid Id
        guid ChapterId
        string Title
        string Body
        string ContentStatus
        int ManualPage
        string ManualVersion
    }
    Question {
        guid Id
        guid ChapterId
        string Text
        string ContentStatus
        int ManualPage
        string ManualVersion
    }
    Answer {
        guid Id
        guid QuestionId
        string Text
        bool IsCorrect
    }
```
Decisiones del dueño aplicadas:
- **Categoría:** al ingresar, la persona elige si practica para automóvil o para moto (manuales distintos). Los capítulos de
  moto se cargan después, pero el modelo ya incluye `Category`. La elección se guarda en el perfil (`core.StudyProfile`).
- **Resultados:** de cada examen y simulacro se conservan solo los **3 mejores intentos** por persona (`ExamAttempt`),
  para comparar avance. Al registrar un intento nuevo, se borra el peor si ya hay tres.
- **Tutor IA:** se guarda un banco de **preguntas frecuentes** (`TutorFaq`: pregunta normalizada, respuesta, cita de
  capítulo y página, veces consultada). Antes de llamar al modelo se busca ahí, para no gastar tokens. No se guarda el texto
  de cada consulta ni datos del usuario; solo el conteo y los tokens en `TutorUsage`. Toda respuesta del banco se genera
  desde el manual y se revisa antes de reutilizarse.

Otras tablas de `core`, para el siguiente paso: `Exam`, `ExamAttempt` y `AttemptAnswer` (exámenes y simulacros),
`TutorUsage`, `TutorFaq` y los fragmentos del manual para el RAG. `ContentStatus`
es borrador, revisado o validado: solo lo validado se publica. La respuesta correcta sale de `IsCorrect`, nunca de la IA.

## Esquema `notifications`
`EmailMessage` (destinatario, plantilla, estado, fecha de envío) y `OutboxMessage` para los eventos entre módulos.
Cada módulo tendrá su propia tabla `OutboxMessage` en su esquema.

## Decisión del dueño: cédula al registrarse
La identificación se pide **al registrarse** para evitar cuentas duplicadas (CLAUDE.md §5 actualizado). Por eso vive en
`identity.User`, no en `billing.Customer`: `IdentificationEncrypted` (cifrada) e `IdentificationHash` (hash con clave
secreta, índice ciego con restricción de unicidad). `billing` solo recibe el `UserId` y, si la factura la necesita, pide
la identificación por `Identity.Contracts`. Pendiente: qué pasa con menores (consentimiento aún sin definir).
