-- =========================================================================
-- Файл: 02_reference_data.sql — справочные данные и заполнение
-- справочников тестовыми данными
-- =========================================================================

SELECT setseed(0.42);

-- -------------------------------------------------------------------------
-- products — реальный каталог компании (раздел "Программное обеспечение"
-- сайта armregistr.ru)
-- -------------------------------------------------------------------------
INSERT INTO products (product_code, product_name, document_type) VALUES
('KT-ATTESTAT', 'Лицензия на ПО для заполнения бланков КТ-Аттестат',          'Аттестаты об основном общем и среднем общем образовании'),
('KT-DPP',      'Лицензия на ПО для заполнения бланков КТ-ДПП',              'Документы о повышении квалификации и профессиональной переподготовке'),
('KT-PROF',     'Лицензия на ПО для заполнения бланков КТ-ПРОФ',             'Документы профессионального обучения'),
('KT-SPO',      'Лицензия на ПО для заполнения бланков КТ-СПО',              'Документы о среднем профессиональном образовании'),
('KT-MED',      'Лицензия на ПО для заполнения бланков КТ-МЕД',              'Документы медицинских учреждений'),
('KT-VUZ',      'Лицензия на ПО для заполнения бланков КТ-ВУЗ',              'Дипломы о высшем образовании'),
('KT-NSHK',     'Лицензия на ПО для заполнения бланков об окончании начальной школы', 'Документы об окончании начальной школы')
ON CONFLICT (product_code) DO NOTHING;

-- -------------------------------------------------------------------------
-- license_editions — годовые редакции каждого продукта за 2023-2026 гг.
-- -------------------------------------------------------------------------
INSERT INTO license_editions (product_id, edition_year)
SELECT p.id, y.edition_year
FROM products p
CROSS JOIN (VALUES (2023), (2024), (2025), (2026)) AS y(edition_year)
ON CONFLICT (product_id, edition_year) DO NOTHING;

-- -------------------------------------------------------------------------
-- edition_prices — стоимость лицензии по годам (ежегодная индексация
-- цены на 5-8% от базовой стоимости продукта)
-- -------------------------------------------------------------------------
WITH base_price AS (
    SELECT product_code,
           CASE product_code
               WHEN 'KT-ATTESTAT' THEN 2500
               WHEN 'KT-DPP'      THEN 2500
               WHEN 'KT-PROF'     THEN 2200
               WHEN 'KT-SPO'      THEN 2500
               WHEN 'KT-MED'      THEN 2200
               WHEN 'KT-VUZ'      THEN 2200
               WHEN 'KT-NSHK'     THEN 1800
           END::numeric AS price_2023
    FROM products
)
INSERT INTO edition_prices (edition_id, price)
SELECT le.id,
       ROUND(bp.price_2023 * POWER(1.06, le.edition_year - 2023), 2)
FROM license_editions le
JOIN products p ON p.id = le.product_id
JOIN base_price bp ON bp.product_code = p.product_code
ON CONFLICT (edition_id) DO NOTHING;

-- -------------------------------------------------------------------------
-- clients — синтетический набор организаций-заказчиков (~85 организаций
-- Владимирской области), сгенерирован отдельно по каждому типу учреждений
-- -------------------------------------------------------------------------
CREATE TEMP TABLE tmp_cities (city VARCHAR(50), slug VARCHAR(50), rn INT);
INSERT INTO tmp_cities (city, slug, rn)
SELECT city, slug, row_number() OVER ()
FROM (VALUES
    ('Киржач','kirzhach'), ('Александров','aleksandrov'), ('Кольчугино','kolchugino'),
    ('Юрьев-Польский','yuriev-polsky'), ('Покров','pokrov'), ('Карабаново','karabanovo'),
    ('Струнино','strunino'), ('Лакинск','lakinsk'), ('Камешково','kameshkovo'),
    ('Гусь-Хрустальный','gus-hrustalny'), ('Муром','murom'), ('Ковров','kovrov'),
    ('Суздаль','suzdal'), ('Радужный','raduzhny'), ('Меленки','melenki')
) AS t(city, slug);

-- Школы (3 школы на каждый город)
INSERT INTO clients (org_name, inn, org_type, address, phone, email)
SELECT
    'МБОУ СОШ № ' || n || ' г. ' || c.city,
    lpad(((3300000000 + c.rn * 100 + n * 7)::bigint % 10000000000)::text, 10, '0'),
    'Школа',
    c.city || ', ул. Школьная, д. ' || n,
    '8 (492' || (2 + c.rn % 7) || ') ' || lpad((10+n*3)::text,2,'0') || '-' || lpad((20+n*5)::text,2,'0'),
    'school' || n || '.' || c.slug || '@vladobr.ru'
FROM tmp_cities c
CROSS JOIN generate_series(1,3) AS n;

-- Колледжи СПО (1 на город)
INSERT INTO clients (org_name, inn, org_type, address, phone, email)
SELECT
    'ГБПОУ ВО «' || c.city || ' политехнический колледж»',
    lpad(((3400000000 + c.rn * 113)::bigint % 10000000000)::text, 10, '0'),
    'СПО',
    c.city || ', ул. Ленина, д. ' || (5 + c.rn),
    '8 (492' || (2 + c.rn % 7) || ') ' || lpad((30+c.rn)::text,2,'0') || '-' || lpad((40+c.rn)::text,2,'0'),
    'spo.' || c.slug || '@vladobr.ru'
FROM tmp_cities c;

-- Высшие учебные заведения (только крупные города, 5 шт.)
INSERT INTO clients (org_name, inn, org_type, address, phone, email)
SELECT
    c.city || ' государственный гуманитарный университет',
    lpad(((3500000000 + c.rn * 131)::bigint % 10000000000)::text, 10, '0'),
    'ВУЗ',
    c.city || ', пр-т Университетский, д. 1',
    '8 (492' || (2 + c.rn % 7) || ') ' || lpad((50+c.rn)::text,2,'0') || '-' || lpad((60+c.rn)::text,2,'0'),
    'rectorat@' || c.slug || '-vuz.ru'
FROM tmp_cities c
WHERE c.rn <= 5;

-- Медицинские колледжи (8 шт.)
INSERT INTO clients (org_name, inn, org_type, address, phone, email)
SELECT
    'ГБПОУ ВО «' || c.city || ' медицинский колледж»',
    lpad(((3600000000 + c.rn * 149)::bigint % 10000000000)::text, 10, '0'),
    'Медицинское учреждение',
    c.city || ', ул. Больничная, д. ' || (2 + c.rn),
    '8 (492' || (2 + c.rn % 7) || ') ' || lpad((70+c.rn)::text,2,'0') || '-' || lpad((80+c.rn)::text,2,'0'),
    'med.' || c.slug || '@vladobr.ru'
FROM tmp_cities c
WHERE c.rn <= 8;

-- Учреждения дополнительного образования (10 шт.)
INSERT INTO clients (org_name, inn, org_type, address, phone, email)
SELECT
    'МБУ ДО «Центр дополнительного образования» г. ' || c.city,
    lpad(((3700000000 + c.rn * 157)::bigint % 10000000000)::text, 10, '0'),
    'Доп. образование',
    c.city || ', ул. Молодёжная, д. ' || (3 + c.rn),
    '8 (492' || (2 + c.rn % 7) || ') ' || lpad((90+c.rn)::text,2,'0') || '-' || lpad((11+c.rn)::text,2,'0'),
    'cdo.' || c.slug || '@vladobr.ru'
FROM tmp_cities c
WHERE c.rn <= 10;

DROP TABLE tmp_cities;
