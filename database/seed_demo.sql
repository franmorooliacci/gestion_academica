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
--
-- Escenario:
--   * Ciclo 2026: primer cuatrimestre (mar–jun) y segundo cuatrimestre (ago–nov).
--     El cursado terminó el último día de noviembre.
--   * Diciembre = mesas de finales: primer llamado (1.ª semana) y segundo
--     llamado (3.ª semana). No existe aún el calendario 2027.
--   * 3 carreras de IT con sus planes completos y correlatividades.
--   * 20 docentes y 172 alumnos distribuidos por carrera y cohorte.
--   * Contraseña de los usuarios de demo: Demo1234!
--     Ejemplos de login: profesor "malvarez" · alumno "alumno601".
--     (El administrativo lo crea la API en Development:
--      administrativo / Administrativo1234!)
-- ============================================================================

SET NAMES utf8mb4;

DROP TEMPORARY TABLE IF EXISTS tmp_nombres;
DROP TEMPORARY TABLE IF EXISTS tmp_apellidos;
DROP TEMPORARY TABLE IF EXISTS tmp_cuatrimestre;
DROP TEMPORARY TABLE IF EXISTS tmp_cohortes;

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
-- Materias (planes completos)
-- ---------------------------------------------------------------------------
INSERT INTO materias
    (id_materia, id_carrera, codigo, nombre, `año_en_carrera`, regimen_cursada, carga_horaria_total, activa)
VALUES
    -- Tecnicatura Universitaria en Desarrollo de Software (3 años)
    (101, 1, '101', 'Introducción a la Programación',          1, 'cuatrimestral',  96, 1),
    (102, 1, '102', 'Matemática I',                            1, 'cuatrimestral',  96, 1),
    (103, 1, '103', 'Arquitectura de Computadoras',            1, 'cuatrimestral',  96, 1),
    (104, 1, '104', 'Comunicación y Redacción Técnica',        1, 'cuatrimestral',  64, 1),
    (105, 1, '105', 'Programación Orientada a Objetos',        1, 'cuatrimestral',  96, 1),
    (106, 1, '106', 'Álgebra y Lógica Computacional',          1, 'cuatrimestral',  96, 1),
    (107, 1, '107', 'Estructuras de Datos',                    2, 'cuatrimestral',  96, 1),
    (108, 1, '108', 'Bases de Datos',                          2, 'cuatrimestral',  96, 1),
    (109, 1, '109', 'Sistemas Operativos',                     2, 'cuatrimestral',  96, 1),
    (110, 1, '110', 'Desarrollo Web Frontend',                 2, 'cuatrimestral',  96, 1),
    (111, 1, '111', 'Desarrollo Web Backend',                  2, 'cuatrimestral',  96, 1),
    (112, 1, '112', 'Redes de Computadoras',                   2, 'cuatrimestral',  96, 1),
    (113, 1, '113', 'Ingeniería de Software I',                3, 'cuatrimestral',  96, 1),
    (114, 1, '114', 'Testing y Calidad de Software',           3, 'cuatrimestral',  96, 1),
    (115, 1, '115', 'Programación Móvil',                      3, 'cuatrimestral',  96, 1),
    (116, 1, '116', 'DevOps y Cloud',                          3, 'cuatrimestral',  96, 1),
    (117, 1, '117', 'Seguridad en Aplicaciones',               3, 'cuatrimestral',  96, 1),
    (118, 1, '118', 'Proyecto Final de Software',              3, 'anual',        160, 1),

    -- Licenciatura en Sistemas (5 años)
    (201, 2, '201', 'Introducción a la Ingeniería en Sistemas',1, 'cuatrimestral',  64, 1),
    (202, 2, '202', 'Análisis Matemático I',                   1, 'cuatrimestral',  96, 1),
    (203, 2, '203', 'Álgebra y Geometría Analítica',           1, 'cuatrimestral',  96, 1),
    (204, 2, '204', 'Algoritmos y Estructuras de Datos I',     1, 'cuatrimestral',  96, 1),
    (205, 2, '205', 'Sistemas y Organizaciones',               1, 'cuatrimestral',  64, 1),
    (206, 2, '206', 'Programación I',                          1, 'cuatrimestral',  96, 1),
    (207, 2, '207', 'Análisis Matemático II',                  1, 'cuatrimestral',  96, 1),
    (208, 2, '208', 'Algoritmos y Estructuras de Datos II',    2, 'cuatrimestral',  96, 1),
    (209, 2, '209', 'Programación II',                         2, 'cuatrimestral',  96, 1),
    (210, 2, '210', 'Matemática Discreta',                     2, 'cuatrimestral',  96, 1),
    (211, 2, '211', 'Sistemas de Bases de Datos',              2, 'cuatrimestral',  96, 1),
    (212, 2, '212', 'Arquitectura de Computadoras',            2, 'cuatrimestral',  96, 1),
    (213, 2, '213', 'Probabilidad y Estadística',              2, 'cuatrimestral',  96, 1),
    (214, 2, '214', 'Teoría de la Computación',                2, 'cuatrimestral',  96, 1),
    (215, 2, '215', 'Sistemas Operativos',                     3, 'cuatrimestral',  96, 1),
    (216, 2, '216', 'Redes de Computadoras',                   3, 'cuatrimestral',  96, 1),
    (217, 2, '217', 'Ingeniería de Software',                  3, 'cuatrimestral',  96, 1),
    (218, 2, '218', 'Paradigmas de Programación',              3, 'cuatrimestral',  96, 1),
    (219, 2, '219', 'Investigación Operativa',                 3, 'cuatrimestral',  96, 1),
    (220, 2, '220', 'Bases de Datos Avanzadas',                3, 'cuatrimestral',  96, 1),
    (221, 2, '221', 'Arquitectura de Software',                4, 'cuatrimestral',  96, 1),
    (222, 2, '222', 'Inteligencia Artificial',                 4, 'cuatrimestral',  96, 1),
    (223, 2, '223', 'Seguridad Informática',                   4, 'cuatrimestral',  96, 1),
    (224, 2, '224', 'Sistemas Distribuidos',                   4, 'cuatrimestral',  96, 1),
    (225, 2, '225', 'Minería de Datos',                        4, 'cuatrimestral',  96, 1),
    (226, 2, '226', 'Computación Concurrente y Paralela',      4, 'cuatrimestral',  96, 1),
    (227, 2, '227', 'Gestión de Proyectos',                    5, 'cuatrimestral',  96, 1),
    (228, 2, '228', 'Auditoría y Calidad de Sistemas',         5, 'cuatrimestral',  96, 1),
    (229, 2, '229', 'Legislación Informática',                 5, 'cuatrimestral',  64, 1),
    (230, 2, '230', 'Emprendedorismo Tecnológico',             5, 'cuatrimestral',  64, 1),
    (231, 2, '231', 'Trabajo Final de Grado',                  5, 'anual',        200, 1),

    -- Tecnicatura Universitaria en Ciberseguridad (3 años)
    (301, 3, '301', 'Fundamentos de Seguridad Informática',    1, 'cuatrimestral',  96, 1),
    (302, 3, '302', 'Introducción a la Programación',          1, 'cuatrimestral',  96, 1),
    (303, 3, '303', 'Redes I',                                 1, 'cuatrimestral',  96, 1),
    (304, 3, '304', 'Matemática para la Seguridad',            1, 'cuatrimestral',  96, 1),
    (305, 3, '305', 'Sistemas Operativos I',                   1, 'cuatrimestral',  96, 1),
    (306, 3, '306', 'Bases de Datos',                          1, 'cuatrimestral',  96, 1),
    (307, 3, '307', 'Criptografía Aplicada',                   2, 'cuatrimestral',  96, 1),
    (308, 3, '308', 'Seguridad en Redes',                      2, 'cuatrimestral',  96, 1),
    (309, 3, '309', 'Ethical Hacking',                         2, 'cuatrimestral',  96, 1),
    (310, 3, '310', 'Análisis Forense Digital',                2, 'cuatrimestral',  96, 1),
    (311, 3, '311', 'Seguridad en Aplicaciones Web',           2, 'cuatrimestral',  96, 1),
    (312, 3, '312', 'Sistemas Operativos II',                  2, 'cuatrimestral',  96, 1),
    (313, 3, '313', 'Gestión de Incidentes',                   3, 'cuatrimestral',  96, 1),
    (314, 3, '314', 'Seguridad en Cloud',                      3, 'cuatrimestral',  96, 1),
    (315, 3, '315', 'Análisis de Malware',                     3, 'cuatrimestral',  96, 1),
    (316, 3, '316', 'Proyecto Final de Ciberseguridad',        3, 'anual',        160, 1);

