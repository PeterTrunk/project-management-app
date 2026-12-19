# Terheléses teszt

A rendszer kapacitásának mérése egy, a VPS méretére korlátozott tesztkörnyezeten. **Nem az éles
szerveren fut**: ott valódi felhasználók vannak, a telepítő platform ugyanazon a gépen él, és a
tesztadatok beszennyeznék az adatbázist.

## A felállás

| Gép | Szerep | Kapcsolat |
|---|---|---|
| Laptop (Windows 11, 6 mag / 12 szál, 16 GB) | a tesztelt rendszer: Traefik, 2 API-példány, PostgreSQL, Redis, SeaweedFS | WiFi (5 GHz) |
| Asztali gép | a terhelés küldője (k6) | kábel, gigabites |

A laptop Docker-gépe a **VPS méretére van korlátozva** (2 mag, 3 GB). A VPS 4 GB-jából kb.
1 GB-ot a telepítő platform (Dokploy) visz el, amely itt nem fut, ezért kevesebb a memória a
VPS teljes méreténél.

**Amit a mérés ad:** a töréspontot (melyik terhelésnél ugrik meg a válaszidő vagy jelennek meg
hibák) és azt, hogy ott melyik erőforrás telik be. **Amit nem ad:** a VPS pontos számait, mert a
laptop processzora más. Ezt a kalibráció számszerűsíti (lent).

## 1. A laptop előkészítése (egyszer)

**Erőforráskorlát.** A `%UserProfile%\.wslconfig` fájlba (ha van már ilyen fájl, a régit mentsd el):

```ini
[wsl2]
processors=2
memory=3GB
swap=2GB
```

Utána PowerShellben `wsl --shutdown`, majd a Docker Desktop újraindítása. Ellenőrzés:
`docker info --format "{{.NCPU}} CPU, {{.MemTotal}} bájt"` → 2 CPU, kb. 3 GB.

**Hálózat.**
- A laptop a fő WiFi-hálózaton legyen (ne vendéghálózaton), 5 GHz-en, töltőn, „Legjobb
  teljesítmény" energiasémával.
- A hálózat profilja legyen **Magánhálózat** (Gépház → Hálózat és internet → WiFi → a hálózat).
- A tűzfalon a 8088-as port engedélyezése (rendszergazdai PowerShell):
  `New-NetFirewallRule -DisplayName "PMA loadtest 8088" -Direction Inbound -Protocol TCP -LocalPort 8088 -Action Allow -Profile Private`
- A laptop címe: `ipconfig` → a WiFi-adapter IPv4-címe (a továbbiakban `<laptop-ip>`).

## 2. Az asztali gép előkészítése (egyszer)

A k6 telepítése rögzített verzióval. A 30 napos szabály itt is érvényes: a v1.8.3
2026-11-13-án jelent meg (https://github.com/grafana/k6/releases/tag/v1.8.3).

```powershell
winget install --id GrafanaLabs.k6 --version 1.8.3 --exact
k6 version          # új terminálban: k6 v1.8.3
```

A repó gyökerében az eredmények mappája (a k6 nem hozza létre):

```powershell
New-Item -ItemType Directory -Force loadtest\results | Out-Null
```

## 3. Kalibráció (egyszer, mindkét gépen)

```sh
sh loadtest/tools/calibrate.sh
```

A VPS-en is (a fájlt átmásolva), csendes időszakban. A kimenet három `real` idő. A laptop és a VPS
átlagának aránya adja, mennyivel gyorsabb a laptop egy magon. A VPS-en a `lscpu` és a
`vmstat 1 10` kimenetét is érdemes felírni (a `st` oszlop a hipervizor által elvett idő).

## 4. Egy mérés lépései

A parancsok a repó gyökeréből futnak. A **laptopon**:

```powershell
# a) a környezet indítása tiszta állapotból
docker compose -f loadtest/docker-compose.loadtest.yml down -v
docker compose -f loadtest/docker-compose.loadtest.yml up -d --build
docker compose -f loadtest/docker-compose.loadtest.yml ps     # a két pm-api "healthy" legyen

# b) a tesztfelhasználók
Get-Content loadtest\sql\01-users.sql | docker exec -i lt-postgres psql -U loadtest -d loadtest
```

Az **asztali gépen** előbb egy elérhetőségi próba, majd az adatok:

```powershell
curl.exe http://<laptop-ip>:8088/health          # "OK"
k6 run -e BASE_URL=http://<laptop-ip>:8088 loadtest/k6/seed.js
```

Újra a **laptopon**:

```powershell
# c) a felhasználók szétosztása a projektek között
Get-Content loadtest\sql\02-members.sql | docker exec -i lt-postgres psql -U loadtest -d loadtest

# d) a kérésszám-korlátozó számlálóinak ürítése (lásd lent, miért)
docker exec lt-redis redis-cli -a loadtest-redis-pass FLUSHALL

# e) a mintavételezés indítása egy külön ablakban (Ctrl+C a végén)
powershell -ExecutionPolicy Bypass -File loadtest\tools\stats.ps1
```

Az **asztali gépen** a mérés:

```powershell
# f) alapvonal: a WiFi + proxy + webszerver plafonja (kb. 4 perc)
k6 run -e BASE_URL=http://<laptop-ip>:8088 --summary-export loadtest/results/baseline.json loadtest/k6/baseline.js

# g) a lépcsős terhelés (alapértelmezés: 25-50-100-150-200 virtuális felhasználó, lépcsőnként 5 perc)
k6 run -e BASE_URL=http://<laptop-ip>:8088 --summary-export loadtest/results/load.json --out csv=loadtest/results/load.csv loadtest/k6/load.js
```

A mérés alatt a laptopon más ne fusson, és **a Docker Desktop ablaka is legyen bezárva**: 
a motor nélküle is fut, a felülete viszont CPU-t visz el a Docker-gép magjaitól. 
A kalibráció ezt kimutatta: az ablak bezárása után kb. 11%-kal gyorsabb lett ugyanaz a számítás. 
Mérés előtt és után is érdemes kalibrálni, hogy a laptop állapota rögzítve legyen.

## Amit érdemes tudni

- **A bejelentkezés korlátja.** A backend a bejelentkezést IP-nként 15 percenként 50-re korlátozza.
  A k6 minden kérése az **asztali gép címéről** érkezik (a backend a Traefik által továbbított
  klienscímet látja, lásd OPERATIONS.md 9.). A seed 8, a terheléses szkript 40 bejelentkezést
  használ, ezért a d) lépés üríti a számlálókat. Két mérés között ezt meg kell ismételni.
