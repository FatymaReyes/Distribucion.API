IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Conductores] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(100) NOT NULL,
    [Apellidos] nvarchar(150) NOT NULL,
    [Telefono] nvarchar(30) NOT NULL,
    [Correo] nvarchar(254) NOT NULL,
    [Activo] bit NOT NULL,
    CONSTRAINT [PK_Conductores] PRIMARY KEY ([Id])
);

CREATE TABLE [Rutas] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(150) NOT NULL,
    [FechaCreacion] datetimeoffset(7) NOT NULL,
    [Estado] int NOT NULL,
    CONSTRAINT [PK_Rutas] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Rutas_Estado] CHECK ([Estado] IN (0, 1))
);

CREATE TABLE [Tiendas] (
    [Id] int NOT NULL IDENTITY,
    [Nombre] nvarchar(150) NOT NULL,
    [Direccion] nvarchar(500) NOT NULL,
    [Latitud] decimal(9,6) NOT NULL,
    [Longitud] decimal(9,6) NOT NULL,
    [Activa] bit NOT NULL,
    CONSTRAINT [PK_Tiendas] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Tiendas_Latitud] CHECK ([Latitud] >= -90 AND [Latitud] <= 90),
    CONSTRAINT [CK_Tiendas_Longitud] CHECK ([Longitud] >= -180 AND [Longitud] <= 180)
);

CREATE TABLE [Vehiculos] (
    [Id] int NOT NULL IDENTITY,
    [Marca] nvarchar(100) NOT NULL,
    [Modelo] nvarchar(100) NOT NULL,
    [Placas] nvarchar(20) NOT NULL,
    [CapacidadCarga] decimal(12,3) NOT NULL,
    [Activo] bit NOT NULL,
    CONSTRAINT [PK_Vehiculos] PRIMARY KEY ([Id])
);

CREATE TABLE [VersionesRuta] (
    [Id] int NOT NULL IDENTITY,
    [RutaId] int NOT NULL,
    [NumeroVersion] int NOT NULL,
    [FechaCreacionUtc] datetimeoffset(7) NOT NULL,
    CONSTRAINT [PK_VersionesRuta] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_VersionesRuta_NumeroVersion] CHECK ([NumeroVersion] > 0),
    CONSTRAINT [FK_VersionesRuta_Rutas_RutaId] FOREIGN KEY ([RutaId]) REFERENCES [Rutas] ([Id])
);

CREATE TABLE [Asignaciones] (
    [Id] int NOT NULL IDENTITY,
    [ConductorId] int NOT NULL,
    [VehiculoId] int NOT NULL,
    [VersionRutaId] int NOT NULL,
    [FechaAsignacion] datetimeoffset(7) NOT NULL,
    [Estado] int NOT NULL,
    [FechaHoraInicioUtc] datetimeoffset(7) NULL,
    [FechaHoraFinUtc] datetimeoffset(7) NULL,
    CONSTRAINT [PK_Asignaciones] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Asignaciones_Id_VersionRutaId] UNIQUE ([Id], [VersionRutaId]),
    CONSTRAINT [CK_Asignaciones_Estado] CHECK ([Estado] IN (0, 1, 2, 3)),
    CONSTRAINT [FK_Asignaciones_Conductores_ConductorId] FOREIGN KEY ([ConductorId]) REFERENCES [Conductores] ([Id]),
    CONSTRAINT [FK_Asignaciones_Vehiculos_VehiculoId] FOREIGN KEY ([VehiculoId]) REFERENCES [Vehiculos] ([Id]),
    CONSTRAINT [FK_Asignaciones_VersionesRuta_VersionRutaId] FOREIGN KEY ([VersionRutaId]) REFERENCES [VersionesRuta] ([Id])
);