-- ---------------------------------------------------------------------------
-- Correlatividades
-- ---------------------------------------------------------------------------
INSERT INTO correlatividades (id_materia, id_materia_requisito, tipo_requisito) VALUES
    -- Tecnicatura Universitaria en Desarrollo de Software
    (107, 101, 'regularizada'),
    (107, 102, 'regularizada'),
    (108, 101, 'regularizada'),
    (109, 103, 'regularizada'),
    (110, 105, 'regularizada'),
    (111, 110, 'regularizada'),
    (111, 108, 'regularizada'),
    (112, 103, 'regularizada'),
    (113, 107, 'regularizada'),
    (113, 105, 'regularizada'),
    (114, 105, 'regularizada'),
    (114, 108, 'regularizada'),
    (115, 105, 'regularizada'),
    (116, 109, 'regularizada'),
    (116, 112, 'regularizada'),
    (117, 108, 'regularizada'),
    (117, 112, 'regularizada'),
    (118, 113, 'aprobada'),
    (118, 114, 'regularizada'),
    (118, 111, 'regularizada'),

    -- Licenciatura en Sistemas
    (208, 204, 'aprobada'),
    (208, 207, 'regularizada'),
    (209, 206, 'aprobada'),
    (210, 203, 'regularizada'),
    (211, 204, 'regularizada'),
    (212, 204, 'regularizada'),
    (213, 202, 'regularizada'),
    (214, 208, 'regularizada'),
    (214, 210, 'regularizada'),
    (215, 212, 'regularizada'),
    (215, 208, 'regularizada'),
    (216, 208, 'regularizada'),
    (217, 209, 'regularizada'),
    (217, 208, 'regularizada'),
    (218, 209, 'aprobada'),
    (219, 202, 'regularizada'),
    (219, 213, 'regularizada'),
    (220, 211, 'aprobada'),
    (221, 217, 'regularizada'),
    (221, 218, 'regularizada'),
    (222, 208, 'aprobada'),
    (222, 213, 'regularizada'),
    (223, 216, 'regularizada'),
    (224, 215, 'regularizada'),
    (224, 216, 'regularizada'),
    (225, 220, 'regularizada'),
    (225, 213, 'regularizada'),
    (226, 215, 'aprobada'),
    (227, 217, 'regularizada'),
    (228, 217, 'regularizada'),
    (228, 221, 'regularizada'),
    (229, 201, 'regularizada'),
    (230, 227, 'regularizada'),
    (231, 228, 'aprobada'),
    (231, 227, 'aprobada'),
    (231, 221, 'aprobada'),

    -- Tecnicatura Universitaria en Ciberseguridad
    (307, 301, 'regularizada'),
    (307, 304, 'regularizada'),
    (308, 303, 'regularizada'),
    (309, 305, 'regularizada'),
    (309, 301, 'regularizada'),
    (310, 303, 'regularizada'),
    (310, 305, 'regularizada'),
    (311, 302, 'regularizada'),
    (311, 306, 'regularizada'),
    (312, 305, 'aprobada'),
    (313, 308, 'regularizada'),
    (313, 309, 'regularizada'),
    (314, 308, 'regularizada'),
    (315, 305, 'regularizada'),
    (315, 309, 'regularizada'),
    (316, 310, 'regularizada'),
    (316, 313, 'regularizada');

