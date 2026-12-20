import { describe, it, expect } from 'vitest';
import type { ColumnResponse } from '../api/columnApi';
import { buildColumnOrderAfterInsert } from './columnOrder';

const column = (id: string, position: number, boardId = 'b1'): ColumnResponse => ({
    id,
    boardId,
    name: `Oszlop ${id}`,
    mapsToStatus: 'todo',
    wipLimit: null,
    position,
    rowVersion: 1
});

const ids = (columns: ColumnResponse[]) => columns.map(c => c.id);

describe('buildColumnOrderAfterInsert', () => {
    const existing = [column('backlog', 0), column('a', 1), column('b', 2), column('c', 3)];
    const created = column('new', 4);

    it('a választott oszlop után szúr be', () => {
        expect(ids(buildColumnOrderAfterInsert(existing, created, 'a'))).toEqual(['a', 'new', 'b', 'c']);
    });

    it('üres választásnál a legelső lesz', () => {
        expect(ids(buildColumnOrderAfterInsert(existing, created, ''))).toEqual(['new', 'a', 'b', 'c']);
    });

    it('az utolsó után választva a végére kerül', () => {
        expect(ids(buildColumnOrderAfterInsert(existing, created, 'c'))).toEqual(['a', 'b', 'c', 'new']);
    });

    /**
     * A hiba, amiért a függvény létezik: a `ColumnCreated` esemény a POST válasza előtt
     * megérkezik, tehát az új oszlop már a listában van. Kétszer nem kerülhet a sorrendbe.
     */
    it('a tárolóba már bekerült új oszlopot nem duplázza', () => {
        const result = buildColumnOrderAfterInsert([...existing, created], created, 'a');

        expect(ids(result)).toEqual(['a', 'new', 'b', 'c']);
    });

    it('a backlog oszlop nem része a sorrendnek', () => {
        expect(ids(buildColumnOrderAfterInsert(existing, created, ''))).not.toContain('backlog');
    });

    it('a tároló sorrendjétől függetlenül pozíció szerint dolgozik', () => {
        const shuffled = [column('c', 3), column('a', 1), column('b', 2)];

        expect(ids(buildColumnOrderAfterInsert(shuffled, created, 'b'))).toEqual(['a', 'b', 'new', 'c']);
    });

    //Egy másik board oszlopa a szerveren "nem található" lenne ezen a boardon
    it('csak az új oszlop boardjának oszlopait veszi', () => {
        const mixed = [...existing, column('other', 1, 'b2')];

        expect(ids(buildColumnOrderAfterInsert(mixed, created, 'a'))).not.toContain('other');
    });

    it('ha a választott oszlop közben eltűnt, a végére kerül', () => {
        expect(ids(buildColumnOrderAfterInsert(existing, created, 'deleted'))).toEqual(['a', 'b', 'c', 'new']);
    });
});