- **A 409 nem hiba.** Ha két virtuális felhasználó ugyanazt a feladatot mozgatja, a második
  ütközést kap. Ez a konkurencia-védelem helyes működése; a `move_conflicts` számláló mutatja.
- **A bejelentkezés CPU-igényes.** Egy BCrypt-ellenőrzés (12-es költség) egy asztali magon kb.
  216 ms. Két magon ez másodpercenként legfeljebb 5–9 bejelentkezést enged, ezért a
  forgatókönyv a mérés **előtt** jelentkezik be, és a lépcsők alatt nem.
- **Friss adatok.** A seed minden feladatot most hoz létre, tehát a kimutatások (például a
  kumulatív folyamatábra) kevés történeti adaton futnak. Hónapnyi előzményt az API-n keresztül
  nem lehet visszadátumozni; ez a mérés korlátja.

## Egypéldányos összehasonlítás

Ugyanaz a mérés egyetlen API-példánnyal: azt mutatja meg, hogy a második példány a 2 magon
teljesítményt ad-e, vagy csak rendelkezésre állást. Az a) lépésben a második fájl is kell:

```powershell
docker compose -f loadtest/docker-compose.loadtest.yml -f loadtest/docker-compose.loadtest.single.yml up -d --build
```

A többi lépés ugyanaz, a d) kivételével. Egy példánynál a Redis el sem indul: a kérésszám-korlát
a folyamat memóriájában számol, és a SignalR sem használ backplane-t. A bejelentkezési korlát
számlálóját ezért az API újraindítása nullázza, nem a `FLUSHALL`.

Egy mérés után a takarítás mindkét változatnál ugyanaz, és a másik változat konténereit is
eltávolítja:

```powershell
docker compose -f loadtest/docker-compose.loadtest.yml down -v --remove-orphans
```

## Kiértékelés

Lépcsőnként (a `load.csv` időbélyegei szerint) érdemes összevetni:
- a k6-ból: p95 válaszidő végpontonként (a `name` címke szerint), hibaarány, kérés/mp;
- a `stats.csv`-ből: a két `pm-api`, a `lt-postgres` és a `lt-traefik` CPU-ja és memóriája, és a
  PostgreSQL kapcsolatszáma (a 11.4. szerint példányonként legfeljebb 40).

A töréspont az a lépcső, ahol a p95 vagy a hibaarány megugrik. Ott az az erőforrás a szűk
keresztmetszet, amelyik a plafonján van: a CPU (közel 200% a két magon), a kapcsolatkészlet (40
példányonként), vagy egyik sem, és akkor a várakozás az adatbázison belül van.

## Takarítás

```powershell
docker compose -f loadtest/docker-compose.loadtest.yml down -v
```

Utána a `.wslconfig` visszaállítása és `wsl --shutdown`, hogy a Docker újra a teljes gépet
használhassa.