-- ---------------------------------------------------------------------------
-- Períodos del ciclo 2026 (sin calendario 2027)
-- ---------------------------------------------------------------------------
INSERT INTO periodos
    (id_periodo, `año`, tipo, fecha_inicio, fecha_fin,
     inscripcion_comisiones_abierta, inscripcion_finales_abierta, activo)
VALUES
    (1, 2026, 'primer_cuatrimestre',  '2026-03-02', '2026-06-30', 0, 0, 1),
    (2, 2026, 'segundo_cuatrimestre', '2026-08-03', '2026-11-30', 0, 1, 1);

-- ---------------------------------------------------------------------------
-- Personas: docentes
-- Hash BCrypt (work factor 12) de la contraseña Demo1234!.
-- ---------------------------------------------------------------------------
SET @hash_demo = '$2a$12$lqkm6cHyu2bD8Iy3yLJ/1O97eHIx.y65SoBuPMe2fJPRfJoQ.Tp22';

INSERT INTO personas
    (id_persona, nombre, apellido, dni, sexo, fecha_nacimiento, telefono, domicilio,
     email, username, password_hash, activo, fecha_registro)
VALUES
    (501, 'Martín',    'Álvarez',    '30111001', 'masculino', '1978-04-12', '11-4011-1001', 'Av. Corrientes 1234',   'malvarez@demo.local',   'malvarez',   @hash_demo, 1, '2024-02-10 09:00:00'),
    (502, 'Laura',     'Benítez',    '30222002', 'femenino',  '1982-09-23', '11-4022-2002', 'Av. Santa Fe 2450',     'lbenitez@demo.local',   'lbenitez',   @hash_demo, 1, '2024-02-10 09:05:00'),
    (503, 'Diego',     'Ferreyra',   '30333003', 'masculino', '1975-01-30', '11-4033-3003', 'Av. Belgrano 890',      'dferreyra@demo.local',  'dferreyra',  @hash_demo, 1, '2024-02-10 09:10:00'),
    (504, 'Sofía',     'Ríos',       '30444004', 'femenino',  '1986-06-18', '11-4044-4004', 'Av. Callao 1770',       'srios@demo.local',      'srios',      @hash_demo, 1, '2024-02-10 09:15:00'),
    (505, 'Pablo',     'Sosa',       '30555005', 'masculino', '1980-11-05', '11-4055-5005', 'Av. Rivadavia 3300',    'psosa@demo.local',      'psosa',      @hash_demo, 1, '2024-02-10 09:20:00'),
    (506, 'Carolina',  'Méndez',     '30666006', 'femenino',  '1990-02-14', '11-4066-6006', 'Av. Díaz Vélez 4500',   'cmendez@demo.local',    'cmendez',    @hash_demo, 1, '2024-02-10 09:25:00'),
    (507, 'Gustavo',   'Ramírez',    '30777007', 'masculino', '1977-08-02', '11-4077-7007', 'Av. Córdoba 2100',      'gramirez@demo.local',   'gramirez',   @hash_demo, 1, '2024-02-10 09:30:00'),
    (508, 'Valeria',   'Núñez',      '30888008', 'femenino',  '1984-03-27', '11-4088-8008', 'Av. Juan B. Justo 500', 'vnunez@demo.local',     'vnunez',     @hash_demo, 1, '2024-02-10 09:35:00'),
    (509, 'Andrés',    'Molina',     '30999009', 'masculino', '1988-10-15', '11-4099-9009', 'Av. Pueyrredón 1800',   'amolina@demo.local',    'amolina',    @hash_demo, 1, '2024-02-10 09:40:00'),
    (510, 'Julieta',   'Herrera',    '31000110', 'femenino',  '1983-12-01', '11-4100-0110', 'Av. Warnes 900',        'jherrera@demo.local',   'jherrera',   @hash_demo, 1, '2024-02-10 09:45:00'),
    (511, 'Federico',  'Castro',     '31111211', 'masculino', '1979-05-20', '11-4111-1211', 'Av. Triunvirato 3200',  'fcastro@demo.local',    'fcastro',    @hash_demo, 1, '2024-02-10 09:50:00'),
    (512, 'Mariana',   'Suárez',     '31222312', 'femenino',  '1987-07-09', '11-4122-2312', 'Av. Forest 600',        'msuarez@demo.local',    'msuarez',    @hash_demo, 1, '2024-02-10 09:55:00'),
    (513, 'Nicolás',   'Acosta',     '31333413', 'masculino', '1981-09-11', '11-4133-3413', 'Av. Álvarez Thomas 400','nacosta@demo.local',    'nacosta',    @hash_demo, 1, '2024-02-10 10:00:00'),
    (514, 'Florencia', 'Ponce',      '31444514', 'femenino',  '1991-01-22', '11-4144-4514', 'Av. Cabildo 2100',      'fponce@demo.local',     'fponce',     @hash_demo, 1, '2024-02-10 10:05:00'),
    (515, 'Rodrigo',   'Medina',     '31555615', 'masculino', '1976-11-28', '11-4155-5615', 'Av. Lacroze 1500',      'rmedina@demo.local',    'rmedina',    @hash_demo, 1, '2024-02-10 10:10:00'),
    (516, 'Camila',    'Roldán',     '31666716', 'femenino',  '1989-04-03', '11-4166-6716', 'Av. Corrientes 5400',   'croldan@demo.local',    'croldan',    @hash_demo, 1, '2024-02-10 10:15:00'),
    (517, 'Emiliano',  'Gutiérrez',  '31777817', 'masculino', '1985-06-30', '11-4177-7817', 'Av. San Juan 2900',     'egutierrez@demo.local', 'egutierrez', @hash_demo, 1, '2024-02-10 10:20:00'),
    (518, 'Agustina',  'Ledesma',    '31888918', 'femenino',  '1992-08-17', '11-4188-8918', 'Av. La Plata 800',      'aledesma@demo.local',   'aledesma',   @hash_demo, 1, '2024-02-10 10:25:00'),
    (519, 'Leandro',   'Cabrera',    '31999019', 'masculino', '1980-02-25', '11-4199-9019', 'Av. Boedo 1200',        'lcabrera@demo.local',   'lcabrera',   @hash_demo, 1, '2024-02-10 10:30:00'),
    (520, 'Brenda',    'Villalba',   '32100120', 'femenino',  '1993-10-06', '11-4210-0120', 'Av. Entre Ríos 700',    'bvillalba@demo.local',  'bvillalba',  @hash_demo, 1, '2024-02-10 10:35:00');

