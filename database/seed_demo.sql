-- ============================================================================
-- Seed de demostración — GestionAcademica
--
-- Uso:
--   mysql --user=root --password=1234 --default-character-set=utf8mb4 \
--         gestion_academica < database/seed_demo.sql
--
-- Requisitos:
--   * Base creada y con database/schema.sql aplicado.
--   * Aplicar sobre una base limpia (el script usa IDs explícitos de demo).
--     Para recrear todo desde cero usar scripts/reset-demo-db.ps1.
--
-- Datos:
--   * 3 carreras orientadas a IT, 30 materias, correlatividades y comisiones.
--   * 6 docentes, 8 alumnos, asignaciones, inscripciones, exámenes y actas.
--   * Contraseña de los usuarios de demo: Demo1234!
--     (El usuario administrativo lo crea la API en Development:
--      administrativo / Administrativo1234!)
-- ============================================================================

SET NAMES utf8mb4;
START TRANSACTION;

-- ---------------------------------------------------------------------------
-- Roles
-- ---------------------------------------------------------------------------
INSERT INTO roles (nombre, activo) VALUES
    ('administrativo', 1),
    ('alumno', 1),
    ('profesor', 1)
ON DUPLICATE KEY UPDATE activo = VALUES(activo);

SET @rol_administrativo = (SELECT id_rol FROM roles WHERE nombre = 'administrativo');
SET @rol_alumno       = (SELECT id_rol FROM roles WHERE nombre = 'alumno');
SET @rol_profesor     = (SELECT id_rol FROM roles WHERE nombre = 'profesor');

-- ---------------------------------------------------------------------------
-- Carreras
-- ---------------------------------------------------------------------------
INSERT INTO carreras (id_carrera, nombre, tipo, titulo_otorgado, `duracion_años`, activa) VALUES
    (1, 'Tecnicatura Universitaria en Desarrollo de Software', 'pregrado',
        'Técnico/a Universitario/a en Desarrollo de Software', 3, 1),
    (2, 'Licenciatura en Sistemas', 'grado',
        'Licenciado/a en Sistemas', 5, 1),
    (3, 'Tecnicatura Universitaria en Ciberseguridad', 'pregrado',
        'Técnico/a Universitario/a en Ciberseguridad', 3, 1);

-- ---------------------------------------------------------------------------
-- Materias
-- ---------------------------------------------------------------------------
INSERT INTO materias
    (id_materia, id_carrera, codigo, nombre, `año_en_carrera`, regimen_cursada, carga_horaria_total, activa)
