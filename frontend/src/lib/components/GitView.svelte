<script lang="ts" context="module">
    //A szakaszok becsukott állapotának MENTÉSE modul szinten: a nézetváltást túléli (a komponens közben megszűnik),
    //az oldal újratöltését nem. 
    //Egy egyszer becsukott hosszú lista így nem nyílik ki újra minden visszatéréskor.
    //A modul szintű változó NEM reaktív - a felület a példány saját másolatából dolgozik.
    let savedCollapsed = {
        backfills: true,
        unmatchedCommits: false,
        unmatchedPrs: false,
        linkedCommits: false,
        linkedPrs: false
    };
</script>

<script lang="ts">
    import { integrationStore } from '../stores/integrationStore';
    import { assignCommitToTaskAsync, assignPrToTaskAsync } from '../api/gitApi';
    import { runBackfillAsync } from '../api/gitBackfillApi';
    import { gitLinkStore } from '../stores/gitLinkStore';
    import { backfillStore, handleBackfillUpdated, describeBackfill, openBackfillCount,
             backfillBadgeClass, failedBackfillCount, sortBackfills } from '../stores/backfillStore';
    import { filterCommitLinks, filterPrLinks } from '../utils/gitLinks';
    import CommitCard from './CommitCard.svelte';
    import PrCard from './PrCard.svelte';
    import TaskPickerModal from '../components/TaskPickerModal.svelte';

    import { GitBranch, CircleCheck, ToggleLeft, ToggleRight, Search, CornerUpRight,
             TriangleAlert, DownloadCloud, Loader, ChevronDown, ChevronRight } from 'lucide-svelte';

    let collapsed = { ...savedCollapsed };

    function toggle(section: keyof typeof collapsed) {
        collapsed = { ...collapsed, [section]: !collapsed[section] };
        savedCollapsed = collapsed;
    }

    import { notify } from '../stores/notificationStore';

    export let projectId: string;

    //A projekt ÖSSZES hivatkozása a KÖZPONTI tárolóból. A "hozzárendeletlen" nézet ebből
    //szűrés, nem külön lekérés - ugyanaz a feltétel, ami az adatbázisban is (TaskId == null).
    //
    //Korábban ez a komponens saját listát tartott, és minden git eseményre újratöltötte MINDKÉT
    //listát (két kérés eseményenként). A tároló ugyanazt az adatot a projekt betöltésekor
    //egyszer kéri le, utána az események tartják frissen - beleértve a hozzárendeletlen sorokat
    //is, amelyekről a webhook azelőtt egyáltalán nem szólt.
    //
    //Szándékosan NEM a taskStore-ból származtatjuk a task kulcsát: az csak a backlog és a
    //nyitott sprintek taskjait tartalmazza, tehát egy lezárt sprintben lévő task hivatkozásánál
    //a jelölő üresen maradna. A kulcsot és a címet ezért a szerver adja, a soron.
    $: commitLinks = $gitLinkStore.commits;
    $: prLinks = $gitLinkStore.prs;

    let activeTab: 'unmatched' | 'linked' = 'unmatched';
    let searchQuery = '';
    let unmatchedQuery = '';

    let error = '';

    let isTaskPickerOpen = false;
    let pendingCommitId = '';
    let pendingPrId = '';

    //A hiányos pushok ugyanúgy a központi tárolóból jönnek, mint a hivatkozások: a lista a
    //projekt betöltésével érkezik, utána a `BackfillUpdated` esemény tartja frissen. Ezért a
    //pótlás után sincs újratöltés - és egy másik felhasználó indítása is azonnal látszik.
    $: backfills = sortBackfills($backfillStore.backfills);
    $: openBackfills = openBackfillCount(backfills);
    $: failedBackfills = failedBackfillCount(backfills);

    //Melyik soron fut ÉPP a mi kérésünk. A szerver állapota ettől független (azt a sor
    //`state` mezője mondja meg); ez csak a gomb letiltásához kell, amíg a válasz megjön.
    let runningBackfillId = '';

    async function handleRunBackfill(backfillId: string) {
        runningBackfillId = backfillId;

        try {
            const updated = await runBackfillAsync(projectId, backfillId);

            //A szerver a csoportnak is kiküldi, de a saját kérésünk válaszát nem várjuk meg
            //esemény formájában: így a gomb visszajelzése nem a SignalR kapcsolat állapotától
            //függ. A felvétel azonosító szerinti csere, tehát a kettő nem duplázódik.
            handleBackfillUpdated(updated);

            if (updated.state === 'Completed') {
                notify.success('A kimaradt commitok pótolva!');
            } else if (updated.state === 'Partial') {
                notify.warning('A pótlás lefutott, de a hiány nem szűnt meg teljesen.');
            } else {
                notify.error(updated.lastError ?? 'A pótlás nem sikerült!');
            }
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a pótlás indításakor!');
        } finally {
            runningBackfillId = '';
        }
    }

    //A teljes darabszám a fül jelölőjéhez, a szűrt lista a megjelenítéshez
    $: allUnmatchedCommits = commitLinks.filter(c => c.taskId === null);
    $: allUnmatchedPrs = prLinks.filter(p => p.taskId === null);
    $: unmatchedCommits = filterCommitLinks(allUnmatchedCommits, unmatchedQuery);
    $: unmatchedPrs = filterPrLinks(allUnmatchedPrs, unmatchedQuery);

    $: linkedCommits = filterCommitLinks(commitLinks.filter(c => c.taskId !== null), searchQuery);
    $: linkedPrs = filterPrLinks(prLinks.filter(p => p.taskId !== null), searchQuery);

    $: linkedTotal = commitLinks.filter(c => c.taskId !== null).length
        + prLinks.filter(p => p.taskId !== null).length;

    function openTaskPicker(kind: 'commit' | 'pr', linkId: string) {
        pendingCommitId = kind === 'commit' ? linkId : '';
        pendingPrId = kind === 'pr' ? linkId : '';
        isTaskPickerOpen = true;
    }

    function closeTaskPicker() {
        isTaskPickerOpen = false;
        pendingCommitId = '';
        pendingPrId = '';
    }

    async function handleTaskSelected(taskId: string) {
        try {
            if (pendingCommitId) {
                await assignCommitToTaskAsync(projectId, pendingCommitId, taskId);
                notify.success('Commit hozzárendelve!');
            } else if (pendingPrId) {
                await assignPrToTaskAsync(projectId, pendingPrId, taskId);
                notify.success('Pull request hozzárendelve!');
            }

            //A tárolót a művelet SignalR eseménye frissíti, ezért itt nincs újratöltés.
            //A szerver a `CommitLinked` / `PrLinked` eseményt a kézi hozzárendelés után is
            //kiküldi, és a payload a kézi jelölőt is hordozza - tehát a jelölő azonnal
            //megjelenik, nem csak oldalfrissítésre.
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a hozzárendeléskor!');
        } finally {
            closeTaskPicker();
        }
    }