-- ---------------------------------------------------------------------------
-- Personas: alumnos (generados por cohorte)
--   TUDES        (carrera 1): 60 alumnos (25/20/15)   -> personas 601-660
--   Lic. Sistemas(carrera 2): 70 alumnos (18/16/14/12/10) -> personas 661-730
--   Ciberseguridad(carrera 3): 42 alumnos (18/14/10)   -> personas 731-772
-- ---------------------------------------------------------------------------
CREATE TEMPORARY TABLE tmp_nombres (n INT PRIMARY KEY AUTO_INCREMENT, nombre VARCHAR(40));
INSERT INTO tmp_nombres (nombre) VALUES
    ('Ana'),('Bruno'),('Carla'),('Damián'),('Elena'),('Facundo'),('Gabriela'),('Hugo'),
    ('Ivana'),('Julián'),('Karen'),('Lautaro'),('Micaela'),('Nicolás'),('Olivia'),('Pedro'),
    ('Quimey'),('Rocío'),('Santiago'),('Tamara'),('Ulises'),('Valentina'),('Walter'),('Ximena'),
    ('Yamila'),('Zoe'),('Agustín'),('Belén'),('Ciro'),('Delfina'),('Ezequiel'),('Fiorella');

CREATE TEMPORARY TABLE tmp_apellidos (n INT PRIMARY KEY AUTO_INCREMENT, apellido VARCHAR(40));
INSERT INTO tmp_apellidos (apellido) VALUES
    ('Álvarez'),('Benítez'),('Castro'),('Díaz'),('Espinosa'),('Ferreyra'),('Gómez'),('Herrera'),
    ('Ibarra'),('Jiménez'),('Kaiser'),('Luna'),('Méndez'),('Núñez'),('Ortega'),('Pérez'),
    ('Quiroga'),('Ríos'),('Sosa'),('Torres'),('Ulloa'),('Vega'),('Weiss'),('Yáñez'),
    ('Zabala'),('Acosta'),('Bianchi'),('Cardozo'),('Domínguez'),('Etcheverry'),('Funes'),('García');

-- TUDES (carrera 1)
INSERT INTO personas
    (id_persona, nombre, apellido, dni, sexo, fecha_nacimiento, telefono, domicilio,
     email, username, password_hash, activo, fecha_registro)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 60)