VALUES
    -- Tecnicatura Universitaria en Desarrollo de Software
    (101, 1, '101', 'Introducción a la Programación',          1, 'cuatrimestral',  96, 1),
    (102, 1, '102', 'Arquitectura de Computadoras',            1, 'cuatrimestral',  96, 1),
    (103, 1, '103', 'Matemática I',                            1, 'cuatrimestral',  96, 1),
    (104, 1, '104', 'Comunicación y Redacción Técnica',        1, 'cuatrimestral',  64, 1),
    (105, 1, '105', 'Programación Orientada a Objetos',        2, 'cuatrimestral',  96, 1),
    (106, 1, '106', 'Bases de Datos',                          2, 'cuatrimestral',  96, 1),
    (107, 1, '107', 'Sistemas Operativos',                     2, 'cuatrimestral',  96, 1),
    (108, 1, '108', 'Desarrollo Web',                          3, 'cuatrimestral',  96, 1),
    (109, 1, '109', 'Ingeniería de Software',                  3, 'cuatrimestral',  96, 1),
    (110, 1, '110', 'Proyecto Final de Software',              3, 'anual',         160, 1),

    -- Licenciatura en Sistemas
    (201, 2, '201', 'Algoritmos y Estructuras de Datos I',     1, 'cuatrimestral',  96, 1),
    (202, 2, '202', 'Álgebra y Geometría Analítica',           1, 'cuatrimestral',  96, 1),
    (203, 2, '203', 'Introducción a la Ingeniería en Sistemas',1, 'cuatrimestral',  64, 1),
    (204, 2, '204', 'Programación I',                          1, 'cuatrimestral',  96, 1),
    (205, 2, '205', 'Algoritmos y Estructuras de Datos II',    2, 'cuatrimestral',  96, 1),
    (206, 2, '206', 'Sistemas de Bases de Datos',              2, 'cuatrimestral',  96, 1),
    (207, 2, '207', 'Arquitectura de Software',                3, 'cuatrimestral',  96, 1),
    (208, 2, '208', 'Redes de Computadoras',                   3, 'cuatrimestral',  96, 1),
    (209, 2, '209', 'Inteligencia Artificial',                 4, 'cuatrimestral',  96, 1),
    (210, 2, '210', 'Seguridad Informática',                   4, 'cuatrimestral',  96, 1),
    (211, 2, '211', 'Gestión de Proyectos',                    5, 'cuatrimestral',  96, 1),
    (212, 2, '212', 'Trabajo Final de Grado',                  5, 'anual',         160, 1),

    -- Tecnicatura Universitaria en Ciberseguridad
    (301, 3, '301', 'Fundamentos de Seguridad Informática',    1, 'cuatrimestral',  96, 1),
    (302, 3, '302', 'Sistemas Operativos y Redes',             1, 'cuatrimestral',  96, 1),
    (303, 3, '303', 'Criptografía Aplicada',                   1, 'cuatrimestral',  96, 1),
    (304, 3, '304', 'Programación para Ciberseguridad',        1, 'cuatrimestral',  96, 1),
    (305, 3, '305', 'Ethical Hacking',                         2, 'cuatrimestral',  96, 1),
    (306, 3, '306', 'Análisis Forense Digital',                2, 'cuatrimestral',  96, 1),
    (307, 3, '307', 'Gestión de Incidentes',                   3, 'cuatrimestral',  96, 1),
    (308, 3, '308', 'Proyecto Final de Ciberseguridad',        3, 'anual',         160, 1);

-- ---------------------------------------------------------------------------
-- Correlatividades
-- ---------------------------------------------------------------------------
INSERT INTO correlatividades (id_materia, id_materia_requisito, tipo_requisito) VALUES
    -- TUDES
    (105, 101, 'regularizada'),
    (106, 101, 'regularizada'),
    (107, 102, 'regularizada'),
    (108, 105, 'regularizada'),
    (108, 106, 'regularizada'),
    (109, 105, 'regularizada'),
    (110, 108, 'aprobada'),
    (110, 109, 'regularizada'),

    -- Licenciatura en Sistemas
    (205, 201, 'regularizada'),
    (205, 204, 'regularizada'),
    (206, 204, 'regularizada'),
    (207, 205, 'regularizada'),
    (208, 203, 'regularizada'),
    (209, 205, 'aprobada'),
    (209, 206, 'regularizada'),
    (210, 208, 'regularizada'),
    (211, 207, 'regularizada'),
    (211, 209, 'regularizada'),
    (212, 211, 'aprobada'),

    -- Ciberseguridad
    (305, 301, 'regularizada'),
    (305, 302, 'regularizada'),
    (306, 302, 'regularizada'),
    (306, 303, 'regularizada'),
    (307, 305, 'regularizada'),
    (308, 306, 'regularizada'),
    (308, 307, 'regularizada');

-- ---------------------------------------------------------------------------
-- Períodos
-- ---------------------------------------------------------------------------
INSERT INTO periodos
    (id_periodo, `año`, tipo, fecha_inicio, fecha_fin,
     inscripcion_comisiones_abierta, inscripcion_finales_abierta, activo)
VALUES
    (1, 2026, 'primer_cuatrimestre',  '2026-03-02', '2026-06-30', 0, 0, 1),
    (2, 2026, 'segundo_cuatrimestre', '2026-08-03', '2026-11-30', 1, 1, 1),
    (3, 2027, 'primer_cuatrimestre',  '2027-03-01', '2027-06-30', 0, 0, 1);

