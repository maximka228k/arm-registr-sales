-- =========================================================================
-- База данных "Учёт продаж лицензий ПО" — ООО «АРМ-Регистр» (г. Киржач)
-- СУБД: PostgreSQL 15+
-- Файл: 01_ddl.sql — создание структуры базы данных (3НФ)
-- =========================================================================

CREATE DATABASE arm_registr_sales
    WITH ENCODING 'UTF8' LC_COLLATE 'ru_RU.UTF-8' LC_CTYPE 'ru_RU.UTF-8' TEMPLATE template0;

-- Подключаемся к базе arm_registr_sales перед выполнением следующих команд (\c arm_registr_sales)

-- -------------------------------------------------------------------------
-- 1) clients — организации-заказчики (школы, СПО, ВУЗы, медицинские
--    и иные учреждения, приобретающие лицензии на ПО)
-- -------------------------------------------------------------------------
CREATE TABLE clients (
    id        BIGSERIAL PRIMARY KEY,
    org_name  VARCHAR(256) NOT NULL,
    inn       VARCHAR(10)  NOT NULL,  -- ИНН юридического лица (10 цифр)
    org_type  VARCHAR(50)  NOT NULL,   -- школа / СПО / ВУЗ / медицинское учреждение / доп. образование
    address   VARCHAR(256),
    phone     VARCHAR(30),
    email     VARCHAR(100),
    CONSTRAINT uq_clients_inn UNIQUE (inn)
);

COMMENT ON TABLE clients IS 'Организации-заказчики лицензий на ПО';

-- -------------------------------------------------------------------------
-- 2) products — каталог программных продуктов (лицензий) компании
-- -------------------------------------------------------------------------
CREATE TABLE products (
    id            BIGSERIAL PRIMARY KEY,
    product_code  VARCHAR(30)  NOT NULL,
    product_name  VARCHAR(256) NOT NULL,
    document_type VARCHAR(100) NOT NULL, -- тип бланков, для заполнения которых предназначено ПО
    CONSTRAINT uq_products_code UNIQUE (product_code)
);

COMMENT ON TABLE products IS 'Каталог программных продуктов (лицензий на ПО для заполнения бланков)';

-- -------------------------------------------------------------------------
-- 3) license_editions — годовые редакции/версии каждого продукта
--    (ежегодно обновляются формы бланков и нормативные требования)
-- -------------------------------------------------------------------------
CREATE TABLE license_editions (
    id           BIGSERIAL PRIMARY KEY,
    product_id   BIGINT NOT NULL REFERENCES products(id) ON DELETE RESTRICT,
    edition_year INT    NOT NULL,
    CONSTRAINT uq_license_editions UNIQUE (product_id, edition_year)
);

COMMENT ON TABLE license_editions IS 'Годовые редакции продукта (версия ПО за конкретный год)';

-- -------------------------------------------------------------------------
-- 4) edition_prices — прайс редакции (1:1 к license_editions, вынесено
--    в отдельную таблицу, так как это атрибут именно редакции, а не
--    продукта в целом — цена меняется год от года)
-- -------------------------------------------------------------------------
CREATE TABLE edition_prices (
    id         SERIAL PRIMARY KEY,
    edition_id BIGINT NOT NULL REFERENCES license_editions(id) ON DELETE CASCADE,
    price      NUMERIC(10,2) NOT NULL CHECK (price >= 0),
    CONSTRAINT uq_edition_prices_edition UNIQUE (edition_id)
);

COMMENT ON TABLE edition_prices IS 'Стоимость лицензии конкретной годовой редакции продукта';

-- -------------------------------------------------------------------------
-- 5) sales — факты продажи лицензий (договоры/счета с заказчиками)
-- -------------------------------------------------------------------------
CREATE TABLE sales (
    id               BIGSERIAL PRIMARY KEY,
    contract_number  VARCHAR(50)  NOT NULL,
    client_id        BIGINT NOT NULL REFERENCES clients(id)  ON DELETE RESTRICT,
    product_id       BIGINT NOT NULL REFERENCES products(id) ON DELETE RESTRICT,
    edition_id       BIGINT NOT NULL REFERENCES license_editions(id) ON DELETE RESTRICT,
    status           VARCHAR(50)  NOT NULL DEFAULT 'Договор сформирован',
                     -- 'Договор сформирован' | 'Оплачен' | 'Ключ передан' | 'Закрыт'
    contract_date    DATE NOT NULL,
    payment_date     DATE,
    activation_date  DATE,
    valid_from       DATE,
    valid_until      DATE,
    quantity         INT NOT NULL DEFAULT 1 CHECK (quantity > 0),
    license_key      VARCHAR(100),
    delivery_method  VARCHAR(50), -- 'Почта России' | 'Самовывоз' | 'Транспортная компания'
    CONSTRAINT uq_sales_natural UNIQUE (contract_number, client_id, edition_id)
);

COMMENT ON TABLE sales IS 'Факты продажи лицензий на ПО (договоры/счета заказчиков)';

CREATE INDEX idx_sales_client   ON sales (client_id);
CREATE INDEX idx_sales_product  ON sales (product_id);
CREATE INDEX idx_sales_edition  ON sales (edition_id);
CREATE INDEX idx_sales_dates    ON sales (contract_date, valid_from, valid_until);

-- -------------------------------------------------------------------------
-- staging_sales — техническая таблица для пакетной загрузки данных из
-- CSV/Excel файлов перед распределением по нормализованным таблицам
-- -------------------------------------------------------------------------
CREATE TABLE staging_sales (
    org_name         VARCHAR(256),
    inn              VARCHAR(10),
    org_type         VARCHAR(50),
    address          VARCHAR(256),
    phone            VARCHAR(30),
    email            VARCHAR(100),
    product_code     VARCHAR(30),
    edition_year     INT,
    price            NUMERIC(10,2),
    contract_number  VARCHAR(50),
    status           VARCHAR(50),
    contract_date    DATE,
    payment_date     DATE,
    activation_date  DATE,
    valid_from       DATE,
    valid_until      DATE,
    quantity         INT,
    license_key      VARCHAR(100),
    delivery_method  VARCHAR(50)
);

COMMENT ON TABLE staging_sales IS 'Промежуточная таблица для импорта данных из файлов CSV/Excel';