SELECT
    600 + seq.n,
    (SELECT nombre FROM tmp_nombres WHERE n = ((seq.n - 1) % 32) + 1),
    (SELECT apellido FROM tmp_apellidos WHERE n = (((seq.n - 1) * 7) % 32) + 1),
    LPAD(40000000 + (600 + seq.n) * 97, 8, '0'),
    IF(seq.n % 2 = 0, 'masculino', 'femenino'),
    DATE_ADD('1999-01-01', INTERVAL ((seq.n * 71) % 3000) DAY),
    CONCAT('11-', LPAD(44000000 + (600 + seq.n) * 13, 8, '0')),
    CONCAT('Calle Falsa ', seq.n, ' Nº ', seq.n * 7),
    CONCAT('alumno', 600 + seq.n, '@demo.local'),
    CONCAT('alumno', 600 + seq.n),
    @hash_demo, 1, '2026-03-01 10:00:00'
FROM seq;

-- Licenciatura en Sistemas (carrera 2)
INSERT INTO personas
    (id_persona, nombre, apellido, dni, sexo, fecha_nacimiento, telefono, domicilio,
     email, username, password_hash, activo, fecha_registro)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 70)
SELECT
    660 + seq.n,
    (SELECT nombre FROM tmp_nombres WHERE n = ((seq.n + 5) % 32) + 1),
    (SELECT apellido FROM tmp_apellidos WHERE n = (((seq.n + 5) * 7) % 32) + 1),
    LPAD(40000000 + (660 + seq.n) * 97, 8, '0'),
    IF(seq.n % 2 = 1, 'masculino', 'femenino'),
    DATE_ADD('1998-01-01', INTERVAL ((seq.n * 53) % 3000) DAY),
    CONCAT('11-', LPAD(44000000 + (660 + seq.n) * 13, 8, '0')),
    CONCAT('Av. Rivadavia ', seq.n * 5, ' Nº ', seq.n * 3),
    CONCAT('alumno', 660 + seq.n, '@demo.local'),
    CONCAT('alumno', 660 + seq.n),
    @hash_demo, 1, '2026-03-01 10:00:00'
FROM seq;

-- Ciberseguridad (carrera 3)
INSERT INTO personas
    (id_persona, nombre, apellido, dni, sexo, fecha_nacimiento, telefono, domicilio,
     email, username, password_hash, activo, fecha_registro)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 42)
SELECT
    730 + seq.n,
    (SELECT nombre FROM tmp_nombres WHERE n = ((seq.n + 11) % 32) + 1),
    (SELECT apellido FROM tmp_apellidos WHERE n = (((seq.n + 11) * 7) % 32) + 1),
    LPAD(40000000 + (730 + seq.n) * 97, 8, '0'),
    IF(seq.n % 2 = 0, 'masculino', 'femenino'),
    DATE_ADD('2000-01-01', INTERVAL ((seq.n * 43) % 3000) DAY),
    CONCAT('11-', LPAD(44000000 + (730 + seq.n) * 13, 8, '0')),
    CONCAT('Av. San Martín ', seq.n * 3, ' Nº ', seq.n * 9),
    CONCAT('alumno', 730 + seq.n, '@demo.local'),
    CONCAT('alumno', 730 + seq.n),
    @hash_demo, 1, '2026-03-01 10:00:00'
FROM seq;

-- ---------------------------------------------------------------------------
-- Roles de las personas
-- ---------------------------------------------------------------------------
INSERT INTO personas_roles (id_persona, id_rol, activo)
SELECT id_persona, @rol_profesor, 1 FROM personas WHERE id_persona BETWEEN 501 AND 520;

INSERT INTO personas_roles (id_persona, id_rol, activo)
SELECT id_persona, @rol_alumno, 1 FROM personas WHERE id_persona > 600;

-- ---------------------------------------------------------------------------
-- Inscripciones a carrera (y tabla auxiliar de cohorte)
--   Cohorte = año del plan en el que está el alumno.
--   TUDES       : n 1-25 -> año 1, 26-45 -> año 2, 46-60 -> año 3.
--   Lic. Sistemas: n 1-18 -> año 1, 19-34 -> año 2, 35-48 -> año 3,
--                  49-60 -> año 4, 61-70 -> año 5.
--   Ciberseguridad: n 1-18 -> año 1, 19-32 -> año 2, 33-42 -> año 3.
-- ---------------------------------------------------------------------------
CREATE TEMPORARY TABLE tmp_cohortes (
    id_inscripcion_carrera INT PRIMARY KEY,
    id_carrera INT NOT NULL,
    anio_plan SMALLINT NOT NULL
);

-- TUDES
INSERT INTO inscripciones_carrera
    (id_inscripcion_carrera, id_persona, id_carrera, fecha_inscripcion, `año_ultima_reinscripcion`, estado)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 60)
SELECT
    1000 + seq.n,
    600 + seq.n,
    1,
    CASE
        WHEN seq.n <= 25 THEN '2026-03-01 09:00:00'
        WHEN seq.n <= 45 THEN '2025-03-01 09:00:00'
        ELSE '2024-03-01 09:00:00'
    END,
    2026,
    'activa'
FROM seq;

INSERT INTO tmp_cohortes (id_inscripcion_carrera, id_carrera, anio_plan)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 60)
SELECT
    1000 + seq.n,
    1,
    CASE WHEN seq.n <= 25 THEN 1 WHEN seq.n <= 45 THEN 2 ELSE 3 END
