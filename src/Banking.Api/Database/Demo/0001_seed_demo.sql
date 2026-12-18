-- Fictional local demo data from Java 900131a. Enabled explicitly, after the schema.
INSERT INTO customers (name, email)
VALUES ('Lucía Méndez', 'lucia.mendez@example.com'),
       ('Carlos Pérez', 'carlos.perez@example.com')
ON CONFLICT (email) DO NOTHING;

INSERT INTO accounts (customer_id, account_type, balance)
SELECT c.id, d.account_type, d.balance
FROM (VALUES ('lucia.mendez@example.com', 'SAVINGS', 1500.00),
             ('lucia.mendez@example.com', 'CHECKING', 250.00),
             ('carlos.perez@example.com', 'SAVINGS', 500.00)) AS d (email, account_type, balance)
JOIN customers c ON c.email = d.email
WHERE NOT EXISTS (SELECT 1 FROM accounts a
                  WHERE a.customer_id = c.id AND a.account_type = d.account_type);

-- Public demo accounts only; never enable these on a shared or production database.
INSERT INTO app_users (username, password_hash, role, customer_id)
SELECT u.username, u.password_hash, u.role, c.id
FROM (VALUES ('cajero', '$2a$10$lZvS5y84YJtzwQkXL3jt7OuPNG5l3tecajC92x6hUmTrc3Yugr/sS', 'TELLER', NULL),
             ('lucia', '$2a$10$inV/CMAx6cK5Vw.gEebRGuwtMWiU8PLVSDC2TcMR0QRo/LOlVwWLK', 'CUSTOMER', 'lucia.mendez@example.com'),
             ('carlos', '$2a$10$JPhE9uxcPac3LdQHXI/Ade2.YjEfMtSRKhbXBWsksJcXntoMeYuTu', 'CUSTOMER', 'carlos.perez@example.com'))
     AS u (username, password_hash, role, email)
LEFT JOIN customers c ON c.email = u.email
ON CONFLICT (username) DO NOTHING;
