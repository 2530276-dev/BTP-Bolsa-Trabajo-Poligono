/* =========================================================
   BTP · Respaldo de la base de datos (SQL Server / Express / LocalDB)

   Cómo usarlo:
   1. Crea la carpeta C:\Respaldos\BTP en el equipo donde está SQL Server.
   2. Abre este archivo en SQL Server Management Studio o en VS Code
      (extensión "SQL Server (mssql)") conectado al servidor.
   3. Ejecútalo. Se crea un archivo .bak con la fecha y hora.

   Nota: en Azure SQL los respaldos son automáticos y este script no aplica.
   ========================================================= */

DECLARE @Carpeta NVARCHAR(200) = N'C:\Respaldos\BTP\';
DECLARE @Archivo NVARCHAR(300) =
    @Carpeta
    + N'BTP_BolsaTrabajo_'
    + FORMAT(GETDATE(), 'yyyy-MM-dd_HHmm')
    + N'.bak';

BACKUP DATABASE [BTP_BolsaTrabajo]
    TO DISK = @Archivo
    WITH
        INIT,
        CHECKSUM,
        NAME = N'Respaldo completo de BTP',
        STATS = 10;

-- Comprueba que el respaldo se puede leer
RESTORE VERIFYONLY
    FROM DISK = @Archivo
    WITH CHECKSUM;

PRINT N'Respaldo creado en: ' + @Archivo;


/* ---------------------------------------------------------
   Para RESTAURAR un respaldo (¡reemplaza la base actual!):

   USE master;
   ALTER DATABASE [BTP_BolsaTrabajo] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
   RESTORE DATABASE [BTP_BolsaTrabajo]
       FROM DISK = N'C:\Respaldos\BTP\BTP_BolsaTrabajo_2026-12-01_1800.bak'
       WITH REPLACE;
   ALTER DATABASE [BTP_BolsaTrabajo] SET MULTI_USER;
   --------------------------------------------------------- */
