-- Datos de prueba para Qatu (PostgreSQL 17).
-- Ejecutar despues de las migraciones de Entity Framework Core.
-- Es repetible: usa UUID deterministas y no duplica el conjunto de prueba.

BEGIN;

-- 200 usuarios: 100 vendedores y 100 clientes. Las tablas QatuSalespersons y
-- Carts necesitan grupos de usuarios con roles distintos.
INSERT INTO "QatuUsers" (
    "Id", "FirebaseUid", "Username", "Name", "Email", "Role",
    "CreatedOn", "EditedOn", "Deleted"
)
SELECT
    md5('qatu-seed-user-' || series.number)::uuid,
    'qatu-seed-firebase-' || lpad(series.number::text, 3, '0'),
    CASE WHEN series.number <= 100
        THEN 'vendedor_seed_' || lpad(series.number::text, 3, '0')
        ELSE 'cliente_seed_' || lpad((series.number - 100)::text, 3, '0') END,
    CASE WHEN series.number <= 100
        THEN 'Vendedor de prueba ' || lpad(series.number::text, 3, '0')
        ELSE 'Cliente de prueba ' || lpad((series.number - 100)::text, 3, '0') END,
    CASE WHEN series.number <= 100
        THEN 'vendedor.seed.' || lpad(series.number::text, 3, '0') || '@example.com'
        ELSE 'cliente.seed.' || lpad((series.number - 100)::text, 3, '0') || '@example.com' END,
    CASE WHEN series.number <= 100 THEN 'Salesperson' ELSE 'Customer' END,
    now() - make_interval(days => 201 - series.number),
    NULL,
    false
FROM generate_series(1, 200) AS series(number)
ON CONFLICT DO NOTHING;

-- 100 solicitudes aceptadas. Cada una corresponde al usuario que se registra
-- como vendedor en el siguiente bloque.
INSERT INTO "QatuRequests" (
    "Id", "UserId", "SellerType", "Address", "CompanyName",
    "BusinessField", "Status", "CreatedOn", "EditedOn", "Deleted"
)
SELECT
    md5('qatu-seed-request-' || series.number)::uuid,
    md5('qatu-seed-user-' || series.number)::uuid,
    CASE WHEN series.number % 2 = 0 THEN 'Company' ELSE 'Individual' END,
    'Calle ' || (10 + series.number) || ' # ' || (series.number % 50 + 1)
        || '-' || lpad((series.number % 90 + 10)::text, 2, '0') || ', Bogota',
    CASE WHEN series.number % 2 = 0
        THEN 'Comercializadora Qatu ' || lpad(series.number::text, 3, '0') ELSE NULL END,
    CASE (series.number % 5)
        WHEN 0 THEN 'Alimentos' WHEN 1 THEN 'Artesanias'
        WHEN 2 THEN 'Hogar' WHEN 3 THEN 'Tecnologia'
        ELSE 'Ropa y accesorios' END,
    'Accepted',
    now() - make_interval(days => 151 - series.number),
    now() - make_interval(days => 150 - series.number),
    false
FROM generate_series(1, 100) AS series(number)
ON CONFLICT DO NOTHING;

-- 100 perfiles de vendedor, uno por usuario con rol Salesperson.
INSERT INTO "QatuSalespersons" (
    "Id", "UserId", "SellerType", "Address", "CompanyName",
    "BusinessField", "CreatedOn", "EditedOn", "Deleted"
)
SELECT
    md5('qatu-seed-salesperson-' || series.number)::uuid,
    md5('qatu-seed-user-' || series.number)::uuid,
    CASE WHEN series.number % 2 = 0 THEN 'Company' ELSE 'Individual' END,
    'Calle ' || (10 + series.number) || ' # ' || (series.number % 50 + 1)
        || '-' || lpad((series.number % 90 + 10)::text, 2, '0') || ', Bogota',
    CASE WHEN series.number % 2 = 0
        THEN 'Comercializadora Qatu ' || lpad(series.number::text, 3, '0') ELSE NULL END,
    CASE (series.number % 5)
        WHEN 0 THEN 'Alimentos' WHEN 1 THEN 'Artesanias'
        WHEN 2 THEN 'Hogar' WHEN 3 THEN 'Tecnologia'
        ELSE 'Ropa y accesorios' END,
    now() - make_interval(days => 150 - series.number),
    NULL,
    false
FROM generate_series(1, 100) AS series(number)
ON CONFLICT DO NOTHING;