-- ---------------------------------------------------------------------------
-- Personas: docentes y alumnos
-- Hash BCrypt (work factor 12) de la contraseña Demo1234! para todos los
-- usuarios de demostración. El administrativo lo crea la API en Development.
-- ---------------------------------------------------------------------------
SET @hash_demo = '$2a$12$lqkm6cHyu2bD8Iy3yLJ/1O97eHIx.y65SoBuPMe2fJPRfJoQ.Tp22';

INSERT INTO personas
    (id_persona, nombre, apellido, dni, sexo, fecha_nacimiento, telefono, domicilio,
     email, username, password_hash, activo, fecha_registro)
VALUES
    -- Docentes
    (501, 'Martín',   'Álvarez',  '30111001', 'masculino',  '1978-04-12', '11-4011-1001', 'Av. Corrientes 1234',        'malvarez@demo.local', 'malvarez', @hash_demo, 1, '2025-02-10 09:00:00'),
    (502, 'Laura',    'Benítez',  '30222002', 'femenino',   '1982-09-23', '11-4022-2002', 'Av. Santa Fe 2450',          'lbenitez@demo.local', 'lbenitez', @hash_demo, 1, '2025-02-10 09:05:00'),
    (503, 'Diego',    'Ferreyra', '30333003', 'masculino',  '1975-01-30', '11-4033-3003', 'Av. Belgrano 890',           'dferreyra@demo.local', 'dferreyra', @hash_demo, 1, '2025-02-10 09:10:00'),
    (504, 'Sofía',    'Ríos',     '30444004', 'femenino',   '1986-06-18', '11-4044-4004', 'Av. Callao 1770',            'srios@demo.local', 'srios', @hash_demo, 1, '2025-02-10 09:15:00'),
    (505, 'Pablo',    'Sosa',     '30555005', 'masculino',  '1980-11-05', '11-4055-5005', 'Av. Rivadavia 3300',         'psosa@demo.local', 'psosa', @hash_demo, 1, '2025-02-10 09:20:00'),
    (506, 'Carolina', 'Méndez',   '30666006', 'femenino',   '1990-02-14', '11-4066-6006', 'Av. Díaz Vélez 4500',        'cmendez@demo.local', 'cmendez', @hash_demo, 1, '2025-02-10 09:25:00'),

    -- Alumnos
    (601, 'Ana',      'Torres',   '40111001', 'femenino',   '2004-03-15', '11-4111-1001', 'Av. La Plata 1500',          'atorres@demo.local', 'atorres', @hash_demo, 1, '2024-03-01 10:00:00'),
    (602, 'Bruno',    'Díaz',     '40222002', 'masculino',  '2003-07-22', '11-4122-2002', 'Av. Directorio 2100',        'bdiaz@demo.local', 'bdiaz', @hash_demo, 1, '2025-03-01 10:05:00'),
    (603, 'Carla',    'Gómez',    '40333003', 'femenino',   '2004-11-09', '11-4133-3003', 'Av. Boedo 700',              'cgomez@demo.local', 'cgomez', @hash_demo, 1, '2026-03-01 10:10:00'),
    (604, 'Damián',   'Ruiz',     '40444004', 'masculino',  '2002-05-27', '11-4144-4004', 'Av. Cabildo 2600',           'druiz@demo.local', 'druiz', @hash_demo, 1, '2023-03-01 10:15:00'),
    (605, 'Elena',    'Pérez',    '40555005', 'femenino',   '2003-12-02', '11-4155-5005', 'Av. Las Heras 1800',         'eperez@demo.local', 'eperez', @hash_demo, 1, '2024-03-01 10:20:00'),
    (606, 'Facundo',  'Luna',     '40666006', 'masculino',  '2002-08-19', '11-4166-6006', 'Av. San Martín 3200',        'fluna@demo.local', 'fluna', @hash_demo, 1, '2026-03-01 10:25:00'),
    (607, 'Gabriela', 'Vega',     '40777007', 'femenino',   '2004-01-08', '11-4177-7007', 'Av. Mosconi 2900',           'gvega@demo.local', 'gvega', @hash_demo, 1, '2025-03-01 10:30:00'),
    (608, 'Hugo',     'Castro',   '40888008', 'masculino',  '2003-10-11', '11-4188-8008', 'Av. Eva Perón 4100',         'hcastro@demo.local', 'hcastro', @hash_demo, 1, '2026-03-01 10:35:00');

