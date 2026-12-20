<script lang="ts">
    import { onDestroy } from 'svelte';
    import { getActivitiesAsync, type ActivityResponse } from '../api/activityApi';
    import { activityStore } from '../stores/activityStore';
    import { toUtcIsoString, toLocalDateKey } from '../utils/dates';

    import { 
        ClipboardList, Timer, MessageSquare, Pin, 
        LayoutDashboard, User, Folder, GitCommitHorizontal, 
        GitPullRequest, Link, Circle, X
    } from 'lucide-svelte';

    export let projectId: string;

    $: if (projectId) {
        loadActivities();
    }

    let activities: ActivityResponse[] = [];
    let loading = true;
    let loadingMore = false;
    let error = '';
    let page = 1;
    let hasMore = true;
    const PAGE_SIZE = 20;
    
    let liveActivities: ActivityResponse[] = [];
    onDestroy(activityStore.subscribe(state => {
        liveActivities = state.liveActivities;
    }));

    // Szűrő state-ek
    let filterEntityType = '';
    let filterActorName = '';
    let filterDateFrom = '';
    let filterDateTo = '';
    let hasActiveFilter = false;
    let isTodayFilter = false;

    $: hasActiveFilter = filterEntityType !== '' || filterActorName !== '' || 
        filterDateFrom !== '' || filterDateTo !== '';

    $: displayedActivities = hasActiveFilter
        ? activities
        : [...liveActivities, ...activities]
            .filter((a, i, arr) => arr.findIndex(b => b.id === a.id) === i);

    async function loadActivities() {
        loading = true;
        activities = [];
        error = '';
        try {
            const data = await getActivitiesAsync(projectId, {
                page: 1,
                pageSize: PAGE_SIZE,
                entityType: filterEntityType || undefined,
                actorName: filterActorName || undefined,
                dateFrom: toUtcIsoString(filterDateFrom),
                dateTo: toUtcIsoString(filterDateTo),
            });

            activities = [...data];
            hasMore = data.length === PAGE_SIZE;
            page = 1;
        } catch (e: any) {
            error = e.response?.data ?? e.message ?? 'Hiba történt az aktivitások lekérésekor!';
        } finally {
            loading = false;
        }
    }


    async function loadMore() {
        loadingMore = true;
        try {
            const nextPage = page + 1;
            const data = await getActivitiesAsync(projectId, {
                page: nextPage,
                pageSize: PAGE_SIZE,
                entityType: filterEntityType || undefined,
                actorName: filterActorName || undefined,
                //UGYANAZ a konverzio, mint az elso lapon. Korabban itt a nyers lokalis
                //sztring ment, tehat a lapozas mas idoszakot kert, mint a loadActivities.
                dateFrom: toUtcIsoString(filterDateFrom),
                dateTo: toUtcIsoString(filterDateTo),
            });
            activities = [...activities, ...data];
            hasMore = data.length === PAGE_SIZE;
            page = nextPage;
        } catch (e: any) {
            error = e.response?.data ?? e.message ?? 'Hiba történt a betöltéskor!';
        } finally {
            loadingMore = false;
        }
    }

    function toggleTodayFilter() {
        isTodayFilter = !isTodayFilter;
        if (isTodayFilter) {
            //A felhasznalo szerinti nap, nem az UTC szerinti: ejfel es a helyi eltolas
            //kozott a toISOString() meg az elozo napot adta.
            const today = toLocalDateKey();
            filterDateFrom = `${today}T00:00`;
            filterDateTo = `${today}T23:59`;
        } else {
            filterDateFrom = '';
            filterDateTo = '';
        }
        loadActivities();
    }

    function clearFilters() {
        filterEntityType = '';
        filterActorName = '';
        filterDateFrom = '';
        filterDateTo = '';
        isTodayFilter = false;
        loadActivities();
    }

    function formatDate(dateString: string): string {
        const date = new Date(dateString);
        const now = new Date();
        const diffMs = now.getTime() - date.getTime();
        const diffMinutes = Math.floor(diffMs / 60000);
        const diffHours = Math.floor(diffMinutes / 60);
        const diffDays = Math.floor(diffHours / 24);

        const timeStr = date.toLocaleTimeString('hu-HU', { hour: '2-digit', minute: '2-digit' });

        if (diffMinutes < 1) return 'most';
        if (diffMinutes < 60) return `${diffMinutes} perce (${timeStr})`;
        if (diffHours < 24) return `${diffHours} órája (${timeStr})`;
        if (diffDays === 1) return `tegnap ${timeStr}`;
        return `${date.toLocaleDateString('hu-HU')} ${timeStr}`;
    }
    
    function getEntityIcon(entityType: string): any {
        switch (entityType) {
            case 'Task':        return ClipboardList;
            case 'Sprint':      return Timer;
            case 'Comment':     return MessageSquare;
            case 'Board':       return Pin;
            case 'Column':      return LayoutDashboard;
            case 'Member':      return User;
            case 'Project':     return Folder;
            case 'Commit':      return GitCommitHorizontal;
            case 'PullRequest': return GitPullRequest;
            case 'Integration': return Link;
            default:            return Circle;
        }
    }

    type DescriptionPart = { text: string; isName: boolean };

    // A leírást a benne szereplő személynevek mentén vágjuk szét, hogy a kiemelés
    // {@html} nélkül megoldható legyen - a Svelte szöveg-interpoláció escape-el.
    //
    // Két név jöhet szóba: a cselekvő és - ha a művelet valakire irányult - a célszemély.
    // Mindkettőt a szerver adja, a hivatkozott felhasználó AKTUÁLIS nevével, ugyanabból a
    // forrásból, amiből a leírás szövege készül. Ezért a két érték nem tud elcsúszni egymástól.
    function splitDescription(activity: ActivityResponse): DescriptionPart[] {
        const description = activity.description ?? '';

        // Hosszabb név előre: ha az egyik név a másik része (pl. "Anna" és "Anna Kiss"),
        // a rövidebb ne hasítsa ketté a hosszabbat.
        const names = [activity.actorName, activity.targetName]
            .filter((name): name is string => !!name)
            .sort((a, b) => b.length - a.length);

        if (names.length === 0)
            return [{ text: description, isName: false }];

        const parts: DescriptionPart[] = [];
        let cursor = 0;

        while (cursor < description.length) {
            // A soron következő találat a legkorábbi név-előfordulás a kurzor után
            let matchIndex = -1;
            let matchName = '';

            for (const name of names) {
                const index = description.indexOf(name, cursor);
                if (index !== -1 && (matchIndex === -1 || index < matchIndex)) {
                    matchIndex = index;
                    matchName = name;
                }
            }

            if (matchIndex === -1) break;

            if (matchIndex > cursor)
                parts.push({ text: description.slice(cursor, matchIndex), isName: false });

            parts.push({ text: matchName, isName: true });
            cursor = matchIndex + matchName.length;
        }

        // A maradék, illetve a régi sorok esetén a teljes szöveg, amiben nincs találat
        if (cursor < description.length)
            parts.push({ text: description.slice(cursor), isName: false });

        return parts;
    }