-- 100 productos, uno por vendedor y 25 por cada categoria disponible en
-- ProductCategory: General, Technology, Home y Cloth. El margen se deriva del
-- markup para conservar la relacion: margen = markup / (100 + markup).
INSERT INTO "Products" (
    "Id", "ProductCode", "ProductName", "Category", "ImageUrl",
    "CostPrice", "MarkupPercentage", "ProfitMarginPercentage", "InStock",
    "CreatedOn", "EditedOn", "Deleted", "SalespersonId", "Description"
)
SELECT
    md5('qatu-seed-product-' || series.number)::uuid,
    'QATU-SEED-' || lpad(series.number::text, 3, '0'),
    CASE (series.number % 4)
        WHEN 1 THEN 'Producto general ' || lpad(series.number::text, 3, '0')
        WHEN 2 THEN 'Dispositivo tecnologico ' || lpad(series.number::text, 3, '0')
        WHEN 3 THEN 'Articulo para el hogar ' || lpad(series.number::text, 3, '0')
        ELSE 'Prenda de vestir ' || lpad(series.number::text, 3, '0')
    END,
    CASE (series.number % 4)
        WHEN 1 THEN 'General'
        WHEN 2 THEN 'Technology'
        WHEN 3 THEN 'Home'
        ELSE 'Cloth'
    END,
    'https://placehold.co/600x400?text=Producto+' || lpad(series.number::text, 3, '0'),
    (10 + series.number * 1.75)::numeric(12, 2),
    pricing.markup::numeric(5, 2),
    round((pricing.markup / (100 + pricing.markup)) * 100, 2)::numeric(5, 2),
    20 + (series.number % 81),
    now() - make_interval(days => 120 - series.number),
    NULL,
    false,
    md5('qatu-seed-salesperson-' || series.number)::uuid,
    CASE (series.number % 4)
        WHEN 1 THEN 'Articulo de uso general para el catalogo Qatu. Referencia '
        WHEN 2 THEN 'Dispositivo tecnologico para el catalogo Qatu. Referencia '
        WHEN 3 THEN 'Articulo util para el hogar en el catalogo Qatu. Referencia '
        ELSE 'Prenda de vestir disponible en el catalogo Qatu. Referencia '
    END || lpad(series.number::text, 3, '0') || '.'
FROM generate_series(1, 100) AS series(number)
CROSS JOIN LATERAL (
    SELECT (10 + (series.number % 5) * 5)::numeric AS markup
) AS pricing
-- Si se ejecuto una version anterior del seed, actualiza sus productos para
-- aplicar las categorias nuevas en lugar de conservarlos todos como General.
ON CONFLICT ("ProductCode") DO UPDATE SET
    "ProductName" = EXCLUDED."ProductName",
    "Category" = EXCLUDED."Category",
    "Description" = EXCLUDED."Description",
    "EditedOn" = now();

-- 100 carritos, uno para cada usuario cliente (usuarios 101 a 200).
INSERT INTO "Carts" (
    "Id", "OwnerId", "CreatedOn", "EditedOn", "Deleted"
)
SELECT
    md5('qatu-seed-cart-' || series.number)::uuid,
    md5('qatu-seed-user-' || (series.number + 100))::uuid,
    now() - make_interval(days => 101 - series.number),
    NULL,
    false
FROM generate_series(1, 100) AS series(number)
ON CONFLICT DO NOTHING;

-- 100 elementos de carrito. La cantidad nunca supera el inventario generado.
INSERT INTO "CartItems" ("Id", "CartId", "ProductId", "Quantity")
SELECT
    md5('qatu-seed-cart-item-' || series.number)::uuid,
    md5('qatu-seed-cart-' || series.number)::uuid,
    md5('qatu-seed-product-' || series.number)::uuid,
    1 + (series.number % 5)
FROM generate_series(1, 100) AS series(number)
ON CONFLICT DO NOTHING;

-- 100 ordenes, una por carrito. CartId es unico por la relacion uno a uno.
INSERT INTO "QatuOrders" (
    "Id", "CartId", "CreatedOn", "EditedOn", "Deleted"
)
SELECT
    md5('qatu-seed-order-' || series.number)::uuid,
    md5('qatu-seed-cart-' || series.number)::uuid,
    now() - make_interval(days => 100 - series.number),
    NULL,
    false
FROM generate_series(1, 100) AS series(number)
ON CONFLICT DO NOTHING;

-- 100 elementos de orden. UnitPrice conserva el precio historico de venta.
INSERT INTO "OrderItems" (
    "Id", "OrderId", "ProductId", "Quantity", "UnitPrice"
)
SELECT
    md5('qatu-seed-order-item-' || series.number)::uuid,
    md5('qatu-seed-order-' || series.number)::uuid,
    product."Id",
    1 + (series.number % 5),
    round(product."CostPrice" * (1 + product."MarkupPercentage" / 100), 2)
        ::numeric(12, 2)
FROM generate_series(1, 100) AS series(number)
JOIN "Products" AS product
    ON product."Id" = md5('qatu-seed-product-' || series.number)::uuid
ON CONFLICT DO NOTHING;

COMMIT;

-- Muestra el total actual de registros en cada tabla para verificar la carga.
SELECT 'QatuUsers' AS "Table", count(*) AS "Rows" FROM "QatuUsers"
UNION ALL SELECT 'QatuRequests', count(*) FROM "QatuRequests"
UNION ALL SELECT 'QatuSalespersons', count(*) FROM "QatuSalespersons"
UNION ALL SELECT 'Products', count(*) FROM "Products"
UNION ALL SELECT 'Carts', count(*) FROM "Carts"
UNION ALL SELECT 'CartItems', count(*) FROM "CartItems"
UNION ALL SELECT 'QatuOrders', count(*) FROM "QatuOrders"
UNION ALL SELECT 'OrderItems', count(*) FROM "OrderItems"
ORDER BY "Table";
