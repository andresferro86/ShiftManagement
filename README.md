# Sistema de Gestión de Turnos y Recargos

Sistema completo en C# .NET 8 para la gestión de turnos, recargos nocturnos/dominicales y generación de reportes Excel para nómina.

## Arquitectura

- **Domain**: Entidades del negocio
- **Application**: DTOs, interfaces, servicios de negocio
- **Infrastructure**: DbContext, repositorios, implementaciones
- **Web**: API REST + Blazor Server

## Tecnologías

- ASP.NET Core 8 Web API
- Entity Framework Core 8
- PostgreSQL
- ClosedXML (generación Excel)
- Blazor Server
- Identity (roles: Admin, Empleado)

## Configuración

1. **PostgreSQL**: Crear base de datos `ShiftManagement` y configurar en `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Database=ShiftManagement;Username=postgres;Password=postgres"
}
```

2. **Plantilla Excel**: Colocar el archivo `Reporte Horas Suplementarias.xlsx` en `Web/Templates/`. Si no existe, el sistema crea el reporte desde cero.

3. **Ejecutar**:
```bash
cd ShiftManagement
dotnet run --project Web
```

4. **Usuario inicial**: Registrar el primer usuario Admin desde la aplicación o mediante código de inicialización.

## Endpoints API

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | /api/employees | Listar empleados |
| POST | /api/employees | Crear empleado (Admin) |
| GET | /api/roles | Listar cargos |
| POST | /api/roles | Crear cargo (Admin) |
| GET | /api/shifts?start=&end=&employeeId= | Turnos por rango |
| POST | /api/shifts | Crear turno (Admin) |
| POST | /api/shifts/generate | Generar turnos automáticos (Admin) |
| POST | /api/shifts/{id}/confirm | Confirmar turno |
| POST | /api/shifts/{id}/request-change | Solicitar cambio |
| GET | /api/payroll/export?employeeId=&startDate=&endDate= | Exportar Excel (Admin) |
| GET | /api/surcharge/shift/{id} | Calcular recargos de un turno |

## Funcionalidades

- **CRUD** empleados y cargos
- **Generación automática** de turnos (patrones 6x1, 4x3, etc.)
- **Validación** de solapamientos
- **Portal empleados**: calendario, confirmar turno, solicitar cambio
- **Motor de recargos**: diurnas, nocturnas, dominicales, dominicales nocturnas
- **Exportación Excel** para nómina
