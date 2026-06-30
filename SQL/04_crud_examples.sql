-- =========================================================================
-- Файл: 04_crud_examples.sql — базовые запросы добавления, изменения
-- и извлечения данных (для демонстрации в отчёте по практике)
-- =========================================================================

-- -------------------------------------------------------------------------
-- ДОБАВЛЕНИЕ: регистрация нового заказчика и продажи лицензии
-- -------------------------------------------------------------------------
INSERT INTO clients (org_name, inn, org_type, address, phone, email)
VALUES ('МБОУ СОШ № 7 г. Киржач', '3300012345', 'Школа',
        'г. Киржач, ул. Гагарина, д. 12', '8 (49237) 2-14-50', 'school7.kirzhach@vladobr.ru')
ON CONFLICT (inn) DO NOTHING
RETURNING id, org_name;

INSERT INTO sales (contract_number, client_id, product_id, edition_id,
                    status, contract_date, payment_date, activation_date,
                    valid_from, valid_until, quantity, license_key, delivery_method)
SELECT
    'Д-2026-00701',
    c.id,
    p.id,
    le.id,
    'Договор сформирован',
    CURRENT_DATE,
    NULL, NULL, NULL, NULL,
    1, NULL, 'Почта России'
FROM clients c
JOIN products p          ON p.product_code = 'KT-ATTESTAT'
JOIN license_editions le  ON le.product_id = p.id AND le.edition_year = 2026
WHERE c.inn = '3300012345';

-- -------------------------------------------------------------------------
-- ИЗМЕНЕНИЕ: фиксация оплаты и передачи ключа активации по договору
-- -------------------------------------------------------------------------
UPDATE sales
SET status          = 'Оплачен',
    payment_date    = CURRENT_DATE
WHERE contract_number = 'Д-2026-00701';

UPDATE sales
SET status          = 'Ключ передан',
    activation_date = CURRENT_DATE,
    valid_from       = CURRENT_DATE,
    valid_until      = CURRENT_DATE + INTERVAL '1 year' - INTERVAL '1 day',
    license_key      = 'A1B2-C3D4-E5F6-0007'
WHERE contract_number = 'Д-2026-00701';

-- -------------------------------------------------------------------------
-- ИЗМЕНЕНИЕ: пересчёт цены редакции 2026 года по факту индексации
-- цены предыдущей редакции (2025 г.) на 6%
-- -------------------------------------------------------------------------
UPDATE edition_prices ep
SET price = ROUND(prev.price * 1.06, 2)
FROM edition_prices prev
JOIN license_editions le_prev ON le_prev.id = prev.edition_id
JOIN license_editions le_new  ON le_new.product_id = le_prev.product_id
                              AND le_new.edition_year = le_prev.edition_year + 1
WHERE ep.edition_id = le_new.id
  AND le_prev.edition_year = 2025;

-- -------------------------------------------------------------------------
-- ИЗВЛЕЧЕНИЕ: текущий каталог продуктов с актуальной (2026 г.) ценой
-- -------------------------------------------------------------------------
SELECT p.product_code, p.product_name, ep.price AS price_2026
FROM products p
JOIN license_editions le ON le.product_id = p.id AND le.edition_year = 2026
JOIN edition_prices ep   ON ep.edition_id = le.id
ORDER BY p.product_code;

-- -------------------------------------------------------------------------
-- ИЗВЛЕЧЕНИЕ: история продаж конкретного заказчика
-- -------------------------------------------------------------------------
SELECT s.contract_number, p.product_name, le.edition_year, s.status,
       s.contract_date, s.valid_from, s.valid_until, s.quantity
FROM sales s
JOIN clients c          ON c.id = s.client_id
JOIN products p         ON p.id = s.product_id
JOIN license_editions le ON le.id = s.edition_id
WHERE c.inn = '3300012345'
ORDER BY s.contract_date;

-- -------------------------------------------------------------------------
-- ИЗВЛЕЧЕНИЕ: заказчики с лицензиями, срок действия которых истекает
-- в ближайшие 30 дней (напоминание о продлении)
-- -------------------------------------------------------------------------
SELECT c.org_name, c.phone, c.email, p.product_name, s.valid_until
FROM sales s
JOIN clients c  ON c.id = s.client_id
JOIN products p ON p.id = s.product_id
WHERE s.valid_until BETWEEN CURRENT_DATE AND CURRENT_DATE + INTERVAL '30 days'
ORDER BY s.valid_until;