FROM seq;

-- Licenciatura en Sistemas
INSERT INTO inscripciones_carrera
    (id_inscripcion_carrera, id_persona, id_carrera, fecha_inscripcion, `año_ultima_reinscripcion`, estado)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 70)
SELECT
    2000 + seq.n,
    660 + seq.n,
    2,
    CASE
        WHEN seq.n <= 18 THEN '2026-03-01 09:00:00'
        WHEN seq.n <= 34 THEN '2025-03-01 09:00:00'
        WHEN seq.n <= 48 THEN '2024-03-01 09:00:00'
        WHEN seq.n <= 60 THEN '2023-03-01 09:00:00'
        ELSE '2022-03-01 09:00:00'
    END,
    2026,
    'activa'
FROM seq;

INSERT INTO tmp_cohortes (id_inscripcion_carrera, id_carrera, anio_plan)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 70)
SELECT
    2000 + seq.n,
    2,
    CASE
        WHEN seq.n <= 18 THEN 1
        WHEN seq.n <= 34 THEN 2
        WHEN seq.n <= 48 THEN 3
        WHEN seq.n <= 60 THEN 4
        ELSE 5
    END
FROM seq;

-- Ciberseguridad
INSERT INTO inscripciones_carrera
    (id_inscripcion_carrera, id_persona, id_carrera, fecha_inscripcion, `año_ultima_reinscripcion`, estado)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 42)
SELECT
    3000 + seq.n,
    730 + seq.n,
    3,
    CASE
        WHEN seq.n <= 18 THEN '2026-03-01 09:00:00'
        WHEN seq.n <= 32 THEN '2025-03-01 09:00:00'
        ELSE '2024-03-01 09:00:00'
    END,
    2026,
    'activa'
FROM seq;

INSERT INTO tmp_cohortes (id_inscripcion_carrera, id_carrera, anio_plan)
WITH RECURSIVE seq(n) AS (SELECT 1 UNION ALL SELECT n + 1 FROM seq WHERE n < 42)
SELECT
    3000 + seq.n,
    3,
    CASE WHEN seq.n <= 18 THEN 1 WHEN seq.n <= 32 THEN 2 ELSE 3 END
FROM seq;

-- ---------------------------------------------------------------------------
-- Comisiones
--   Cada materia tiene una comisión 'A' en su cuatrimestre (id_periodo 1 o 2).
--   Las materias de 1.er año tienen además una comisión 'B' (turno noche).
-- ---------------------------------------------------------------------------
CREATE TEMPORARY TABLE tmp_cuatrimestre (
    id_materia INT PRIMARY KEY,
    id_periodo  INT NOT NULL
);

INSERT INTO tmp_cuatrimestre (id_materia, id_periodo) VALUES
    -- TUDES
    (101,1),(102,1),(103,1),(104,2),(105,2),(106,2),
    (107,1),(108,1),(109,1),(110,2),(111,2),(112,2),
    (113,1),(114,1),(115,1),(116,2),(117,2),(118,2),
    -- Licenciatura en Sistemas
    (201,1),(202,1),(203,1),(204,2),(205,2),(206,2),(207,2),
    (208,1),(209,1),(210,1),(211,2),(212,2),(213,2),(214,2),
    (215,1),(216,1),(217,1),(218,2),(219,2),(220,2),
    (221,1),(222,1),(223,1),(224,2),(225,2),(226,2),
    (227,1),(228,1),(229,2),(230,2),(231,2),
    -- Ciberseguridad
    (301,1),(302,1),(303,1),(304,2),(305,2),(306,2),
    (307,1),(308,1),(309,1),(310,2),(311,2),(312,2),
    (313,1),(314,1),(315,2),(316,2);

-- Comisión A
INSERT INTO comisiones
    (id_comision, id_materia, id_periodo, codigo, turno, modalidad_dictado,
     cupo_maximo, lista_espera_maxima, activo)
SELECT
    1000 * tc.id_periodo + m.id_materia,
    m.id_materia,
    tc.id_periodo,
    'A',
    CASE
        WHEN m.id_materia % 3 = 0 THEN 'mañana'
        WHEN m.id_materia % 3 = 1 THEN 'tarde'
        ELSE 'noche'
    END,
    CASE WHEN m.id_materia % 2 = 0 THEN 'presencial' ELSE 'hibrida' END,
    40,
    10,
    1
FROM materias m
JOIN tmp_cuatrimestre tc ON tc.id_materia = m.id_materia;

-- Comisión B (solo 1.er año, turno noche / virtual)
INSERT INTO comisiones
    (id_comision, id_materia, id_periodo, codigo, turno, modalidad_dictado,
     cupo_maximo, lista_espera_maxima, activo)
SELECT
    3000 + m.id_materia,
    m.id_materia,
    tc.id_periodo,
    'B',
    'noche',
    'virtual',
    40,
    10,
    1
FROM materias m
JOIN tmp_cuatrimestre tc ON tc.id_materia = m.id_materia
WHERE m.`año_en_carrera` = 1;

