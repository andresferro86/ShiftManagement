-- Ejecuta este script en tu base de datos PostgreSQL para agregar las columnas faltantes.
-- Desde la carpeta ShiftManagement: psql -U postgres -d ShiftManagement -f AddShiftChangeRequestColumns.sql
-- O copia y pega en pgAdmin / DBeaver / cualquier cliente SQL.

-- Agregar columnas
ALTER TABLE "ShiftChangeRequests" ADD COLUMN IF NOT EXISTS "RequestedByEmployeeId" uuid NULL;
ALTER TABLE "ShiftChangeRequests" ADD COLUMN IF NOT EXISTS "RequestedToEmployeeId" uuid NULL;

-- Índices (ignora error si ya existen)
CREATE INDEX IF NOT EXISTS "IX_ShiftChangeRequests_RequestedByEmployeeId" ON "ShiftChangeRequests" ("RequestedByEmployeeId");
CREATE INDEX IF NOT EXISTS "IX_ShiftChangeRequests_RequestedToEmployeeId" ON "ShiftChangeRequests" ("RequestedToEmployeeId");

-- Claves foráneas (elimina antes por si ya existen)
ALTER TABLE "ShiftChangeRequests" DROP CONSTRAINT IF EXISTS "FK_ShiftChangeRequests_Employees_RequestedByEmployeeId";
ALTER TABLE "ShiftChangeRequests" ADD CONSTRAINT "FK_ShiftChangeRequests_Employees_RequestedByEmployeeId" 
  FOREIGN KEY ("RequestedByEmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;

ALTER TABLE "ShiftChangeRequests" DROP CONSTRAINT IF EXISTS "FK_ShiftChangeRequests_Employees_RequestedToEmployeeId";
ALTER TABLE "ShiftChangeRequests" ADD CONSTRAINT "FK_ShiftChangeRequests_Employees_RequestedToEmployeeId" 
  FOREIGN KEY ("RequestedToEmployeeId") REFERENCES "Employees" ("Id") ON DELETE CASCADE;

-- Registrar la migración en el historial de EF (evita que MigrateAsync intente aplicarla de nuevo)
-- Solo si la migración no está ya registrada:
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
SELECT '20260225040000_AddShiftChangeRequestColleagues', '8.0.0'
WHERE NOT EXISTS (SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260225040000_AddShiftChangeRequestColleagues');