</script>

<div class="git-container">
    <!-- Toolbar -->
    <div class="git-toolbar">
        <h2>Git Activity</h2>
    </div>

    <div class="git-content">
        {#if error}
            <p class="error">{error}</p>
        {:else}
            <!-- Integrációk: a füleken kívül, mert mindkét nézetre vonatkozik -->
            <div class="section">
                <h3>Integrációk</h3>
                {#if $integrationStore.integrations.length === 0}
                    <p class="empty">Nincs integráció — add hozzá a Project Settings-ben!</p>
                {:else}
                    <div class="integrations-list">
                        {#each $integrationStore.integrations as integration (integration.id)}
                            <div class="integration-item">
                                <span class="provider-icon"><GitBranch size={16} /></span>
                                <span class="repo truncate">{integration.repoFullName}</span>
                                <div class="flags">
                                    <span class="badge" class:badge-green={integration.isEnabled} class:disabled={!integration.isEnabled}>
                                        {#if integration.isEnabled}
                                            <ToggleRight size={12} /> Aktív
                                        {:else}
                                            <ToggleLeft size={12} /> Inaktív
                                        {/if}
                                    </span>
                                    {#if integration.isVerified}
                                        <span class="badge badge-green"><CircleCheck size={12} /> Verified</span>
                                    {/if}
                                </div>
                            </div>
                        {/each}
                    </div>
                {/if}
            </div>

            <!-- Hiányos pushok: a füleken kívül, mert nem hivatkozás, hanem az adat
                 TELJESSÉGÉRŐL szól - és azért látszik egyáltalán, mert enélkül a kimaradt
                 commitok némán elveszett adatok lennének -->
            {#if backfills.length > 0}
                <div class="section">
                    <h3>
                        <button
                            class="section-toggle"
                            aria-expanded={!collapsed.backfills}
                            on:click={() => toggle('backfills')}>
                            {#if collapsed.backfills}
                                <ChevronRight size={14} />
                            {:else}
                                <ChevronDown size={14} />
                            {/if}
                            Hiányos pushok
                            {#if openBackfills > 0}
                                <span class="tab-badge">{openBackfills}</span>
                            {/if}
                        </button>
                        <!-- Becsukva is látszik: a hiba látszódjon mindig -->
                        {#if failedBackfills > 0}
                            <span class="failed-alert" title="Sikertelen vagy csak részben sikerült pótlás - a lista elején">
                                <TriangleAlert size={12} /> {failedBackfills} hibás pótlás
                            </span>
                        {/if}
                    </h3>

                    {#if !collapsed.backfills}
                    <p class="section-note">
                        A git szolgáltatók nem küldik el minden push minden commitját. Ezek a sorok
                        azt mutatják, hol maradt ki commit &mdash; a pótlás a szolgáltató API-jából
                        húzza be a hiányzókat, és ugyanúgy illeszti a feladatokhoz, mint a webhook.
                    </p>

                    <div class="git-list">
                        {#each backfills as row (row.id)}
                            {@const view = describeBackfill(row)}
                            <div class="backfill-item" class:is-done={view.kind === 'done'}>
                                <div class="backfill-main">
                                    <span class="backfill-icon" class:warn={view.kind === 'failed' || view.kind === 'partial'}>
                                        {#if view.kind === 'failed' || view.kind === 'partial'}
                                            <TriangleAlert size={14} />
                                        {:else if view.kind === 'running'}
                                            <Loader size={14} />
                                        {:else}
                                            <GitBranch size={14} />
                                        {/if}
                                    </span>
                                    <div class="backfill-text">
                                        <span class="backfill-where truncate">
                                            {row.repoFullName}{row.ref ? ` · ${row.ref}` : ''}
                                        </span>
                                        <span class="backfill-gap">{view.gap}</span>
                                        {#if view.note}
                                            <span class="backfill-note">{view.note}</span>
                                        {/if}
                                        {#if row.attemptCount > 1}
                                            <span class="backfill-attempts">{row.attemptCount}. kísérlet</span>
                                        {/if}
                                    </div>
                                </div>
                                <div class="backfill-actions">
                                    <span class="badge {backfillBadgeClass(view.kind)}">{view.label}</span>
                                    {#if view.actionLabel}
                                        <button
                                            class="backfill-btn"
                                            disabled={!view.canRun || runningBackfillId === row.id}
                                            on:click={() => handleRunBackfill(row.id)}>
                                            <DownloadCloud size={14} />
                                            {runningBackfillId === row.id ? 'Pótlás...' : view.actionLabel}
                                        </button>
                                    {/if}
                                </div>
                            </div>
                        {/each}
                    </div>
                    {/if}
                </div>
            {/if}

            <div class="git-tabs">
                <button class="tab-btn" class:active={activeTab === 'unmatched'}
                    on:click={() => activeTab = 'unmatched'}>
                    Hozzárendeletlen
                    {#if allUnmatchedCommits.length + allUnmatchedPrs.length > 0}
                        <span class="tab-badge">{allUnmatchedCommits.length + allUnmatchedPrs.length}</span>
                    {/if}
                </button>
                <button class="tab-btn" class:active={activeTab === 'linked'}
                    on:click={() => activeTab = 'linked'}>
                    Kapcsolt
                    {#if linkedTotal > 0}
                        <span class="tab-badge">{linkedTotal}</span>
                    {/if}
                </button>
            </div>

            {#if activeTab === 'unmatched'}
                <!-- A task kulcsa itt nincs (épp az hiányzik), ezért a kereső a többi mezőre illeszt -->
                <div class="search-row">
                    <span class="search-icon"><Search size={14} /></span>
                    <input
                        type="text"
                        placeholder="Keresés sha, üzenet, szerző vagy PR-szám szerint"
                        bind:value={unmatchedQuery}
                    />
                </div>

                <div class="section">
                    <h3>
                        <button
                            class="section-toggle"
                            aria-expanded={!collapsed.unmatchedCommits}
                            on:click={() => toggle('unmatchedCommits')}>
                            {#if collapsed.unmatchedCommits}
                                <ChevronRight size={14} />
                            {:else}
                                <ChevronDown size={14} />
                            {/if}
                            Hozzárendeletlen Commitok ({unmatchedCommits.length})
                        </button>
                    </h3>
                    {#if collapsed.unmatchedCommits}
                        <!-- becsukva: a lista nem renderelődik -->
                    {:else if allUnmatchedCommits.length === 0}
                        <p class="empty">Minden commit hozzá van rendelve taskhoz!</p>
                    {:else if unmatchedCommits.length === 0}
                        <p class="empty">Nincs találat erre a keresésre.</p>
                    {:else}
                        <div class="git-list">
                            {#each unmatchedCommits as commit (commit.id)}
                                <div class="unmatched-item">
                                    <CommitCard {commit} />
                                    <div class="assign-row">
                                        <button class="assign-btn" on:click={() => openTaskPicker('commit', commit.id)}>
                                            Hozzárendelés
                                        </button>
                                    </div>
                                </div>
                            {/each}
                        </div>
                    {/if}
                </div>

                <div class="section">
                    <h3>
                        <button
                            class="section-toggle"
                            aria-expanded={!collapsed.unmatchedPrs}
                            on:click={() => toggle('unmatchedPrs')}>
                            {#if collapsed.unmatchedPrs}
                                <ChevronRight size={14} />
                            {:else}
                                <ChevronDown size={14} />
                            {/if}
                            Hozzárendeletlen Pull Requestek ({unmatchedPrs.length})
                        </button>
                    </h3>
                    {#if collapsed.unmatchedPrs}
                        <!-- becsukva: a lista nem renderelődik -->
                    {:else if allUnmatchedPrs.length === 0}
                        <p class="empty">Minden PR hozzá van rendelve taskhoz!</p>
                    {:else if unmatchedPrs.length === 0}
                        <p class="empty">Nincs találat erre a keresésre.</p>
                    {:else}
                        <div class="git-list">
                            {#each unmatchedPrs as pr (pr.id)}
                                <div class="unmatched-item">
                                    <PrCard {pr} />
                                    <div class="assign-row">
                                        <button class="assign-btn" on:click={() => openTaskPicker('pr', pr.id)}>
                                            Hozzárendelés
                                        </button>
                                    </div>
                                </div>
                            {/each}
                        </div>
                    {/if}
                </div>
            {:else}
                <!-- A kapcsolt elemek: ide eddig nem volt út a felületen, ezért egy rossz
                     task kulccsal beillesztett commit elérhetetlen volt -->
                <div class="search-row">
                    <span class="search-icon"><Search size={14} /></span>
                    <input
                        type="text"
                        placeholder="Keresés sha, üzenet, szerző, PR-szám vagy task kulcs szerint"
                        bind:value={searchQuery}
                    />
                </div>

                <div class="section">
                    <h3>
                        <button
                            class="section-toggle"
                            aria-expanded={!collapsed.linkedCommits}
                            on:click={() => toggle('linkedCommits')}>
                            {#if collapsed.linkedCommits}
                                <ChevronRight size={14} />
                            {:else}
                                <ChevronDown size={14} />
                            {/if}
                            Kapcsolt Commitok ({linkedCommits.length})
                        </button>
                    </h3>
                    {#if !collapsed.linkedCommits && linkedCommits.length === 0}
                        <p class="empty">
                            {searchQuery.trim() === ''
                                ? 'Még nincs taskhoz kapcsolt commit.'
                                : 'Nincs találat erre a keresésre.'}
                        </p>
                    {:else if !collapsed.linkedCommits}
                        <div class="git-list">
                            {#each linkedCommits as commit (commit.id)}
                                <div class="unmatched-item">
                                    <CommitCard {commit} />
                                    <div class="assign-row">
                                        <span class="task-chip" title={commit.taskTitle ?? ''}>{commit.taskKey}</span>
                                        {#if commit.isManuallyLinked}
                                            <span class="manual-chip" title="Ezt a hozzárendelést ember állította be">Manuális módon kapcsolva</span>
                                        {/if}
                                        <button class="assign-btn" on:click={() => openTaskPicker('commit', commit.id)}>
                                            <CornerUpRight size={13} /> Áthelyezés
                                        </button>
                                    </div>
                                </div>
                            {/each}
                        </div>
                    {/if}
                </div>

                <div class="section">
                    <h3>
                        <button
                            class="section-toggle"
                            aria-expanded={!collapsed.linkedPrs}
                            on:click={() => toggle('linkedPrs')}>
                            {#if collapsed.linkedPrs}
                                <ChevronRight size={14} />
                            {:else}
                                <ChevronDown size={14} />
                            {/if}
                            Kapcsolt Pull Requestek ({linkedPrs.length})
                        </button>
                    </h3>
                    {#if !collapsed.linkedPrs && linkedPrs.length === 0}
                        <p class="empty">
                            {searchQuery.trim() === ''
                                ? 'Még nincs taskhoz kapcsolt pull request.'
                                : 'Nincs találat erre a keresésre.'}
                        </p>
                    {:else if !collapsed.linkedPrs}
                        <div class="git-list">
                            {#each linkedPrs as pr (pr.id)}
                                <div class="unmatched-item">
                                    <PrCard {pr} />
                                    <div class="assign-row">
                                        <span class="task-chip" title={pr.taskTitle ?? ''}>{pr.taskKey}</span>
                                        {#if pr.isManuallyLinked}
                                            <span class="manual-chip" title="Ezt a hozzárendelést ember állította be">kézi</span>
                                        {/if}
                                        <button class="assign-btn" on:click={() => openTaskPicker('pr', pr.id)}>
                                            <CornerUpRight size={13} /> Áthelyezés
                                        </button>
                                    </div>
                                </div>
                            {/each}
                        </div>
                    {/if}
                </div>
            {/if}
        {/if}
    </div>
</div>

<TaskPickerModal
    isOpen={isTaskPickerOpen}
    {projectId}
    onSelect={handleTaskSelected}
    onClose={closeTaskPicker}
/>

<style>
    .git-container {
        display: flex;
        flex-direction: column;
        height: 100%;
        overflow: hidden;
    }

    .git-toolbar {
        display: flex;
        align-items: center;
        padding: 0.5rem 1rem;
        background: var(--bg-secondary);
        border-bottom: 1px solid var(--border);
        flex-shrink: 0;
    }

    .git-toolbar h2 {
        font-size: 1rem;
        margin: 0;
        color: var(--text-secondary);
    }

    .git-content {
        padding: 1rem;
        overflow-y: auto;
        flex: 1;
        display: flex;
        flex-direction: column;
        gap: 1rem;
    }

    .section h3 {
        font-size: 0.85rem;
        color: var(--text-secondary);
        text-transform: uppercase;
        letter-spacing: 0.05em;
        margin: 0 0 0.75rem;
        border-bottom: 1px solid var(--border);
        padding-bottom: 0.5rem;
    }

    /* A fejlécben a becsukó gomb és a hibajelző egy sorban */
    .section h3 {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        flex-wrap: wrap;
    }

    /* A fejléc maga a gomb: a komponens általános gombstílusa itt nem kell */
    .section-toggle {
        padding: 0;
        border: none;
        background: transparent;
        color: inherit;
        font: inherit;
        text-transform: inherit;
        letter-spacing: inherit;
        gap: 0.35rem;
    }

    .section-toggle:hover { color: var(--text-primary); }

    .failed-alert {
        display: inline-flex;
        align-items: center;
        gap: 0.3rem;
        padding: 0.1rem 0.45rem;
        border-radius: 4px;
        border: 1px solid var(--accent-red);
        background: var(--accent-red-bg);
        color: var(--accent-red);
        font-size: 0.72rem;
        font-weight: bold;
        text-transform: none;
        letter-spacing: normal;
        cursor: help;
    }

    .integrations-list {
        display: flex;
        flex-direction: column;
        gap: 0.5rem;
    }

    .integration-item {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        padding: 0.5rem 0.75rem;
        background: var(--bg-card);
        border-radius: 6px;
        border: 1px solid var(--border-subtle);
        flex-wrap: wrap;
    }

    .provider-icon {
        display: flex;
        align-items: center;
        color: var(--text-muted);
    }

    .repo {
        flex: 1;
        font-size: 0.9rem;
        color: var(--text-secondary);
        min-width: 0;
    }

    .badge {
        display: flex;
        align-items: center;
        gap: 0.3rem;
        padding: 0.2rem 0.5rem;
        border-radius: 4px;
        font-size: 0.75rem;
        font-weight: bold;
    }

    .disabled { background: var(--bg-hover);        color: var(--text-muted); }

    /* Hianyos pushok */
    .section-note {
        margin: 0 0 0.75rem;
        font-size: 0.8rem;
        color: var(--text-muted);
        line-height: 1.45;
    }

    .backfill-item {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: 0.75rem;
        padding: 0.6rem 0.75rem;
        background: var(--bg-card);
        border: 1px solid var(--border-subtle);
        border-radius: 6px;
        flex-wrap: wrap;
    }

    /* A potolt sor megmarad - ez a nyoma annak, hogy a push hianyos volt -, de halkabban */
    .backfill-item.is-done { opacity: 0.7; }

    .backfill-main {
        display: flex;
        align-items: flex-start;
        gap: 0.5rem;
        min-width: 0;
        flex: 1;
    }

    .backfill-icon {
        display: flex;
        align-items: center;
        color: var(--text-muted);
        padding-top: 0.1rem;
    }

    .backfill-icon.warn { color: var(--accent-yellow); }

    .backfill-text {
        display: flex;
        flex-direction: column;
        gap: 0.15rem;
        min-width: 0;
    }

    .backfill-where {
        font-size: 0.85rem;
        font-weight: 600;
        color: var(--text-primary);
    }

    .backfill-gap {
        font-size: 0.78rem;
        color: var(--text-secondary);
    }

    .backfill-note {
        font-size: 0.78rem;
        color: var(--accent-yellow);
        line-height: 1.4;
    }

    .backfill-attempts {
        font-size: 0.72rem;
        color: var(--text-muted);
    }

    .backfill-actions {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        flex-shrink: 0;
    }

    .backfill-btn {
        display: flex;
        align-items: center;
        gap: 0.35rem;
        padding: 0.35rem 0.6rem;
        background: var(--bg-hover);
        color: var(--text-primary);
        border: 1px solid var(--border-subtle);
        border-radius: 6px;
        font-size: 0.78rem;
        cursor: pointer;
    }

    .backfill-btn:hover:not(:disabled) { background: var(--bg-input); }

    .backfill-btn:disabled {
        opacity: 0.5;
        cursor: not-allowed;
    }

    /* Fulek - ugyanaz az idioma, mint a TaskDetailModal reszletnezetenel */
    .git-tabs {
        display: flex;
        gap: 0.25rem;
        padding: 0 1rem;
        border-bottom: 1px solid var(--border-subtle);
        flex-shrink: 0;
    }

    .tab-btn {
        display: flex;
        align-items: center;
        gap: 0.35rem;
        padding: 0.65rem 0.85rem;
        border: none;
        border-bottom: 2px solid transparent;
        background: transparent;
        color: var(--text-secondary);
        font-size: 0.85rem;
        cursor: pointer;
        border-radius: 6px 6px 0 0;
        margin-bottom: -1px;
        transition: color 0.15s, border-color 0.15s, background 0.15s;
        white-space: nowrap;
    }

    .tab-btn:hover { color: var(--text-primary); background: var(--bg-hover); }

    .tab-btn.active {
        color: var(--accent-blue);
        border-bottom-color: var(--accent-blue);
        background: transparent;
    }

    .tab-badge {
        background: var(--bg-hover);
        color: var(--text-muted);
        font-size: 0.7rem;
        padding: 0.1rem 0.4rem;
        border-radius: 10px;
    }

    .search-row {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        margin: 1rem 1rem 0;
        padding: 0.4rem 0.6rem;
        background: var(--bg-input);
        border: 1px solid var(--border-subtle);
        border-radius: 6px;
    }

    .search-icon {
        display: flex;
        align-items: center;
        color: var(--text-muted);
        flex-shrink: 0;
    }

    .search-row input {
        flex: 1;
        min-width: 0;
        background: transparent;
        border: none;
        outline: none;
        color: var(--text-primary);
        font-size: 0.85rem;
    }

    /* A task kulcsa a kapcsolt kartyan: enelkul nem derulne ki, hova kerult az elem */
    .task-chip {
        padding: 0.1rem 0.45rem;
        border-radius: 4px;
        background: var(--bg-hover);
        color: var(--text-secondary);
        font-size: 0.75rem;
        font-weight: 600;
        white-space: nowrap;
    }

    .manual-chip {
        padding: 0.1rem 0.45rem;
        border-radius: 4px;
        background: var(--bg-hover);
        color: var(--text-secondary);
        font-size: 0.75rem;
        white-space: nowrap;
        font-weight: bold;
    }

    .git-list {
        display: flex;
        flex-direction: column;
        gap: 0.75rem;
    }

    .unmatched-item {
        display: flex;
        flex-direction: column;
        gap: 0.4rem;
        padding: 0.5rem 0.75rem;
        background: var(--bg-hover);
        border-radius: 6px;
        border: 1px solid var(--border-subtle);
        transition: border-color 0.15s;
    }

    .unmatched-item:hover {
        border-color: var(--border-hover);
    }

    .assign-row {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        flex-wrap: wrap;
        padding-top: 0.5rem;
        border-top: 1px solid var(--border-subtle);
    }

    button {
        display: flex;
        align-items: center;
        gap: 0.35rem;
        padding: 0.35rem 0.75rem;
        border-radius: 6px;
        cursor: pointer;
        font-size: 0.85rem;
        border: 1px solid var(--border-hover);
        background: var(--bg-hover);
        color: var(--text-secondary);
        white-space: nowrap;
        transition: background 0.15s, color 0.15s;
    }

    .assign-btn { color: var(--accent-green); border-color: var(--accent-green); }
    .assign-btn:hover { background: var(--accent-green-bg); }
    .assign-btn:disabled { opacity: 0.5; cursor: not-allowed; }

    .empty {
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
</style>