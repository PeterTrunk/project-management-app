<script lang="ts">
    import { onMount, onDestroy } from 'svelte';
    import type { SprintResponse } from '../api/sprintApi';
    import {
        getTaskStatusDistributionAsync,
        getBurndownAsync,
        getWorkloadAsync,
        getVelocityAsync,
        getCumulativeFlowAsync,
        getCycleTimeAsync,
        type TaskStatusDistribution,
        type BurndownDataPoint,
        type WorkloadDataPoint,
        type VelocityDataPoint,
        type CumulativeFlowDataPoint,
        type CycleTimeDataPoint
    } from '../api/statisticsApi';
    import { getSprintsAsync } from '../api/sprintApi';

    import TaskStatusPieChart from './TaskStatusPieChart.svelte';
    import SprintBurndownChart from './SprintBurndownChart.svelte';
    import TeamWorkloadChart from './TeamWorkloadChart.svelte';
    import VelocityChart from './VelocityChart.svelte';
    import CumulativeFlowChart from './CumulativeFlowChart.svelte';
    import CycleTimeChart from './CycleTimeChart.svelte';
    import type { BoardResponse } from '../api/boardApi';
    import { boardStore } from '../stores/boardStore';
    import { getStatisticsSnapshot, saveStatisticsSnapshot } from '../stores/statisticsStore';

    import { notify } from '../stores/notificationStore';
    import { toLocalDateKey, formatDataAge } from '../utils/dates';

    import { RefreshCw } from 'lucide-svelte';

    export let projectId: string;

    // Szűrők
    let selectedSprintId: string = '';
    let burndownMode: 'burndown' | 'burnup' = 'burndown';
    //A felhasznalo szerinti napok, nem az UTC szerintiek
    let dateFrom: string = toLocalDateKey(new Date(Date.now() - 30 * 24 * 60 * 60 * 1000));
    let dateTo: string = toLocalDateKey();

    // Adatok
    let taskStatusData: TaskStatusDistribution[] = [];
    let burndownData: BurndownDataPoint[] = [];
    let workloadData: WorkloadDataPoint[] = [];
    let velocityData: VelocityDataPoint[] = [];
    let cumulativeFlowData: CumulativeFlowDataPoint[] = [];
    let cycleTimeData: CycleTimeDataPoint[] = [];

    //Az átfutási időnek SAJÁT időszaka van, és hosszabb az alapértelmezett harminc napnál:
    //egy feladat átfutása napokban-hetekben mérhető, tehát egy rövid ablakban néhány pont
    //maradna, amiből középértéket képezni félrevezető lenne.
    let cycleDateFrom: string = toLocalDateKey(new Date(Date.now() - 90 * 24 * 60 * 60 * 1000));
    let cycleDateTo: string = toLocalDateKey();

    // Loading states
    let loadingStatus = false;
    let loadingBurndown = false;
    let loadingWorkload = false;
    let loadingVelocity = false;
    let loadingCFD = false;
    let loadingCycleTime = false;
    let isRefreshing = false;
    let selectedBoardId: string ='';

    let allSprints: SprintResponse[] = [];

    let boards: BoardResponse[] = [];
    onDestroy(boardStore.subscribe(state => {
        boards = state.boards;
    }));

    //Az adat kora és a frissítés időkorlátja. A statisztika nem élő adat (nem jön rá esemény),
    //ezért nem kérjük le minden visszatéréskor: a nézet megmondja, milyen régi, amit mutat.
    //A korlát nem védelem, csak a gomb ne legyen kattintgatható - a valódi korlát a szerveroldali rate limit.
    const REFRESH_COOLDOWN_MS = 60_000;
    let fetchedAt: number | null = null;
    let lastRefreshAt: number | null = null;
    let now = Date.now();
    let clock: ReturnType<typeof setInterval> | undefined;

    $: cooldownLeftSeconds = lastRefreshAt === null
        ? 0
        : Math.max(0, Math.ceil((lastRefreshAt + REFRESH_COOLDOWN_MS - now) / 1000));
    $: canRefresh = !isRefreshing && cooldownLeftSeconds === 0;
    $: dataAgeText = fetchedAt === null ? null : formatDataAge(fetchedAt, now);

    /**
     * A nézet állapotának mentése a tárolóba, hogy a visszatérés ne kérje újra.
     *
     * Nem reaktív mentés: a megszűnt komponensben a reaktív utasítások már nem futnak, a
     * nézetváltás közben folyó lekérés eredménye viszont így is a tárolóba kerül. Egy régi
     * példány késve befutó lekérése nem írhatja felül egy újabb példány frissebb pillanatképét.
     */
    function persist() {
        const current = getStatisticsSnapshot(projectId);
        if (current !== null && (current.lastRefreshAt ?? 0) > (lastRefreshAt ?? 0)) return;

        saveStatisticsSnapshot({
            projectId,
            fetchedAt,
            lastRefreshAt,
            filters: {
                selectedSprintId, burndownMode, dateFrom, dateTo,
                selectedBoardId, cycleDateFrom, cycleDateTo
            },
            data: {
                allSprints, taskStatusData, burndownData, workloadData,
                velocityData, cumulativeFlowData, cycleTimeData
            }
        });
    }

    function restore(): boolean {
        const snapshot = getStatisticsSnapshot(projectId);

        //Hibátlan lekérés nélkül nincs mit visszaállítani: az üres grafikonok "Nincs adat"-ot
        //mondanának, holott csak a lekérés nem sikerült
        if (snapshot === null || snapshot.fetchedAt === null) return false;

        ({ selectedSprintId, burndownMode, dateFrom, dateTo,
           selectedBoardId, cycleDateFrom, cycleDateTo } = snapshot.filters);
        ({ allSprints, taskStatusData, burndownData, workloadData,
           velocityData, cumulativeFlowData, cycleTimeData } = snapshot.data);
        fetchedAt = snapshot.fetchedAt;
        lastRefreshAt = snapshot.lastRefreshAt;
        return true;
    }

    onMount(() => {
        clock = setInterval(() => now = Date.now(), 1000);

        //Első megnyitáskor tölt, amugy a tárolóból
        if (!restore()) refresh();
    });

    onDestroy(() => {
        clearInterval(clock);
        persist();
    });

    async function refresh() {
        if (isRefreshing) return;

        const startedAt = Date.now();
        isRefreshing = true;
        lastRefreshAt = startedAt;

        try {
            const results = await Promise.all([
                loadSprints(),
                loadTaskStatus(),
                loadBurndown(),
                loadWorkload(),
                loadVelocity(),
                loadCumulativeFlow(),
                loadCycleTime()
            ]);

            if (results.every(ok => ok)) fetchedAt = startedAt;
        } finally {
            isRefreshing = false;
            persist();
        }
    }

    //Completed sprintek is kellenek a szűrőhöz, (scope = null-ként kérjük)
    async function loadSprints(): Promise<boolean> {
        try {
            allSprints = await getSprintsAsync(projectId);
            return true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a sprintek lekérésekor!');
            return false;
        }
    }

    async function loadTaskStatus(): Promise<boolean> {
        loadingStatus = true;
        try {
            taskStatusData = await getTaskStatusDistributionAsync(
                projectId,
                selectedSprintId || undefined
            );
            return true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a task státusz adatok lekérésekor!');
            return false;
        } finally {
            loadingStatus = false;
        }
    }

    async function loadBurndown(): Promise<boolean> {
        if (!selectedSprintId) return true;
        loadingBurndown = true;
        try {
            burndownData = await getBurndownAsync(projectId, selectedSprintId);
            return true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a burndown lekérésekor!');
            return false;
        } finally {
            loadingBurndown = false;
        }
    }

    async function loadWorkload(): Promise<boolean> {
        loadingWorkload = true;
        try {
            workloadData = await getWorkloadAsync(
                projectId,
                selectedSprintId || undefined
            );
            return true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a workload lekérésekor!');
            return false;
        } finally {
            loadingWorkload = false;
        }
    }

    async function loadVelocity(): Promise<boolean> {
        loadingVelocity = true;
        try {
            velocityData = await getVelocityAsync(projectId);
            return true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a velocity lekérésekor!');
            return false;
        } finally {
            loadingVelocity = false;
        }
    }

    async function loadCycleTime(): Promise<boolean> {
        loadingCycleTime = true;
        try {
            cycleTimeData = await getCycleTimeAsync(projectId, cycleDateFrom, cycleDateTo);
            return true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba az átfutási idő lekérésekor!');
            return false;
        } finally {
            loadingCycleTime = false;
        }
    }

    async function loadCumulativeFlow(): Promise<boolean> {
        loadingCFD = true;
        try {
            cumulativeFlowData = await getCumulativeFlowAsync(
                projectId, dateFrom, dateTo, selectedBoardId
            );
            return true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a CFD lekérésekor!');
            return false;
        } finally {
            loadingCFD = false;
        }
    }

    //A szűrők változása csak az érintett grafikonokat kéri újra, és nem számít a frissítés
    //időkorlátjába: ez nem frissítés, hanem másik kérdés.
    async function handleSprintChange() {
        await Promise.all([
            loadTaskStatus(),
            loadBurndown(),
            loadWorkload()
        ]);
        persist();
    }

    async function handleDateChange() {
        await loadCumulativeFlow();
        persist();
    }

    async function handleCycleDateChange() {
        await loadCycleTime();
        persist();
    }