</script>

<!-- A szűrősáv fix helyen áll, alatta csak a lista (és a "Több betöltése") görgetődik.
     A magasságot a szülő korlátozza: a komponens annyit tölt ki, amennyit kap. -->
<div class="activity-feed-root">
<div class="filter-toolbar">
    <input
        type="text"
        placeholder="Felhasználó..."
        bind:value={filterActorName}
        on:change={loadActivities}
    />

    <select bind:value={filterEntityType} on:change={loadActivities}>
        <option value="">Minden típus</option>
        <option value="Task">Task</option>
        <option value="Sprint">Sprint</option>
        <option value="Comment">Komment</option>
        <option value="Board">Board</option>
        <option value="Column">Oszlop</option>
        <option value="Member">Tag</option>
        <option value="Project">Projekt</option>
        <option value="Commit">Commit</option>
        <option value="PullRequest">Pull Request</option>
        <option value="Integration">Integráció</option>
    </select>
    <label>
        <input 
            type="datetime-local"
            bind:value={filterDateFrom}
            on:change={loadActivities}
        />
        -tól 
    </label>
    <label>
        <input
            type="datetime-local"
            bind:value={filterDateTo}
            on:change={loadActivities}
        />
        -ig 
    </label>

    <button 
        class="today-btn"
        class:active={isTodayFilter}
        on:click={toggleTodayFilter}>
        Csak ma történt
    </button>

    {#if hasActiveFilter}
        <button class="clear-btn" on:click={clearFilters}><X size={13} /></button>
    {/if}
</div>

<div class="activity-feed">
    {#if loading}
        <p class="loading">Betöltés...</p>
    {:else if error}
        <p class="error">{error}</p>
    {:else if displayedActivities.length === 0}
        <p class="empty">Még nincs aktivitás</p>
    {:else}
        <div class="activity-list">
            {#each displayedActivities as activity (activity.id)}
                <div class="activity-item">
                    <span class="activity-icon">
                        <svelte:component this={getEntityIcon(activity.entityType)} size={16} />
                    </span>
                    <div class="activity-content">
                        <div class="activity-row stack-480">
                            <p class="activity-description">
                                {#each splitDescription(activity) as part}{#if part.isName}<span class="actor-name">{part.text}</span>{:else}{part.text}{/if}{/each}
                            </p>
                            <span class="activity-time">{formatDate(activity.createdAt)}</span>
                        </div>
                    </div>
                </div>
            {/each}
        </div>

        {#if hasMore}
            <button 
                class="load-more-btn" 
                on:click={loadMore}
                disabled={loadingMore}
            >
                {loadingMore ? 'Betöltés...' : 'Több betöltése'}
            </button>
        {/if}
    {/if}
</div>
</div>

<style>
    .activity-feed-root {
        display: flex;
        flex-direction: column;
        flex: 1;
        height: 100%;
        min-height: 0;
    }

    /* A lista legalább ekkora: szűk helyen (sok csapattárs a csapat nézetben) se menjen össze
       pár sorra. Fölötte a szülő által adott helyet tölti ki, és abban görget. */
    .activity-feed {
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
        flex: 1;
        min-height: 220px;
        overflow-y: auto;
        scrollbar-width: thin;
        scrollbar-color: var(--border-hover) transparent;
    }

    .activity-list {
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
    }

    .activity-item {
        display: flex;
        align-items: flex-start;
        gap: 0.75rem;
        padding: 0.5rem 0.75rem;
        border-radius: 6px;
        background: var(--bg-card);
        border: 1px solid var(--border);
    }

    .activity-item:hover {
        border-color: var(--border-hover);
    }

    .activity-icon {
        display: flex;
        align-items: center;
        justify-content: center;
        color: var(--text-primary);
        flex-shrink: 0;
        margin-top: 0.15rem;
    }

    .activity-content {
        display: flex;
        flex-direction: column;
        gap: 0.2rem;
        flex: 1;
        min-width: 0;
    }

    .activity-row {
        display: flex;
        align-items: baseline;
        justify-content: space-between;
        gap: 1rem;
        flex-wrap: wrap;
    }

    .activity-description {
        font-size: 0.9rem;
        margin: 0;
        color: var(--text-secondary);
        text-align: left;
        flex: 1;
        min-width: 0;
    }

    .activity-time {
        font-size: 0.75rem;
        color: var(--text-muted);
        white-space: nowrap;
        flex-shrink: 0;
        align-self: flex-end;
    }

    .load-more-btn {
        background: var(--bg-hover);
        border: 1px solid var(--border-hover);
        color: var(--text-secondary);
        padding: 0.5rem;
        border-radius: 6px;
        cursor: pointer;
        font-size: 0.85rem;
        width: 100%;
        margin-top: 0.5rem;
        transition: background 0.15s;
    }

    .load-more-btn:hover { background: var(--border-hover); }
    .load-more-btn:disabled { opacity: 0.5; cursor: not-allowed; }

    .loading, .empty {
        text-align: center;
        padding: 1rem;
        color: var(--text-muted);
        font-size: 0.9rem;
    }

    .error {
        text-align: center;
        padding: 1rem;
        color: var(--accent-red);
        font-size: 0.9rem;
    }

    :global(.actor-name) {
        color: var(--text-primary);
        font-weight: bold;
        padding: 0.1rem 0.4rem;
        border-radius: 4px;
        font-size: 0.8rem;
    }

    .today-btn {
        padding: 0.3rem 0.6rem;
        border-radius: 6px;
        border: 1px solid var(--border-hover);
        background: transparent;
        color: var(--text-secondary);
        cursor: pointer;
        font-size: 0.85rem;
        white-space: nowrap;
    }

    .today-btn.active {
        background: var(--accent-blue-bg);
        border-color: var(--accent-blue);
        color: var(--accent-blue);
    }

    .filter-toolbar {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        flex-wrap: wrap;
        margin-bottom: 0.75rem;
        flex-shrink: 0;
    }

    .filter-toolbar input[type="text"],
    .filter-toolbar select,
    .filter-toolbar input[type="datetime-local"] {
        background: var(--bg-input);
        border: 1px solid var(--border-hover);
        border-radius: 6px;
        color: var(--text-primary);
        padding: 0.3rem 0.5rem;
        font-size: 0.85rem;
        max-width: 100%;
    }

    .filter-toolbar input[type="text"]:focus,
    .filter-toolbar select:focus,
    .filter-toolbar input[type="datetime-local"]:focus {
        outline: none;
        border-color: var(--accent-blue);
    }

    .filter-toolbar label {
        display: flex;
        align-items: center;
        gap: 0.35rem;
        font-size: 0.85rem;
        color: var(--text-muted);
    }

    .clear-btn {
        display: flex;
        align-items: center;
        background: var(--accent-red-bg);
        border: 1px solid var(--accent-red);
        color: var(--accent-red);
        padding: 0.3rem 0.6rem;
        border-radius: 6px;
        cursor: pointer;
        font-size: 0.85rem;
        transition: background 0.15s;
    }

    .clear-btn:hover { background: var(--accent-red); color: #fff; }
</style>