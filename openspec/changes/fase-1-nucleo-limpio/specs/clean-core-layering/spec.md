# Spec Delta

## Purpose

Deja el núcleo de la solución con nombres correctos, una capa de aplicación independiente de ASP.NET, registro de servicios por capa y una web que solo usa la infraestructura en su raíz de composición.

## ADDED Requirements

### Requirement: Nombres de las capas

Las capas de dominio y aplicación SHALL llamarse `Domain` y `Application` en carpetas, proyectos, ensamblados y espacios de nombres.

#### Scenario: Solución renombrada

- **WHEN** se compila `paginaWeb.slnx`
- **THEN** existen los ensamblados `Domain` y `Application` y no queda ningún espacio de nombres `Domine` ni `Aplication`

### Requirement: Aplicación independiente de ASP.NET

El proyecto `Application` SHALL depender solo de `Domain` y de paquetes `Microsoft.Extensions.*`; no SHALL referenciar el marco compartido de ASP.NET Core ni ningún ensamblado `Microsoft.AspNetCore.*`.

#### Scenario: Referencia a ASP.NET

- **WHEN** el proyecto `Application` referencia el marco compartido de ASP.NET Core o un paquete `Microsoft.AspNetCore.*`
- **THEN** la prueba de arquitectura falla

### Requirement: Registro de servicios por capa

Cada capa SHALL exponer un método de extensión que registre sus servicios (`AddApplication()` y `AddInfrastructure(configuration)`), y la inicialización de la base de datos SHALL ejecutarse desde la infraestructura conservando el orden: guardián de entorno, índices, migración y siembra.

#### Scenario: Arranque contra una base de producción fuera de producción

- **WHEN** la aplicación arranca fuera de producción contra una base con datos y sin marca de desarrollo
- **THEN** el arranque se detiene antes de crear índices o sembrar datos

### Requirement: Web sin infraestructura fuera de la raíz de composición

Los controladores, componentes, vistas y utilidades de `paginaWeb` SHALL usar puertos de `Application` (por ejemplo `IImageService`) y no SHALL depender de tipos de `Infrastructure`; solo `Program` puede hacerlo.

#### Scenario: Línea base vacía

- **WHEN** se ejecutan las pruebas de arquitectura
- **THEN** la regla `WebSinInfraestructura` no tiene violaciones ni entradas en la línea base

### Requirement: Sin cambios en el sitio público

La reorganización SHALL mantener idéntico el HTML público, las URL y la respuesta de los *health checks*.

#### Scenario: Instantáneas HTML

- **WHEN** se ejecutan las pruebas de integración tras el cambio
- **THEN** todas las instantáneas HTML coinciden sin aceptar cambios