</script>

<div class="statistics-container">
    <!-- Toolbar -->
    <div class="statistics-toolbar">
        <h2>Statisztikák</h2>
        <div class="filters">
            <div class="filter-group">
                <label for="sprintFilter">Sprint:</label>
                <select
                    id="sprintFilter"
                    bind:value={selectedSprintId}
                    on:change={handleSprintChange}>
                    <option value="">Összes sprint</option>
                    {#each allSprints as sprint}
                        <option value={sprint.id}>{sprint.name}</option>
                    {/each}
                </select>
            </div>

            <!-- Az adat kora és a kézi frissítés. A kor a tárolóból visszaállított nézetnél a
                 legfontosabb: amit a felhasználó lát, nem feltétlenül a mostani állapot. -->
            <div class="refresh-group">
                {#if dataAgeText !== null && fetchedAt !== null}
                    <span class="data-age" title={new Date(fetchedAt).toLocaleString('hu-HU')}>
                        Adatok: {dataAgeText}
                    </span>
                {/if}
                <button
                    class="refresh-btn"
                    on:click={refresh}
                    disabled={!canRefresh}
                    title={cooldownLeftSeconds > 0
                        ? `Újra ${cooldownLeftSeconds} másodperc múlva frissíthető`
                        : 'Minden kimutatás újratöltése a szerverről'}>
                    <RefreshCw size={14} class={isRefreshing ? 'spinning' : ''} />
                    {#if isRefreshing}
                        Frissítés…
                    {:else if cooldownLeftSeconds > 0}
                        Frissítés ({cooldownLeftSeconds} mp)
                    {:else}
                        Frissítés
                    {/if}
                </button>
            </div>
        </div>
    </div>

    <div class="statistics-content">
        <!-- Első sor: Task státusz + Workload -->
        <div class="charts-row">
            <div class="chart-card scroll-x">
                {#if loadingStatus}
                    <div class="loading">Betöltés...</div>
                {:else if taskStatusData.length === 0}
                    <div class="empty">Nincs adat</div>
                {:else}
                    <TaskStatusPieChart data={taskStatusData} />
                {/if}
            </div>

            <div class="chart-card scroll-x">
                {#if loadingWorkload}
                    <div class="loading">Betöltés...</div>
                {:else if selectedSprintId && allSprints.find(s => s.id === selectedSprintId)?.state === 'Completed'}
                    <div class="empty">A Sprint befejezett, így nincs megjeleníthető adat.</div>
                {:else if workloadData.length === 0}
                    <div class="empty">Nincs hozzárendelt task</div>
                {:else}
                    <TeamWorkloadChart data={workloadData} />
                {/if}
            </div>
        </div>

        <!-- Második sor: Burndown/Burnup -->
        <div class="chart-card full-width">
            <div class="chart-header">
                <div class="mode-toggle">
                    <button
                        class:active={burndownMode === 'burndown'}
                        on:click={() => burndownMode = 'burndown'}>
                        Burndown
                    </button>
                    <button
                        class:active={burndownMode === 'burnup'}
                        on:click={() => burndownMode = 'burnup'}>
                        Burnup
                    </button>
                </div>
            </div>
            <div class="chart-scroll scroll-x">
                {#if !selectedSprintId}
                    <div class="empty">Válassz egy sprintet a burndown/burnup megjelenítéséhez!</div>
                {:else if loadingBurndown}
                    <div class="loading">Betöltés...</div>
                {:else if burndownData.length === 0}
                    <div class="empty">Nincs adat</div>
                {:else}
                    <SprintBurndownChart data={burndownData} mode={burndownMode} />
                {/if}
            </div>
        </div>

        <!-- Harmadik sor: Velocity -->
         <div class="chart-card full-width">
            <div class="chart-scroll scroll-x">
                {#if loadingVelocity}
                <div class="loading">Betöltés...</div>
            {:else if velocityData.length === 0}
                <div class="empty">Nincs befejezett sprint</div>
            {:else}
                <VelocityChart data={velocityData} />
            {/if}
            </div>
         </div>

        <!-- Negyedik sor: CFD -->
        <div class="chart-card full-width">
            <div class="chart-header">
                <div class="date-filters">
                    <label for="dateFrom">Tól:</label>
                    <input
                        id="dateFrom"
                        type="date"
                        bind:value={dateFrom}
                        on:change={handleDateChange}
                    />
                    <label for="dateTo">Ig:</label>
                    <input
                        id="dateTo"
                        type="date"
                        bind:value={dateTo}
                        on:change={handleDateChange}
                    />
                    <select bind:value={selectedBoardId} on:change={handleDateChange}>
                        <option value="">Összes board</option>
                        {#each boards as board}
                            <option value={board.id}>{board.name}</option>
                        {/each}
                    </select>
                </div>
            </div>
            <div class="chart-scroll scroll-x">
                {#if loadingCFD}
                    <div class="loading">Betöltés...</div>
                {:else if cumulativeFlowData.length === 0}
                    <div class="empty">Nincs adat a megadott intervallumra</div>
                {:else}
                    <CumulativeFlowChart data={cumulativeFlowData} />
                {/if}
            </div>
        </div>

        <!-- Ötödik sor: átfutási idő. Ez az egyetlen kimutatás, amely nem a feladatkezelésből
             dolgozik, hanem a verziókezelőből: az első committól az összeolvadásig. Ezért van
             saját, hosszabb időszaka, és ezért marad üres git integráció nélkül. -->
        <div class="chart-card full-width">
            <div class="chart-header">
                <div class="date-filters">
                    <label for="cycleDateFrom">Tól:</label>
                    <input
                        id="cycleDateFrom"
                        type="date"
                        bind:value={cycleDateFrom}
                        on:change={handleCycleDateChange}
                    />
                    <label for="cycleDateTo">Ig:</label>
                    <input
                        id="cycleDateTo"
                        type="date"
                        bind:value={cycleDateTo}
                        on:change={handleCycleDateChange}
                    />
                </div>
            </div>
            <div class="chart-scroll scroll-x">
                {#if loadingCycleTime}
                    <div class="loading">Betöltés...</div>
                {:else if cycleTimeData.length === 0}
                    <div class="empty">
                        Nincs mérhető feladat: ehhez kapcsolt commit és összeolvadt pull request is kell.
                    </div>
                {:else}
                    <CycleTimeChart data={cycleTimeData} />
                {/if}
            </div>
        </div>
    </div>
</div>

<style>
    .statistics-container {
        display: flex;
        flex-direction: column;
        height: 100%;
        overflow: hidden;
    }

    .scroll-x {
        overflow-x: auto;
        scrollbar-width: thin;
        scrollbar-color: var(--border-hover) var(--bg-primary);
    }

    .statistics-toolbar {
        display: flex;
        align-items: center;
        justify-content: space-between;
        padding: var(--toolbar-padding);
        background: var(--bg-secondary);
        border-bottom: 1px solid var(--border);
        flex-shrink: 0;
        gap: 1rem;
        flex-wrap: wrap;
    }

    .statistics-toolbar h2 {
        font-size: 1rem;
        margin: 0;
        color: var(--text-secondary);
    }

    .filters {
        display: flex;
        gap: 1rem;
        align-items: center;
        flex-wrap: wrap;
    }

    .filter-group {
        display: flex;
        align-items: center;
        gap: 0.5rem;
    }

    .filter-group label {
        font-size: 0.85rem;
        color: var(--text-muted);
    }

    .refresh-group {
        display: flex;
        align-items: center;
        gap: 0.5rem;
    }

    .data-age {
        font-size: 0.8rem;
        color: var(--text-muted);
        white-space: nowrap;
    }

    .refresh-btn {
        display: flex;
        align-items: center;
        gap: 0.35rem;
        padding: 0.3rem 0.7rem;
        border-radius: 6px;
        cursor: pointer;
        background: var(--bg-hover);
        border: 1px solid var(--border-hover);
        color: var(--text-secondary);
        font-size: 0.85rem;
        white-space: nowrap;
        /* A visszaszámláló számjegyei ne rángassák a gomb szélességét */
        font-variant-numeric: tabular-nums;
        transition: background 0.15s, color 0.15s;
    }

    .refresh-btn:hover:not(:disabled) {
        background: var(--border-hover);
        color: var(--text-primary);
    }

    .refresh-btn:disabled {
        opacity: 0.6;
        cursor: not-allowed;
    }

    /* A forgó ikon saját példánya: a tábla nézet stílusa csak akkor él, ha az a komponens is betöltődött */
    .refresh-btn :global(.spinning) {
        animation: stats-spin 1s linear infinite;
    }

    @keyframes stats-spin {
        from { transform: rotate(0deg); }
        to   { transform: rotate(360deg); }
    }

    select, input[type="date"] {
        background: var(--bg-input);
        border: 1px solid var(--border-hover);
        border-radius: 6px;
        color: var(--text-primary);
        padding: 0.3rem 0.5rem;
        font-size: 0.85rem;
    }

    .mode-toggle button:hover {
        background: var(--border-hover);
        color: var(--text-primary);
    }

    select:focus, input[type="date"]:focus {
        outline: none;
        border-color: var(--accent-blue);
    }

    .statistics-content {
        padding: var(--content-padding);
        overflow-y: auto;
        flex: 1;
        display: flex;
        flex-direction: column;
        gap: 1rem;
    }

    .charts-row {
        display: grid;
        grid-template-columns: 1fr 1fr;
        gap: 1rem;
    }

    @media (max-width: 480px) {
        .charts-row {
            grid-template-columns: 1fr;
        }
    }

    .chart-card {
        background: var(--bg-card);
        border: 1px solid var(--border);
        border-radius: 8px;
        padding: var(--card-padding);
    }

    .chart-card.full-width {
        width: 100%;
    }

    .chart-header {
        display: flex;
        justify-content: flex-start;
        margin-bottom: 0.5rem;
        gap: 1rem;
        align-items: center;
    }

    .mode-toggle {
        display: flex;
        gap: 0.25rem;
    }

    .mode-toggle button {
        padding: 0.25rem 0.75rem;
        border-radius: 4px;
        border: 1px solid var(--border-hover);
        background: var(--bg-hover);
        color: var(--text-muted);
        cursor: pointer;
        font-size: 0.8rem;
        transition: background 0.15s, color 0.15s;
    }

    .mode-toggle button.active {
        background: var(--accent-blue-bg);
        border-color: var(--accent-blue);
        color: var(--accent-blue);
    }

    .date-filters {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        flex-wrap: wrap;
    }

    .date-filters label {
        font-size: 0.85rem;
        color: var(--text-muted);
    }

    .loading, .empty {
        text-align: center;
        padding: 3rem;
        color: var(--text-muted);
        font-size: 0.9rem;
    }
</style>
