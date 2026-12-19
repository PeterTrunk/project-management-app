-- Tesztfelhasznalok a terheleses teszthez: lt001@loadtest.local ... lt040@loadtest.local
--
-- Miert SQL-bol, es nem a regisztracios vegpontrol: a regisztracio IP-nkent orankent 5
-- kerest enged, es minden regisztracio megerosito levelet kuldene.
--
-- A jelszo mindegyiknel: LoadTest-2026!  (TESZTERTEK, NEM TITOK)
-- A hash a projekt sajat BCrypt csomagjaval keszult, 12-es koltseggel - ugyanazzal,
-- amit az AuthService hasznal, tehat a bejelentkezes ugyanannyi CPU-t kolt, mint elesben.

INSERT INTO "Users" (
    "Id", "Email", "DisplayName", "PasswordHash",
    "IsActive", "IsEmailVerified", "IsTotpEnabled",
    "CreatedAt", "UpdatedAt")
SELECT
    gen_random_uuid(),
    format('lt%s@loadtest.local', lpad(i::text, 3, '0')),
    format('Terheleses felhasznalo %s', i),
    '$2a$12$TUC.CZvsG7owC/CN9VjqXel9bFIPvM0Gx4qz43NFjSEX2qb6BLTWG',
    true, true, false,
    now(), now()
FROM generate_series(1, 40) AS i
ON CONFLICT ("Email") DO NOTHING;

SELECT count(*) AS loadtest_users FROM "Users" WHERE "Email" LIKE 'lt%@loadtest.local';
