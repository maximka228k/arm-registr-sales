-- =========================================================================
-- Файл: 03_generate_sales.sql — наполнение таблицы sales тестовыми данными
-- Генерируется ~700 фактов продажи лицензий за 2023-2026 гг. с учётом
-- статусов договора, дат оплаты/активации и срока действия лицензии.
-- =========================================================================

SELECT setseed(0.77);

WITH client_arr AS (
    SELECT array_agg(id ORDER BY id) AS ids, count(*) AS n FROM clients
),
product_arr AS (
    SELECT array_agg(id ORDER BY id) AS ids, count(*) AS n FROM products
),
step1 AS (
    SELECT
        gs AS n,
        ca.ids[1 + floor(random() * ca.n)::int] AS client_id,
        pa.ids[1 + floor(random() * pa.n)::int] AS product_id,
        (2023 + floor(random()*4))::int AS yr
    FROM generate_series(1, 700) AS gs
    CROSS JOIN client_arr ca
    CROSS JOIN product_arr pa
),
step2 AS (
    SELECT *,
        (make_date(yr,1,1) + (floor(random() *
            (CASE WHEN yr = 2026
                  THEN GREATEST((CURRENT_DATE - make_date(yr,1,1))::int - 1, 1)
                  ELSE 330 END)
        ))::int)                                                            AS contract_date,
        (random() < 0.93)                                                   AS is_paid,
        (random() < 0.88)                                                   AS is_activated,
        (CASE WHEN random() < 0.85 THEN 1 WHEN random() < 0.95 THEN 2 ELSE 3 END) AS quantity,
        (CASE floor(random()*3)::int
            WHEN 0 THEN 'Почта России'
            WHEN 1 THEN 'Самовывоз'
            ELSE 'Транспортная компания'
         END)                                                               AS delivery_method
    FROM step1
),
step3 AS (
    SELECT *,
        (CASE WHEN is_paid THEN contract_date + (1 + floor(random()*7))::int ELSE NULL END) AS payment_date
    FROM step2
),
step4 AS (
    SELECT *,
        (CASE WHEN is_paid AND is_activated
              THEN payment_date + (1 + floor(random()*5))::int
              ELSE NULL END) AS activation_date
    FROM step3
),
step5 AS (
    SELECT *,
        activation_date AS valid_from,
        (activation_date + INTERVAL '1 year' - INTERVAL '1 day')::date AS valid_until
    FROM step4
),
final AS (
    SELECT
        s.*,
        CASE
            WHEN NOT is_paid THEN 'Договор сформирован'
            WHEN is_paid AND NOT is_activated THEN 'Оплачен'
            WHEN valid_until IS NOT NULL AND valid_until < CURRENT_DATE THEN 'Закрыт'
            ELSE 'Ключ передан'
        END AS status,
        CASE WHEN is_activated
             THEN upper(substr(md5(random()::text || n), 1, 4)) || '-' ||
                  upper(substr(md5(random()::text || n), 5, 4)) || '-' ||
                  upper(substr(md5(random()::text || n), 9, 4)) || '-' ||
                  upper(substr(md5(random()::text || n),13, 4))
             ELSE NULL END AS license_key
    FROM step5 s
)
INSERT INTO sales (contract_number, client_id, product_id, edition_id, status,
                    contract_date, payment_date, activation_date,
                    valid_from, valid_until, quantity, license_key, delivery_method)
SELECT
    'Д-' || f.yr || '-' || lpad(f.n::text, 5, '0'),
    f.client_id,
    f.product_id,
    le.id,
    f.status,
    f.contract_date,
    f.payment_date,
    f.activation_date,
    f.valid_from,
    f.valid_until,
    f.quantity,
    f.license_key,
    f.delivery_method
FROM final f
JOIN license_editions le ON le.product_id = f.product_id AND le.edition_year = f.yr
ON CONFLICT (contract_number, client_id, edition_id) DO NOTHING;
