#!/bin/sh
# Egymagos CPU-kalibracio: ugyanaz a rovid szamitas a VPS-en es a laptopon.
#
# A ket gep processzora mas, ezert a laptopon mert ido nem viheto at egy az egyben a
# VPS-re. Ez a meres megadja az aranyt: ha a laptop peldaul 1,6-szor gyorsabb egy magon,
# a CPU-kotott eredmenyek (pl. a bejelentkezes BCrypt-ellenorzese) ennyivel optimistabbak.
#
# A redis:8-alpine image mindket gepen megvan (vagy a laptopon a tesztkornyezet huzza le),
# tehat a kalibracio nem tolt le uj image-et. A futas nehany masodperc, egy magon - az eles
# alkalmazast nem terheli erdemben, de erdemes csendes idoszakban futtatni.
#
# VPS-en:     sh calibrate.sh
# Laptopon:   Git Bash-bol ugyanigy, vagy PowerShellben a lenti docker parancs egy sorban.

for i in 1 2 3; do
  docker run --rm --cpus=1 redis:8-alpine sh -c \
    'time sh -c "i=0; while [ \$i -lt 3000000 ]; do i=\$((i+1)); done"' 2>&1 | grep real
done

# A VPS-en ezen felul:
#   lscpu | grep -E "Model name|MHz|^CPU\(s\)"
#   vmstat 1 10        # az "st" oszlop: a hipervizor altal elvett ido (steal). Ha tartosan
#                      # 5% folott van, a VPS magja kozos, es a mert ido ingadozik.