CREATE TABLE [ParadasRuta] (
    [Id] int NOT NULL IDENTITY,
    [VersionRutaId] int NOT NULL,
    [TiendaId] int NOT NULL,
    [Orden] int NOT NULL,
    [NombreTiendaSnapshot] nvarchar(150) NOT NULL,
    [DireccionTiendaSnapshot] nvarchar(500) NOT NULL,
    [LatitudTiendaSnapshot] decimal(9,6) NOT NULL,
    [LongitudTiendaSnapshot] decimal(9,6) NOT NULL,
    CONSTRAINT [PK_ParadasRuta] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_ParadasRuta_Id_VersionRutaId] UNIQUE ([Id], [VersionRutaId]),
    CONSTRAINT [CK_ParadasRuta_Latitud] CHECK ([LatitudTiendaSnapshot] >= -90 AND [LatitudTiendaSnapshot] <= 90),
    CONSTRAINT [CK_ParadasRuta_Longitud] CHECK ([LongitudTiendaSnapshot] >= -180 AND [LongitudTiendaSnapshot] <= 180),
    CONSTRAINT [CK_ParadasRuta_Orden] CHECK ([Orden] > 0),
    CONSTRAINT [FK_ParadasRuta_Tiendas_TiendaId] FOREIGN KEY ([TiendaId]) REFERENCES [Tiendas] ([Id]),
    CONSTRAINT [FK_ParadasRuta_VersionesRuta_VersionRutaId] FOREIGN KEY ([VersionRutaId]) REFERENCES [VersionesRuta] ([Id])
);

CREATE TABLE [Visitas] (
    [Id] int NOT NULL IDENTITY,
    [AsignacionId] int NOT NULL,
    [VersionRutaId] int NOT NULL,
    [ParadaRutaId] int NOT NULL,
    [Estado] int NOT NULL,
    [FechaHoraLlegadaUtc] datetimeoffset(7) NULL,
    [FechaHoraFinalizacionUtc] datetimeoffset(7) NULL,
    [Comentario] nvarchar(2000) NULL,
    CONSTRAINT [PK_Visitas] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Visitas_ComentarioNoCompletada] CHECK ([Estado] <> 4 OR ([Comentario] IS NOT NULL AND LEN(LTRIM(RTRIM([Comentario]))) > 0)),
    CONSTRAINT [CK_Visitas_Estado] CHECK ([Estado] IN (0, 1, 2, 3, 4, 5)),
    CONSTRAINT [FK_Visitas_Asignaciones_AsignacionId_VersionRutaId] FOREIGN KEY ([AsignacionId], [VersionRutaId]) REFERENCES [Asignaciones] ([Id], [VersionRutaId]),
    CONSTRAINT [FK_Visitas_ParadasRuta_ParadaRutaId_VersionRutaId] FOREIGN KEY ([ParadaRutaId], [VersionRutaId]) REFERENCES [ParadasRuta] ([Id], [VersionRutaId])
);

CREATE INDEX [IX_Asignaciones_ConductorId] ON [Asignaciones] ([ConductorId]);

CREATE INDEX [IX_Asignaciones_VehiculoId] ON [Asignaciones] ([VehiculoId]);

CREATE INDEX [IX_Asignaciones_VersionRutaId] ON [Asignaciones] ([VersionRutaId]);

CREATE INDEX [IX_ParadasRuta_TiendaId] ON [ParadasRuta] ([TiendaId]);

CREATE UNIQUE INDEX [IX_ParadasRuta_VersionRutaId_Orden] ON [ParadasRuta] ([VersionRutaId], [Orden]);

CREATE UNIQUE INDEX [IX_VersionesRuta_RutaId_NumeroVersion] ON [VersionesRuta] ([RutaId], [NumeroVersion]);

CREATE UNIQUE INDEX [IX_Visitas_AsignacionId_ParadaRutaId] ON [Visitas] ([AsignacionId], [ParadaRutaId]);

CREATE INDEX [IX_Visitas_AsignacionId_VersionRutaId] ON [Visitas] ([AsignacionId], [VersionRutaId]);

CREATE INDEX [IX_Visitas_ParadaRutaId_VersionRutaId] ON [Visitas] ([ParadaRutaId], [VersionRutaId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261113053817_InitialCreate', N'10.0.15');

COMMIT;
GO