-- ---------------------------------------------------------------------------
-- Roles de las personas de demo
-- ---------------------------------------------------------------------------
INSERT INTO personas_roles (id_persona, id_rol, activo) VALUES
    (501, @rol_profesor, 1),
    (502, @rol_profesor, 1),
    (503, @rol_profesor, 1),
    (504, @rol_profesor, 1),
    (505, @rol_profesor, 1),
    (506, @rol_profesor, 1),
    (601, @rol_alumno, 1),
    (602, @rol_alumno, 1),
    (603, @rol_alumno, 1),
    (604, @rol_alumno, 1),
    (605, @rol_alumno, 1),
    (606, @rol_alumno, 1),
    (607, @rol_alumno, 1),
    (608, @rol_alumno, 1);

-- ---------------------------------------------------------------------------
-- Inscripciones a carrera
-- ---------------------------------------------------------------------------
INSERT INTO inscripciones_carrera
    (id_inscripcion_carrera, id_persona, id_carrera, fecha_inscripcion,
     `año_ultima_reinscripcion`, fecha_reinscripcion, estado)
VALUES
    (1, 601, 1, '2024-03-01 10:00:00', 2026, '2026-02-15 09:00:00', 'activa'),
    (2, 602, 1, '2025-03-01 10:05:00', 2026, '2026-02-15 09:05:00', 'activa'),
    (3, 603, 1, '2026-03-01 10:10:00', 2026, '2026-02-15 09:10:00', 'activa'),
    (4, 604, 2, '2023-03-01 10:15:00', 2026, '2026-02-15 09:15:00', 'activa'),
    (5, 605, 2, '2024-03-01 10:20:00', 2026, '2026-02-15 09:20:00', 'activa'),
    (6, 606, 2, '2026-03-01 10:25:00', 2026, '2026-02-15 09:25:00', 'activa'),
    (7, 607, 3, '2025-03-01 10:30:00', 2026, '2026-02-15 09:30:00', 'activa'),
    (8, 608, 3, '2026-03-01 10:35:00', 2026, '2026-02-15 09:35:00', 'activa');

-- ---------------------------------------------------------------------------
-- Comisiones
--   A = 1000 + id_materia (todas las materias)
--   B = 2000 + id_materia (solo materias de primer año)
-- ---------------------------------------------------------------------------
INSERT INTO comisiones
    (id_comision, id_materia, id_periodo, codigo, turno, modalidad_dictado,
     cupo_maximo, lista_espera_maxima, activo)
SELECT
    1000 + id_materia,
    id_materia,
    2,
    'A',
    CASE
        WHEN id_materia % 3 = 0 THEN 'mañana'
        WHEN id_materia % 3 = 1 THEN 'tarde'
        ELSE 'noche'
    END,
    CASE WHEN id_materia % 2 = 0 THEN 'presencial' ELSE 'hibrida' END,
    30,
    10,
    1
FROM materias;

INSERT INTO comisiones
    (id_comision, id_materia, id_periodo, codigo, turno, modalidad_dictado,
     cupo_maximo, lista_espera_maxima, activo)
SELECT
    2000 + id_materia,
    id_materia,
    2,
    'B',
    'noche',
    'virtual',
    25,
    5,
    1
FROM materias
WHERE `año_en_carrera` = 1;

-- ---------------------------------------------------------------------------
-- Asignaciones docentes
-- ---------------------------------------------------------------------------
INSERT INTO asignaciones_docentes
    (id_materia, id_persona, id_comision, cargo, fecha_desde, fecha_hasta, activo)