-- ---------------------------------------------------------------------------
-- Asignaciones docentes
--   Un titular por materia (nivel materia, sin comisión).
--   Un JTP en las materias de 1.er año.
--   Un par de asignaciones a comisión específica para mostrar ese caso.
-- ---------------------------------------------------------------------------
INSERT INTO asignaciones_docentes
    (id_materia, id_persona, id_comision, cargo, fecha_desde, fecha_hasta, activo)
SELECT
    m.id_materia,
    501 + ((ROW_NUMBER() OVER (ORDER BY m.id_materia) - 1) % 20),
    NULL,
    'profesor_titular',
    '2026-03-01',
    NULL,
    1
FROM materias m;

INSERT INTO asignaciones_docentes
    (id_materia, id_persona, id_comision, cargo, fecha_desde, fecha_hasta, activo)
SELECT
    m.id_materia,
    501 + ((ROW_NUMBER() OVER (ORDER BY m.id_materia) + 9) % 20),
    NULL,
    'jefe_trabajos_practicos',
    '2026-03-01',
    NULL,
    1
FROM materias m
WHERE m.`año_en_carrera` = 1;

INSERT INTO asignaciones_docentes
    (id_materia, id_persona, id_comision, cargo, fecha_desde, fecha_hasta, activo)
VALUES
    (101, 520, 3101, 'ayudante_primera', '2026-03-01', NULL, 1),
    (204, 519, 3204, 'ayudante_primera', '2026-03-01', NULL, 1),
    (301, 518, 3301, 'profesor_adjunto', '2026-03-01', NULL, 1);

-- ---------------------------------------------------------------------------
-- Inscripciones a comisión
--   Cada alumno cursa las materias de su año (ambos cuatrimestres).
--   1.er año se reparte entre comisión A y B; el resto va a la comisión A.
--   Condición: mayormente 'regular', una minoría 'libre'.
-- ---------------------------------------------------------------------------
INSERT INTO inscripciones_comision
    (id_inscripcion_carrera, id_comision, estado, condicion, fecha_inscripcion)
SELECT
    tc.id_inscripcion_carrera,
    co.id_comision,
    'inscripto',
    CASE WHEN (tc.id_inscripcion_carrera + co.id_materia) % 6 = 0 THEN 'libre' ELSE 'regular' END,
    DATE_ADD(IF(co.id_periodo = 1, '2026-03-02 08:00:00', '2026-08-03 08:00:00'),
             INTERVAL (tc.id_inscripcion_carrera % 200) MINUTE)
FROM tmp_cohortes tc
JOIN materias m ON m.id_carrera = tc.id_carrera AND m.`año_en_carrera` = tc.anio_plan
JOIN comisiones co ON co.id_materia = m.id_materia AND co.codigo = 'A'
WHERE tc.anio_plan > 1 OR tc.id_inscripcion_carrera % 2 = 0;

INSERT INTO inscripciones_comision
    (id_inscripcion_carrera, id_comision, estado, condicion, fecha_inscripcion)
SELECT
    tc.id_inscripcion_carrera,
    co.id_comision,
    'inscripto',
    CASE WHEN (tc.id_inscripcion_carrera + co.id_materia) % 6 = 0 THEN 'libre' ELSE 'regular' END,
    DATE_ADD(IF(co.id_periodo = 1, '2026-03-02 08:00:00', '2026-08-03 08:00:00'),
             INTERVAL (tc.id_inscripcion_carrera % 200) MINUTE)
FROM tmp_cohortes tc
JOIN materias m ON m.id_carrera = tc.id_carrera AND m.`año_en_carrera` = tc.anio_plan
JOIN comisiones co ON co.id_materia = m.id_materia AND co.codigo = 'B'
WHERE tc.anio_plan = 1 AND tc.id_inscripcion_carrera % 2 = 1;

-- ---------------------------------------------------------------------------
-- Mesas de examen — Diciembre 2026
--   Primer llamado: 1.ª semana (1 al 4 de diciembre).
--   Segundo llamado: 3.ª semana (15 al 18 de diciembre).
-- ---------------------------------------------------------------------------
INSERT INTO examenes (id_examen, id_materia, id_periodo, fecha, aula) VALUES
    -- Primer llamado
    (4001, 101, 2, '2026-12-01 18:00:00', 'Aula Magna'),
    (4002, 105, 2, '2026-12-01 20:00:00', 'Laboratorio 1'),
    (4003, 201, 2, '2026-12-02 18:00:00', 'Aula 4'),
    (4004, 204, 2, '2026-12-02 20:00:00', 'Laboratorio 2'),
    (4005, 301, 2, '2026-12-03 18:00:00', 'Aula 6'),
    (4006, 305, 2, '2026-12-03 20:00:00', 'Laboratorio 3'),
    (4007, 107, 2, '2026-12-04 18:00:00', 'Aula 2'),
    (4008, 208, 2, '2026-12-04 20:00:00', 'Laboratorio 4'),

    -- Segundo llamado
    (4101, 101, 2, '2026-12-15 18:00:00', 'Aula Magna'),
    (4102, 105, 2, '2026-12-15 20:00:00', 'Laboratorio 1'),
    (4103, 201, 2, '2026-12-16 18:00:00', 'Aula 4'),
    (4104, 204, 2, '2026-12-16 20:00:00', 'Laboratorio 2'),
    (4105, 301, 2, '2026-12-17 18:00:00', 'Aula 6'),
    (4106, 305, 2, '2026-12-17 20:00:00', 'Laboratorio 3'),
    (4107, 107, 2, '2026-12-18 18:00:00', 'Aula 2'),
    (4108, 208, 2, '2026-12-18 20:00:00', 'Laboratorio 4');

