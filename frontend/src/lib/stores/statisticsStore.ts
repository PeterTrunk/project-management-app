import { writable, get } from 'svelte/store';
import type { SprintResponse } from '../api/sprintApi';
import type {
    TaskStatusDistribution, BurndownDataPoint, WorkloadDataPoint,
    VelocityDataPoint, CumulativeFlowDataPoint, CycleTimeDataPoint
} from '../api/statisticsApi';

/**
 * A statisztika nézet utolsó állapota: szűrők, adatok, és hogy mikor kértük le.
 *
 * Miért kell. A nézet komponense a nézetváltáskor megszűnik, és korábban minden visszatéréskor
 * újra lekérte mind a hat kimutatást. A statisztika nem élő adat (nem jön rá esemény), tehát a
 * friss lekérés sem friss sokáig - helyette a nézet megmondja, MILYEN régi, amit mutat, és a
 * felhasználó dönt a frissítésről.
 *
 * A pillanatkép projekthez kötött: másik projekt megnyitásakor nem illeszkedik, és a nézet
 * újratölt. Kijelentkezéskor törölni kell, mert a felület oldalbetöltés nélkül vált felhasználót.
 */
export interface StatisticsFilters {
    selectedSprintId: string;
    burndownMode: 'burndown' | 'burnup';
    dateFrom: string;
    dateTo: string;
    selectedBoardId: string;
    cycleDateFrom: string;
    cycleDateTo: string;
}

export interface StatisticsData {
    allSprints: SprintResponse[];
    taskStatusData: TaskStatusDistribution[];
    burndownData: BurndownDataPoint[];
    workloadData: WorkloadDataPoint[];
    velocityData: VelocityDataPoint[];
    cumulativeFlowData: CumulativeFlowDataPoint[];
    cycleTimeData: CycleTimeDataPoint[];
}

export interface StatisticsSnapshot {
    projectId: string;
    filters: StatisticsFilters;
    data: StatisticsData;

    /** Az utolsó HIBÁTLAN teljes lekérés kezdete (ms), vagy null, ha még nem volt ilyen. */
    fetchedAt: number | null;

    /** Az utolsó teljes lekérés KÍSÉRLETE (ms) - a frissítés gomb időkorlátja ebből számol. */
    lastRefreshAt: number | null;
}

export const statisticsStore = writable<StatisticsSnapshot | null>(null);

/** A projekt pillanatképe, ha van. Másik projekté nem adható vissza. */
export function getStatisticsSnapshot(projectId: string): StatisticsSnapshot | null {
    const snapshot = get(statisticsStore);
    return snapshot !== null && snapshot.projectId === projectId ? snapshot : null;
}

export function saveStatisticsSnapshot(snapshot: StatisticsSnapshot) {
    statisticsStore.set(snapshot);
}

export function clearStatistics() {
    statisticsStore.set(null);
}
