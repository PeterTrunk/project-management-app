-- A tesztfelhasznalok szetosztasa a tesztprojektek kozott (a k6/seed.js UTAN futtatando).
--
-- Az i. felhasznalo (0-tol szamolva, e-mail szerint rendezve) az (i mod P). projektbe kerul.
-- A seed.js ugyanezt a szabalyt koveti: a p. projekt tulajdonosa a p. felhasznalo, tehat
-- a tulajdonos mar tag (Owner), az ON CONFLICT ezt nem irja felul.
--
-- Miert szamit: egy feladatmozgatas valos ideju esemenye a projekt minden nyitott
-- kapcsolatahoz kimegy. 40 felhasznalo 8 projektben = projektenkent 5 cimzett.

WITH p AS (
    SELECT "Id",
           row_number() OVER (ORDER BY "ProjKey") - 1 AS idx,
           count(*) OVER () AS n
    FROM "Projects"
    WHERE "ProjKey" LIKE 'LT%'
),
u AS (
    SELECT "Id",
           row_number() OVER (ORDER BY "Email") - 1 AS idx
    FROM "Users"
    WHERE "Email" LIKE 'lt%@loadtest.local'
)
INSERT INTO "ProjectMembers" ("ProjectId", "UserId", "JoinedAt", "ProjectRole")
SELECT p."Id", u."Id", now(), 'Member'
FROM u
JOIN p ON u.idx % p.n = p.idx
ON CONFLICT ("ProjectId", "UserId") DO NOTHING;

SELECT p."ProjKey", count(*) AS members
FROM "ProjectMembers" m
JOIN "Projects" p ON p."Id" = m."ProjectId"
WHERE p."ProjKey" LIKE 'LT%'
GROUP BY p."ProjKey"
ORDER BY p."ProjKey";