SELECT
    id_materia,
    CASE
        WHEN id_materia IN (101, 105, 108, 201, 205, 209, 301) THEN 501
        WHEN id_materia IN (102, 106, 107, 202, 206, 210, 302) THEN 502
        WHEN id_materia IN (103, 109, 203, 207, 211, 303) THEN 503
        WHEN id_materia IN (104, 110, 204, 208, 212, 304) THEN 504
        WHEN id_materia IN (305, 307) THEN 505
        ELSE 506
    END,
    1000 + id_materia,
    CASE
        WHEN id_materia IN (105, 106, 205, 209, 305, 306) THEN 'profesor_asociado'
        ELSE 'profesor_titular'
    END,
    '2026-08-01',
    NULL,
    1
FROM materias;

INSERT INTO asignaciones_docentes
    (id_materia, id_persona, id_comision, cargo, fecha_desde, fecha_hasta, activo)
SELECT
    id_materia,
    CASE
        WHEN id_materia IN (101, 105, 108, 201, 205, 209, 301) THEN 501
        WHEN id_materia IN (102, 106, 107, 202, 206, 210, 302) THEN 502
        WHEN id_materia IN (103, 109, 203, 207, 211, 303) THEN 503
        WHEN id_materia IN (104, 110, 204, 208, 212, 304) THEN 504
        WHEN id_materia IN (305, 307) THEN 505
        ELSE 506
    END,
    2000 + id_materia,
    'jefe_trabajos_practicos',
    '2026-08-01',
    NULL,
    1
FROM materias
WHERE `año_en_carrera` = 1;

-- Una asignación a nivel materia (sin comisión), para mostrar ese caso.
INSERT INTO asignaciones_docentes
    (id_materia, id_persona, id_comision, cargo, fecha_desde, fecha_hasta, activo)
VALUES
    (101, 506, NULL, 'ayudante_primera', '2026-08-01', NULL, 1),
    (201, 505, NULL, 'ayudante_primera', '2026-08-01', NULL, 1);

-- ---------------------------------------------------------------------------
-- Inscripciones a comisión
-- ---------------------------------------------------------------------------
INSERT INTO inscripciones_comision
    (id_inscripcion_carrera, id_comision, estado, condicion, fecha_inscripcion)
