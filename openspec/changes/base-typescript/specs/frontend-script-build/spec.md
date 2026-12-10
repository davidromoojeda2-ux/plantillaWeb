# Spec Delta

## Purpose

Compilación, comprobación y entrega de los scripts escritos en TypeScript.

## ADDED Requirements

### Requirement: Comprobación antes de integrar

El CI SHALL comprobar los tipos, pasar las pruebas y compilar los scripts en cada PR a `main`.

#### Scenario: Error de tipos

- **WHEN** un script tiene un error de tipos
- **THEN** el CI falla antes de construir la imagen

#### Scenario: Prueba en rojo

- **WHEN** falla una prueba de los scripts
- **THEN** el CI falla

### Requirement: Scripts en la imagen de producción

La imagen de la web SHALL contener los scripts compilados y servirlos como archivos estáticos.

#### Scenario: Imagen recién construida

- **WHEN** se construye la imagen desde un clon limpio
- **THEN** `/js/dist/calculadora/main.js` responde 200 con tipo JavaScript

### Requirement: Compilación de .NET sin Node

La compilación de .NET con `SkipTailwind=true` SHALL seguir funcionando sin Node ni `pnpm`.

#### Scenario: Orden habitual

- **WHEN** se ejecuta `dotnet build paginaWeb.slnx -c Release -p:SkipTailwind=true` sin Node instalado
- **THEN** la solución compila

### Requirement: Estilos completos en producción

El CSS de la imagen SHALL incluir las clases usadas en las vistas, las áreas y los componentes Blazor, y no SHALL depender de los scripts compilados.

#### Scenario: Clase usada solo en un componente Blazor

- **WHEN** una clase de Tailwind aparece únicamente en `paginaWeb/Components`
- **THEN** está en el CSS de la imagen

#### Scenario: Con y sin scripts compilados

- **WHEN** se compila el CSS antes y después de generar `wwwroot/js/dist`
- **THEN** el resultado es el mismo

### Requirement: Números en formato español

El módulo SHALL leer los números que escribe el visitante en formato español y rechazar lo que no entiende, sin adivinar.

#### Scenario: Formatos admitidos

- **WHEN** el visitante escribe `0,18`, `0.18`, `1.234,56` o ` 80 € `
- **THEN** se leen como 0,18, 0,18, 1234,56 y 80

#### Scenario: Texto ambiguo o vacío

- **WHEN** el visitante escribe `1.2.3`, `abc` o nada
- **THEN** el módulo indica que no hay un número válido