-- ---------------------------------------------------------------------------
-- Inscripciones a examen
--   Primer llamado: actas ya cerradas (presentes/ausentes con nota).
--   Segundo llamado: inscripciones abiertas (estado 'inscripto').
-- ---------------------------------------------------------------------------
INSERT INTO inscripciones_examen
    (id_inscripcion_carrera, id_examen, estado, nota, fecha_inscripcion)
VALUES
    -- Primer llamado — Introducción a la Programación (TUDES 101)
    (1001, 4001, 'presente', 8.00, '2026-11-20 10:00:00'),
    (1002, 4001, 'presente', 4.00, '2026-11-20 10:05:00'),
    (1003, 4001, 'ausente',  NULL, '2026-11-20 10:10:00'),

    -- Primer llamado — Programación Orientada a Objetos (TUDES 105)
    (1001, 4002, 'presente', 7.00, '2026-11-20 10:15:00'),
    (1004, 4002, 'ausente',  NULL, '2026-11-20 10:20:00'),
    (1005, 4002, 'presente', 9.00, '2026-11-20 10:25:00'),

    -- Primer llamado — Intro a la Ingeniería (Lic 201)
    (2001, 4003, 'presente', 9.00, '2026-11-21 09:00:00'),
    (2002, 4003, 'presente', 7.50, '2026-11-21 09:05:00'),
    (2003, 4003, 'ausente',  NULL, '2026-11-21 09:10:00'),

    -- Primer llamado — Algoritmos I (Lic 204)
    (2001, 4004, 'presente', 8.00, '2026-11-21 09:15:00'),
    (2006, 4004, 'ausente',  NULL, '2026-11-21 09:20:00'),

    -- Primer llamado — Fundamentos de Seguridad (Ciber 301)
    (3001, 4005, 'presente', 8.00, '2026-11-22 11:00:00'),
    (3002, 4005, 'ausente',  NULL, '2026-11-22 11:05:00'),
    (3003, 4005, 'presente', 7.00, '2026-11-22 11:10:00'),

    -- Primer llamado — Sistemas Operativos I (Ciber 305)
    (3001, 4006, 'presente', 6.00, '2026-11-22 11:15:00'),
    (3006, 4006, 'ausente',  NULL, '2026-11-22 11:20:00'),

    -- Primer llamado — Estructuras de Datos (TUDES 107)
    (1026, 4007, 'presente', 8.00, '2026-11-23 12:00:00'),
    (1027, 4007, 'presente', 7.00, '2026-11-23 12:05:00'),
    (1028, 4007, 'ausente',  NULL, '2026-11-23 12:10:00'),

    -- Primer llamado — Algoritmos II (Lic 208)
    (2019, 4008, 'presente', 9.00, '2026-11-23 12:15:00'),
    (2020, 4008, 'ausente',  NULL, '2026-11-23 12:20:00'),
    (2021, 4008, 'presente', 8.00, '2026-11-23 12:25:00'),

    -- Segundo llamado — Introducción a la Programación (TUDES 101)
    (1004, 4101, 'inscripto', NULL, '2026-12-05 09:00:00'),
    (1005, 4101, 'inscripto', NULL, '2026-12-05 09:05:00'),

    -- Segundo llamado — Programación Orientada a Objetos (TUDES 105)
    (1002, 4102, 'inscripto', NULL, '2026-12-05 09:10:00'),
    (1006, 4102, 'inscripto', NULL, '2026-12-05 09:15:00'),

    -- Segundo llamado — Intro a la Ingeniería (Lic 201)
    (2004, 4103, 'inscripto', NULL, '2026-12-05 09:20:00'),
    (2005, 4103, 'inscripto', NULL, '2026-12-05 09:25:00'),

    -- Segundo llamado — Algoritmos I (Lic 204)
    (2002, 4104, 'inscripto', NULL, '2026-12-05 09:30:00'),
    (2007, 4104, 'inscripto', NULL, '2026-12-05 09:35:00'),

    -- Segundo llamado — Fundamentos de Seguridad (Ciber 301)
    (3004, 4105, 'inscripto', NULL, '2026-12-05 09:40:00'),
    (3005, 4105, 'inscripto', NULL, '2026-12-05 09:45:00'),

    -- Segundo llamado — Sistemas Operativos I (Ciber 305)
    (3002, 4106, 'inscripto', NULL, '2026-12-05 09:50:00'),
    (3007, 4106, 'inscripto', NULL, '2026-12-05 09:55:00'),

    -- Segundo llamado — Estructuras de Datos (TUDES 107)
    (1029, 4107, 'inscripto', NULL, '2026-12-05 10:00:00'),
    (1030, 4107, 'inscripto', NULL, '2026-12-05 10:05:00'),

    -- Segundo llamado — Algoritmos II (Lic 208)
    (2022, 4108, 'inscripto', NULL, '2026-12-05 10:10:00'),
    (2023, 4108, 'inscripto', NULL, '2026-12-05 10:15:00');

COMMIT;