VALUES
    -- Ana Torres (TUDES, año 3)
    (1, 1101, 'inscripto', 'regular', '2026-08-05 10:00:00'),
    (1, 1105, 'baja',      NULL,      '2026-08-05 10:05:00'),
    (1, 1106, 'inscripto', 'regular', '2026-08-05 10:10:00'),
    (1, 1108, 'inscripto', 'regular', '2026-08-05 10:15:00'),
    (1, 1109, 'inscripto', 'regular', '2026-08-05 10:20:00'),
    (1, 1110, 'inscripto', 'regular', '2026-08-05 10:25:00'),

    -- Bruno Díaz (TUDES, año 2)
    (2, 1101, 'inscripto', 'regular', '2026-08-06 09:00:00'),
    (2, 1102, 'inscripto', 'libre',   '2026-08-06 09:05:00'),
    (2, 1105, 'inscripto', 'regular', '2026-08-06 09:10:00'),
    (2, 1106, 'inscripto', 'regular', '2026-08-06 09:15:00'),
    (2, 1107, 'inscripto', 'regular', '2026-08-06 09:20:00'),

    -- Carla Gómez (TUDES, año 1)
    (3, 1101, 'inscripto', 'regular', '2026-08-07 11:00:00'),
    (3, 1102, 'inscripto', 'regular', '2026-08-07 11:05:00'),
    (3, 1103, 'inscripto', 'regular', '2026-08-07 11:10:00'),
    (3, 1104, 'inscripto', 'regular', '2026-08-07 11:15:00'),
    (3, 2101, 'inscripto', 'regular', '2026-08-07 11:20:00'),

    -- Damián Ruiz (Licenciatura, año 4)
    (4, 1201, 'inscripto', 'regular', '2026-08-08 12:00:00'),
    (4, 1205, 'baja',      NULL,      '2026-08-08 12:05:00'),
    (4, 1206, 'inscripto', 'regular', '2026-08-08 12:10:00'),
    (4, 1207, 'inscripto', 'regular', '2026-08-08 12:15:00'),
    (4, 1209, 'inscripto', 'regular', '2026-08-08 12:20:00'),
    (4, 1210, 'inscripto', 'regular', '2026-08-08 12:25:00'),

    -- Elena Pérez (Licenciatura, año 3)
    (5, 1201, 'inscripto', 'regular', '2026-08-09 13:00:00'),
    (5, 1202, 'inscripto', 'libre',   '2026-08-09 13:05:00'),
    (5, 1205, 'inscripto', 'regular', '2026-08-09 13:10:00'),
    (5, 1206, 'inscripto', 'regular', '2026-08-09 13:15:00'),
    (5, 1207, 'inscripto', 'regular', '2026-08-09 13:20:00'),

    -- Facundo Luna (Licenciatura, año 1)
    (6, 1201, 'inscripto', 'regular', '2026-08-10 14:00:00'),
    (6, 1202, 'inscripto', 'regular', '2026-08-10 14:05:00'),
    (6, 1203, 'inscripto', 'regular', '2026-08-10 14:10:00'),
    (6, 1204, 'inscripto', 'regular', '2026-08-10 14:15:00'),
    (6, 1205, 'en_espera', NULL,      '2026-08-10 14:20:00'),
    (6, 2201, 'inscripto', 'regular', '2026-08-10 14:25:00'),

    -- Gabriela Vega (Ciberseguridad, año 2)
    (7, 1301, 'inscripto', 'regular', '2026-08-11 15:00:00'),
    (7, 1302, 'inscripto', 'regular', '2026-08-11 15:05:00'),
    (7, 1303, 'baja',      NULL,      '2026-08-11 15:10:00'),
    (7, 1305, 'inscripto', 'regular', '2026-08-11 15:15:00'),
    (7, 1306, 'inscripto', 'regular', '2026-08-11 15:20:00'),

    -- Hugo Castro (Ciberseguridad, año 1)
    (8, 1301, 'inscripto', 'regular', '2026-08-12 16:00:00'),
    (8, 1302, 'inscripto', 'regular', '2026-08-12 16:05:00'),
    (8, 1303, 'inscripto', 'regular', '2026-08-12 16:10:00'),
    (8, 1304, 'inscripto', 'regular', '2026-08-12 16:15:00'),
    (8, 1305, 'en_espera', NULL,      '2026-08-12 16:20:00'),
    (8, 2301, 'inscripto', 'regular', '2026-08-12 16:25:00');

-- ---------------------------------------------------------------------------
-- Mesas de examen
-- ---------------------------------------------------------------------------
INSERT INTO examenes (id_examen, id_materia, id_periodo, fecha, aula) VALUES
    (1401, 101, 2, '2026-11-20 18:00:00', 'Laboratorio 1'),
    (1402, 201, 2, '2026-11-23 18:00:00', 'Aula 4'),
    (1403, 301, 2, '2026-11-25 18:00:00', 'Laboratorio 5'),
    (1404, 108, 2, '2026-11-27 18:00:00', 'Laboratorio 3');

-- ---------------------------------------------------------------------------
-- Actas: inscriptos, presentes y ausentes con notas
-- ---------------------------------------------------------------------------
INSERT INTO inscripciones_examen
    (id_inscripcion_carrera, id_examen, estado, nota, fecha_inscripcion)
VALUES
    (1, 1401, 'presente', 8.00, '2026-11-10 10:00:00'),
    (2, 1401, 'ausente',  NULL, '2026-11-10 10:05:00'),
    (3, 1401, 'inscripto', NULL, '2026-11-10 10:10:00'),

    (5, 1402, 'presente', 9.00, '2026-11-11 11:00:00'),
    (6, 1402, 'ausente',  NULL, '2026-11-11 11:05:00'),
    (4, 1402, 'inscripto', NULL, '2026-11-11 11:10:00'),

    (7, 1403, 'presente', 8.00, '2026-11-12 12:00:00'),
    (8, 1403, 'inscripto', NULL, '2026-11-12 12:05:00'),

    (1, 1404, 'presente', 7.00, '2026-11-13 13:00:00');

COMMIT;
