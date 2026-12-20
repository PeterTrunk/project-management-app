import type { ColumnResponse } from '../api/columnApi';

/**
 * Az új oszlop beszúrása a választott oszlop után: a szervernek küldendő teljes sorrend.
 *
 * Miért külön függvény. A létrehozás KÉT kérés (létrehozás, majd átrendezés), és a kettő
 * között a tároló is változik: a szerver a létrehozáskor `ColumnCreated` eseményt küld, ami
 * sokszor a POST válasza ELŐTT ér ide - vagyis az új oszlop a tároló listájában már benne van.
 * Ha ilyenkor még egyszer beszúrjuk, ugyanaz az azonosító kétszer kerül a sorrendbe, és a
 * szerver ("Egy vagy több oszlop nem található!") elutasítja; az oszlop pedig a létrehozás
 * ideiglenes helyén, a sor végén marad.
 *
 * Ezért a listából előbb kivesszük az új oszlopot (bárhogy is került oda), és csak a board
 * saját oszlopait vesszük figyelembe. A backlog oszlop (0. pozíció) nem része a sorrendnek,
 * azt a szerver nem engedi mozgatni.
 *
 * @param afterColumnId Üres sztring: az új oszlop a legelső lesz.
 */
export function buildColumnOrderAfterInsert(
    columns: ColumnResponse[],
    newColumn: ColumnResponse,
    afterColumnId: string
): ColumnResponse[] {
    const ordered = columns
        .filter(c => c.id !== newColumn.id && c.boardId === newColumn.boardId && c.position > 0)
        .sort((a, b) => a.position - b.position);

    //Ha a választott oszlop közben eltűnt (más törölte), a sor végére kerül - ahova a
    //létrehozás is tette. Ez a legkisebb meglepetés.
    const afterIndex = afterColumnId === ''
        ? -1
        : ordered.findIndex(c => c.id === afterColumnId);
    const insertAt = afterColumnId !== '' && afterIndex === -1 ? ordered.length : afterIndex + 1;

    ordered.splice(insertAt, 0, newColumn);
    return ordered;
}
