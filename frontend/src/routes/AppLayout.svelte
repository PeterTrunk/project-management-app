<script lang="ts">
    import { onDestroy, onMount } from 'svelte';
    import { signalRService } from '../lib/services/signalRService';
    import { push } from 'svelte-spa-router';
    import { meAsync, resendVerificationAsync, logoutAsync } from '../lib/api/authApi';
    import { login } from '../lib/stores/authStore';
    import { authStore, logout } from '../lib/stores/authStore';
    import { getProjectsAsync } from '../lib/api/projectApi';
    import { projectStore, setProjects, setActiveProject } from '../lib/stores/projectStore';
    import type { ProjectResponse } from '../lib/api/projectApi';
    import { getLabelsAsync } from '../lib/api/labelApi';
    import { setLabels } from '../lib/stores/projectStore';
    import { getMembersAsync } from '../lib/api/teamApi';
    import { setMembers } from '../lib/stores/teamStore';
    import { getIntegrationsAsync } from '../lib/api/integrationApi';
    import { setIntegrations } from '../lib/stores/integrationStore';
    import { setTasks } from '../lib/stores/taskStore';
    import { getTasksAsync } from '../lib/api/taskApi';
    import { setBoards } from '../lib/stores/boardStore';
    import { getBoardsAsync } from '../lib/api/boardApi';
    import { setColumns } from '../lib/stores/boardStore';
    import { getSprintsAsync } from '../lib/api/sprintApi';
    import { setSprints } from '../lib/stores/sprintStore';
    import { getCommitLinksAsync, getPrLinksAsync } from '../lib/api/gitApi';
    import { setGitLinks } from '../lib/stores/gitLinkStore';
    import { getBackfillsAsync } from '../lib/api/gitBackfillApi';
    import { setBackfills } from '../lib/stores/backfillStore';
    import { getProjectAttachmentsAsync } from '../lib/api/attachmentApi';
    import { setAttachments } from '../lib/stores/attachmentStore';

    import NotificationContainer from '../lib/components/NotificationContainer.svelte';
    import { notify } from '../lib/stores/notificationStore';

    import { tokenStore } from '../lib/stores/tokenStore';
    import { scheduleTokenRefresh, cancelTokenRefresh } from '../lib/services/tokenRefreshService';

    import ProjectOverview from '../lib/components/ProjectOverview.svelte';
    import ProjectSettings from '../lib/components/ProjectSettings.svelte';
    import BoardView from '../lib/components/BoardView.svelte';
    import SprintsView from '../lib/components/SprintsView.svelte';
    import TeamView from '../lib/components/TeamView.svelte';
    import TeamResources from '../lib/components/TeamResources.svelte';
    import GitView from '../lib/components/GitView.svelte';
    import StatisticsView from '../lib/components/StatisticsView.svelte';
    import { clearStatistics } from '../lib/stores/statisticsStore';

    import { registerSignalREvents, unregisterSignalREvents } from '../lib/services/signalRClientService';

    import CreateProjectModal from '../lib/components/CreateProjectModal.svelte';
    import UserSettingsModal from '../lib/components/UserSettingsModal.svelte';

    import { 
        LayoutDashboard, Kanban, Timer, Users, ChartNoAxesColumn, 
        FolderOpen, GitBranch, Settings, LogOut, ChevronLeft, 
        ChevronRight, Plus, FileText, User, Archive, ShieldAlert,
        X, Sun, Moon, Mail, WifiOff
    } from 'lucide-svelte';

    //Ideiglenes Theme Váltó Toggle
    import { themeStore } from '../lib/stores/themeStore';
    import { toggleTheme } from '../lib/stores/themeStore';

    let currentTheme = 'dark';
    onDestroy(themeStore.subscribe(t => currentTheme = t));

    let totpBannerDismissed = false;

    let emailBannerDismissed = false;
    let resendSent = false;

    let sidebarCollapsed = false;
    let manuallyToggled = false;

    const SIDEBAR_COLLAPSE_BREAKPOINT = 768;

    function syncSidebarWithWidth() {
        if (!manuallyToggled) {
            sidebarCollapsed = window.innerWidth <= SIDEBAR_COLLAPSE_BREAKPOINT;
        }
    }

    const navItems = [
        { view: 'overview', label: 'Overview', icon: LayoutDashboard },
        { view: 'board', label: 'Board', icon: Kanban },
        { view: 'sprints', label: 'Sprints', icon: Timer },
        { view: 'team', label: 'Team', icon: Users },
        { view: 'statistics', label: 'Statisztika', icon: ChartNoAxesColumn },
        { view: 'teamResources', label: 'Resources', icon: FileText },
        { view: 'git', label: 'Git', icon: GitBranch },
        { view: 'projectSettings', label: 'Beállítások', icon: Settings },
    ];

    let isProjectCreationOpen = false;
    let isUserSettingsOpen = false;
    
    let signalRConnected = false;

    //Kapcsolatvesztés banner állapota
    let connectionLost = false;
    let isReconnecting = false;
    let isResyncing = false;

    //A kapcsolat felépítése és az életciklus hookok bekötése egy helyen,
    //hogy a kezdeti csatlakozás és a kézi újracsatlakozás ne térhessen el egymástól
    async function establishRealtimeAsync(token: string) {
        await signalRService.connect(token);
        registerSignalREvents();
        signalRService.onReconnected(handleReconnected);
        signalRService.onReconnecting(handleReconnecting);
        signalRService.onClosed(handleConnectionClosed);

        //A connect() nem dob, csak jelez - ha nem jött létre a kapcsolat,
        //a banner adja meg az újrapróbálkozás lehetőségét
        connectionLost = !signalRService.isConnected();
    }

    function handleReconnected() {
        connectionLost = false;
        //Az új connectionId miatt a csoport-tagság elveszett, 
        //vissza kell lépni és a szakadás alatt kimaradt változásokat is pótolni kell
        resyncAfterReconnectAsync();
    }

    //A sav mar az UJRAPROBALKOZAS alatt megjelenik, nem csak a vegleges feladas utan.
    //Az ujracsatlakozasi politika ugyanis nem adja fel, tehat egy szakadasnal az `onclose`
    //nem fut le - enelkul a kezi gomb soha nem latszana, pedig epp akkor hasznos, amikor a
    //felhasznalo nem akar varni a kovetkezo kiserletre.
    function handleReconnecting() {
        connectionLost = true;
    }

    function handleConnectionClosed() {
        connectionLost = true;
    }

    async function handleManualReconnect() {
        if (isReconnecting) return;
        isReconnecting = true;

        try {
            await signalRService.disconnect();
            await establishRealtimeAsync(tokenStore.get() ?? $authStore.token ?? '');

            if (!signalRService.isConnected()) return;

            await resyncAfterReconnectAsync();
        } finally {
            isReconnecting = false;
        }
    }

    onDestroy(authStore.subscribe(async (state) => {
        if (state.token && !signalRConnected) {
            signalRConnected = true;
            await establishRealtimeAsync(state.token);
        }

        //TOTP banner dismissed állapot frissítése user váltáskor
        if (state.user?.userId) {
            totpBannerDismissed = localStorage.getItem(
                `totpBannerDismissed_${state.user.userId}`
            ) === 'true';
        }
        
        //Emailverify dismissed banner dismissed állapot frissítése user váltáskor
        if (state.user?.userId) {
            totpBannerDismissed = localStorage.getItem(`totpBannerDismissed_${state.user.userId}`) === 'true';
            emailBannerDismissed = localStorage.getItem(`emailBannerDismissed_${state.user.userId}`) === 'true';
        }
    }));

    function dismissTotpBanner() {
        totpBannerDismissed = true;
        const userId = $authStore.user?.userId;
        if (userId) {
            localStorage.setItem(`totpBannerDismissed_${userId}`, 'true');
        }
    }

    function dismissEmailBanner() {
        emailBannerDismissed = true;
        const userId = $authStore.user?.userId;
        if (userId) {
            localStorage.setItem(`emailBannerDismissed_${userId}`, 'true');
        }
    }

    async function handleResendVerification() {
        try {
            await resendVerificationAsync($authStore.user?.email ?? '');
            resendSent = true;
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba az email újraküldésekor!');
        }
    }
    
    onDestroy(async () => {
        unregisterSignalREvents();
        await signalRService.disconnect();
        window.removeEventListener('resize', syncSidebarWithWidth);
    });

    async function loadCurrentUser() {
        try {
            const user = await meAsync();
            const currentToken = tokenStore.get() ?? '';
            login(
                currentToken,
                {
                    userId: user.userId,
                    email: user.email,
                    displayName: user.displayName,
                    isTotpEnabled: user.isTotpEnabled ?? false,
                    isEmailVerified: user.isEmailVerified ?? false
                }
            );
            scheduleTokenRefresh();
        } catch (e) {
            // token lejárt, az interceptor kezeli
        }
    }

    // authStore-ból kinyerjük a user adatokat
    let displayName = '';
    onDestroy(authStore.subscribe(state => {
        displayName = state.user?.displayName ?? '';
    }));

    async function handleLogout() {
        unregisterSignalREvents();
        await signalRService.disconnect();
        signalRConnected = false;
        connectionLost = false;
        cancelTokenRefresh();
        clearStatistics(); //A statisztika pillanatképe a nézetváltásokat éli túl, a felhasználóváltást nem
        logout();
        await logoutAsync();
        push('/');
    }

    //Jelszóváltás és 2FA módosítás után a szerver minden refresh tokent visszavon,
    //így a kliensnek is rendesen le kell bontania a munkamenetet
    async function handleSessionInvalidated(event: CustomEvent<{ reason: string }>) {
        isUserSettingsOpen = false;
        notify.success(event.detail.reason);
        await handleLogout();
    }

    let projects: ProjectResponse[] = [];
    let activeProject: ProjectResponse | null = null;
    let currentProjectId = '';

    // Párhuzamos initial load - projektváltáskor és újracsatlakozás utáni resync során is ez fut
    //A pufferelés a TELJES Promise.all-t veszi körül, nem az egyes .then-eket: különben egy
    //közben érkező esemény a feladatok után, de a boardok előtt játszódna vissza.
    async function loadProjectData(projectId: string) {
        return signalRService.withEventBuffer(() => loadProjectDataCoreAsync(projectId));
    }

    async function loadProjectDataCoreAsync(projectId: string) {
        try {
            await Promise.all([
                getTasksAsync(projectId, undefined, undefined, 'initial')
                    .then(tasks => setTasks(tasks)),
                getSprintsAsync(projectId, 'initial')
                    .then(sprints => setSprints(sprints)),
                getBoardsAsync(projectId, 'initial')
                    .then(boards => {
                        setBoards(boards);
                        //Oszlopok kinyerése a board response-ból,
                        //initial-load miatt már máshogy kezeljük az oszlopokat (már a getBoards adja az oszlopokat)
                        const columns = boards.flatMap(b => b.columns ?? []);
                        setColumns(columns);
                    }),
                getLabelsAsync(projectId)
                    .then(labels => setLabels(labels)),
                getMembersAsync(projectId)
                    .then(members => setMembers(members)),
                getIntegrationsAsync(projectId)
                    .then(integrations => setIntegrations(integrations)),
                //A git hivatkozások a projekt betöltésével jönnek, nem a git nézet
                //megnyitásakor. Az ár két kérés akkor is, ha a felhasználó nem nyitja meg azt a
                //nézetet - de a hét másikkal PÁRHUZAMOS, és csak hivatkozásokat ad vissza, nem
                //feladatgráfot. Cserébe a részletnézet is innen olvas, tehát egyetlen
                //gyorsítótár marad, és a git nézet megnyitása nem tölt.
                Promise.all([getCommitLinksAsync(projectId), getPrLinksAsync(projectId)])
                    .then(([commits, prs]) => setGitLinks(commits, prs)),
                //A hiányos pushok ugyanezen a megfontoláson: a lista rövid (jellemzően üres),
                //a többivel PÁRHUZAMOS, és utána az események tartják frissen - tehát a git
                //nézet megnyitása ettől sem tölt.
                getBackfillsAsync(projectId)
                    .then(backfills => setBackfills(backfills)),
                //A projekt MINDEN csatolmánya, a feladatokhoz tartozókkal együtt - egy
                //lekérésben. A korábbi út a projekt-szintűeket külön kérte, a feladatokhoz
                //tartozókat pedig a teljes feladatgráfból szedte ki, és ezt minden
                //csatolmány-eseményre újra.
                getProjectAttachmentsAsync(projectId)
                    .then(attachments => setAttachments(attachments))
            ]);
        } catch (e: any) {
            notify.error(e.response?.data ?? e.message ?? 'Hiba a projekt adatainak betöltésekor!');
        }
    }

    //Újracsatlakozás után a szerveroldali csoport-tagság elveszett, és a szakadás
    //alatt érkezett események is kimaradtak - ezért visszalépünk a csoportba,
    //majd a projekt teljes állapotát újratöltjük
    async function resyncAfterReconnectAsync() {
        if (isResyncing) return;
        isResyncing = true;

        //A pufferelés a csoportba való visszalépéstől a teljes állapot betöltéséig tart.
        //
        //EZ A LÉNYEGI PONT: a `joinProject` UTÁN már jönnek az események, a lekérdezések
        //pillanatképe viszont régebbi lehet náluk, és később ér be - vagyis a betöltés
        //felülírná a közben alkalmazott friss módosítást. A beágyazott `loadProjects` és
        //`loadProjectData` szintén pufferel; a puffer mélységet számol, tehát a kiürítés
        //ennek a hatókörnek a végén történik, egyszer.
        try {
            await signalRService.withEventBuffer(() => resyncCoreAsync());
        } finally {
            isResyncing = false;
        }
    }

    async function resyncCoreAsync() {
        const projectId = currentProjectId;

        if (projectId) {
            try {
                await signalRService.joinProject(projectId);
            } catch {
                //Ha a hub elutasít (pl. közben kikerültünk a projektből),
                //a projektlista frissítése deríti ki a pontos okot
            }
        }

        await loadProjects();

        if (projectId) {
            if (!projects.some(p => p.id === projectId)) {
                setActiveProject(null);
                currentProjectId = '';
                notify.warning('A projekt közben megszűnt, vagy kikerültél belőle!');
                return;
            }

            await loadProjectData(projectId);
        }

        notify.success('Kapcsolat helyreállt, az adatok frissültek!');
    }

    // projectStore figyelése
    onDestroy(projectStore.subscribe(state => {
        projects = state.projects;
        activeProject = state.activeProject;

        if (state.activeProject?.id && state.activeProject.id !== currentProjectId) {
            currentProjectId = state.activeProject.id;
            activeView = 'overview';

            signalRService.joinProject(state.activeProject.id)
                .catch((e: any) => notify.error(e.response?.data ?? e.message ?? 'Hiba a projekthez csatlakozáskor!'));

            loadProjectData(state.activeProject.id);
        }
    }));

    // Oldal betöltésekor lekéri a projekteket
    async function loadProjects() {
        return signalRService.withEventBuffer(async () => {
            try {
                const data = await getProjectsAsync();
                setProjects(data);
            } catch (e: any) {
                notify.error(e.response?.data ?? e.message ?? 'Hiba a projektek lekérésekor!');
            }
        });
    }

    onMount(async () => {
        syncSidebarWithWidth();
        window.addEventListener('resize', syncSidebarWithWidth);

        await loadCurrentUser();
        loadProjects();
    });

    let activeView = 'overview';
</script>

<div class="app-container">
    <!-- Bal oldal -->
    <aside class="sidebar" class:collapsed={sidebarCollapsed}>
        <!-- Collapse gomb -->
        <button
            class="collapse-btn"
            on:click={() => {
                sidebarCollapsed = !sidebarCollapsed;
                manuallyToggled = true;
            }}
        >
            {#if sidebarCollapsed}
                <ChevronRight size={18} />
            {:else}
                <ChevronLeft size={18} />
            {/if}
        </button>

        <!-- Projektek -->
        <div class="sidebar-projects">
            {#if !sidebarCollapsed}
                <h2>Projektek</h2>
            {/if}
            {#each projects as project}
                <button 
                    class="project-btn"
                    class:active={activeProject?.id === project.id}
                    on:click={() => setActiveProject(project)}
                    title={project.name}
                >
                    <FolderOpen size={18} />
                    {#if !sidebarCollapsed}
                        <span class="truncate">{project.name}</span>
                    {/if}
                </button>
            {/each}
            {#if projects.length === 0 && !sidebarCollapsed}
                <p class="empty">Nincs még projekt!</p>
            {/if}
            <button 
                class="new-project-btn"
                on:click={() => isProjectCreationOpen = true}
                title="Új projekt"
            >
                <Plus size={18} />
                {#if !sidebarCollapsed}
                    <span>Új projekt</span>
                {/if}
            </button>
            <!-- Notif teszt gombok
            <div style="display:flex; flex-direction:column; gap:0.25rem; margin-bottom:0.5rem;">
                <button on:click={() => notify.success('Siker!')}>Success</button>
                <button on:click={() => notify.error('Hiba!')}>Error</button>
                <button on:click={() => notify.warning('Figyelem!')}>Warning</button>
                <button on:click={() => notify.info('Info!')}>Info</button>
            </div>
            -->
        </div>

        <!-- User info -->
        <div class="sidebar-user">
            {#if !sidebarCollapsed}
                <div class="username">
                    <User size={16} />
                    {#if !sidebarCollapsed}
                        <span class="truncate">{displayName}</span>
                    {/if}
                </div>
            {/if}
            <button 
                class="icon-btn"
                on:click={() => isUserSettingsOpen = true}
                title="Profil"
            >
                <Settings size={18} />
                {#if !sidebarCollapsed}
                    <span>Profil</span>
                {/if}
            </button>
            <button 
                class="icon-btn logout-btn"
                on:click={handleLogout}
                title="Kijelentkezés"
            >
                <LogOut size={18} />
                {#if !sidebarCollapsed}
                    <span>Kijelentkezés</span>
                {/if}
            </button>
            <!-- sidebar-user részbe: -->
            <button class="icon-btn" on:click={toggleTheme} title="Téma váltás">
                {#if currentTheme === 'dark'}
                    <Sun size={18} />
                    {#if !sidebarCollapsed}
                        <span>Light mód</span>
                    {/if}
                {:else}
                    <Moon size={18} />
                    {#if !sidebarCollapsed}
                        <span>Dark mód</span>
                    {/if}
                {/if}
            </button>
        </div>
    </aside>

    <!-- Jobb oldal -->
    <div class="main">
        <!-- Navbar -->
        <nav class="topbar">
            {#each navItems as item}
                <button
                    class="nav-btn"
                    class:active={activeView === item.view}
                    on:click={() => activeView = item.view}
                    title={item.label}
                >
                    <svelte:component this={item.icon} size={18} />
                    <span class="nav-label" class:hidden={sidebarCollapsed}>{item.label}</span>
                </button>
            {/each}
        </nav>

         <!-- Bannerek -->
        {#if connectionLost}
            <div class="connection-banner">
                <WifiOff size={16} />
                <span>Megszakadt a kapcsolat a szerverrel, a valós idejű frissítések nem működnek!</span>
                <button
                    class="connection-banner-retry"
                    on:click={handleManualReconnect}
                    disabled={isReconnecting}>
                    {isReconnecting ? 'Csatlakozás...' : 'Újracsatlakozás'}
                </button>
            </div>
        {/if}

        {#if activeProject?.isArchived}
            <div class="archived-banner">
                <Archive size={16} />
                <span>Ez a projekt archivált, csak olvasható hozzáférés!</span>
            </div>
        {/if}

        {#if !$authStore.user?.isTotpEnabled && !totpBannerDismissed}
            <div class="totp-banner">
                <ShieldAlert size={16} />
                <span>Javasoljuk a kétfaktoros hitelesítés beállítását a biztonságod érdekében!</span>
                <button class="totp-banner-settings" on:click={() => isUserSettingsOpen = true}>
                    Beállítás
                </button>
                <button class="totp-banner-close" on:click={dismissTotpBanner}>
                    <X size={14} />
                </button>
            </div>
        {/if}

        {#if !$authStore.user?.isEmailVerified && !emailBannerDismissed}
            <div class="email-banner">
                <Mail size={16} />
                <span>Erősítsd meg az email címed a teljes hozzáféréshez!</span>
                <button 
                    class="email-banner-resend" 
                    on:click={handleResendVerification}
                    disabled={resendSent}>
                    {resendSent ? 'Elküldve!' : 'Újraküldés'}
                </button>
                <button class="email-banner-close" on:click={dismissEmailBanner}>
                    <X size={14} />
                </button>
            </div>
        {/if}

        <!-- Dinamikus tartalom -->
        <div 
            class="content"
            class:scrollable={activeView !== 'board'}
            class:no-padding={activeView === 'board' || 
                activeView === 'sprints' || activeView === 'teamResources' || 
                activeView === 'git' || activeView === 'statistics'}
        >
            {#if activeProject}
                {#if activeView === 'overview'}
                    <ProjectOverview project={activeProject} />
                {:else if activeView === 'board'}
                    <BoardView/>
                {:else if activeView === 'sprints'}
                    <SprintsView projectId={activeProject.id} />
                {:else if activeView === 'team'}
                    <TeamView projectId={activeProject.id} />
                {:else if activeView === 'git'}
                    <GitView projectId={activeProject.id} />
                {:else if activeView === 'statistics'}
                    <StatisticsView projectId={activeProject.id} />
                {:else if activeView === 'teamResources'}
                    <TeamResources projectId={activeProject.id} />
                {:else if activeView === 'projectSettings'}
                    <ProjectSettings project={activeProject} />
                {/if}
            {:else}
                <div class="no-project">
                    <FolderOpen size={48} color="var(--text-muted)" />
                    <p>Válassz egy projektet a bal oldali listából!</p>
                    <button class="new-project-btn" on:click={() => isProjectCreationOpen = true}>
                        <Plus size={18} />
                        <span>Új projekt létrehozása</span>
                    </button>
                </div>
            {/if}
        </div>
    </div>
</div>

<NotificationContainer />

<!--Modals-->
{#if isProjectCreationOpen}
<CreateProjectModal 
    bind:isProjectCreationOpen={isProjectCreationOpen}
    onClose={loadProjects}
/>
{/if}
{#if isUserSettingsOpen}
<UserSettingsModal
    bind:isUserSettingsOpen={isUserSettingsOpen}
    on:sessionInvalidated={handleSessionInvalidated}
/>
{/if}

<style>
    :global(body){
        margin: 0;
        padding: 0;
        background: var(--bg-primary);
    }

    :global(html) {
        margin: 0;
        padding: 0;
    }

    :global(#app) {
        margin: 0;
        padding: 0;
        height: 100vh;
        width: 100vw;
    }

    :global(*, *::before, *::after) {
        box-sizing: border-box;
        margin: 0;
        padding: 0;
    }

    :global(body) {
        overflow: hidden;
    }

    .app-container {
        display: flex;
        height: 100vh;
        width: 100vw;
    }

    .sidebar {
        overflow: visible;
        width: 220px;
        min-width: 220px;
        height: 100vh;
        display: flex;
        flex-direction: column;
        justify-content: space-between;
        background: var(--bg-secondary);
        padding: 1rem 0.75rem;
        border-right: 1px solid var(--border);
        transition: width 0.2s ease, min-width 0.2s ease;
        position: relative;
    }

    .sidebar.collapsed {
        width: 60px;
        min-width: 60px;
        padding: 1rem 0.5rem;
    }

    .collapse-btn {
        position: absolute;
        top: 0.75rem;
        right: -12px;
        width: 24px;
        height: 24px;
        border-radius: 50%;
        background: var(--bg-card);
        border: 1px solid var(--border);
        color: var(--text-secondary);
        display: flex;
        align-items: center;
        justify-content: center;
        cursor: pointer;
        padding: 0;
        z-index: 10;
    }

    .collapse-btn:hover {
        background: var(--bg-hover);
        color: var(--text-primary);
    }

    .sidebar-projects {
        display: flex;
        padding: 0.3rem 0.25rem 0;
        flex-direction: column;
        gap: 0.25rem;
        flex: 1;
        overflow-x: hidden;
        overflow-y: auto;
    }

    .sidebar-projects h2 {
        font-size: 0.75rem;
        color: var(--text-muted);
        text-transform: uppercase;
        letter-spacing: 0.08em;
        margin-bottom: 0.5rem;
        padding: 0 0.25rem;
    }

    .project-btn {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        padding: 0.5rem 0.5rem;
        border-radius: 6px;
        border: none;
        background: transparent;
        color: var(--text-secondary);
        cursor: pointer;
        width: 100%;
        text-align: left;
        font-size: 0.9rem;
        transition: background 0.15s, color 0.15s;
        white-space: nowrap;
        overflow: hidden;
        
    }

    .project-btn:hover {
        background: var(--bg-hover);
        color: var(--text-primary);
    }

    .project-btn.active {
        background: var(--accent-blue-bg);
        color: var(--accent-blue);
    }

    .new-project-btn {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        padding: 0.5rem 0.5rem;
        border-radius: 6px;
        border: 1px dashed var(--border-hover);
        background: transparent;
        color: var(--text-muted);
        cursor: pointer;
        width: 100%;
        text-align: left;
        font-size: 0.85rem;
        margin-top: 0.25rem;
        transition: background 0.15s, color 0.15s;
    }

    .new-project-btn:hover {
        background: var(--bg-hover);
        color: var(--text-primary);
        border-color: var(--text-secondary);
    }

    .sidebar-user {
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
        padding-top: 0.75rem;
        border-top: 1px solid var(--border);
        flex-shrink: 0;
    }

    .username {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        font-size: 0.8rem;
        color: var(--text-secondary);
        padding: 0.25rem 0.75rem;
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
    }

    .icon-btn {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        padding: 0.5rem 0.75rem;
        border-radius: 6px;
        border: none;
        background: transparent;
        color: var(--text-secondary);
        cursor: pointer;
        width: 100%;
        text-align: left;
        font-size: 0.85rem;
        transition: background 0.15s, color 0.15s;
    }

    .icon-btn:hover {
        background: var(--bg-hover);
        color: var(--text-primary);
    }

    .logout-btn:hover {
        color: var(--accent-red);
    }

    .main {
        flex: 1;
        display: flex;
        flex-direction: column;
        height: 100vh;
        min-width: 0;
    }

    .topbar {
        height: 48px;
        display: flex;
        align-items: center;
        gap: 0.25rem;
        padding: 0 0.75rem;
        background: var(--bg-secondary);
        border-bottom: 1px solid var(--border);
        overflow-x: auto;
        flex-shrink: 0;
    }

    .nav-btn {
        display: flex;
        align-items: center;
        gap: 0.4rem;
        padding: 0.4rem 0.75rem;
        border-radius: 6px;
        border: none;
        background: transparent;
        color: var(--text-secondary);
        cursor: pointer;
        font-size: 0.85rem;
        white-space: nowrap;
        transition: background 0.15s, color 0.15s;
    }

    .nav-btn:hover {
        background: var(--bg-hover);
        color: var(--text-primary);
    }

    .nav-btn.active {
        background: var(--accent-blue-bg);
        color: var(--accent-blue);
    }

    .content {
        flex: 1;
        overflow: hidden;
        padding: 0;
        display: flex;
        flex-direction: column;
        min-width: 0;
    }

    .content.scrollable {
        overflow-y: auto;
        padding: var(--content-padding);
    }

    .content.no-padding {
        padding: 0;
        gap: 0;
    }

    .no-project {
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        gap: 1rem;
        height: 100%;
        color: var(--text-muted);
    }

    .empty {
        font-size: 0.8rem;
        color: var(--text-muted);
        padding: 0.25rem 0.75rem;
    }

    @media (max-width: 1366px) {
        .sidebar {
            width: 180px;
            min-width: 180px;
        }

        .nav-label {
            font-size: 0.8rem;
        }
    }

    @media (max-width: 425px) {
        .sidebar:not(.collapsed) {
            position: fixed;
            inset: 0;
            width: 100%;
            min-width: 100%;
            height: 100vh;
            z-index: 200;
        }

        .sidebar:not(.collapsed) .collapse-btn {
            right: 0.75rem;
        }
    }
    
    .nav-label.hidden {
        display: none;
    }

    .connection-banner {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        padding: 0.4rem 1rem;
        background: var(--accent-red-bg);
        color: var(--accent-red);
        font-size: 0.85rem;
        border-bottom: 1px solid var(--accent-red);
        flex-shrink: 0;
        flex-wrap: wrap;
    }

    .connection-banner-retry {
        margin-left: 0.5rem;
        background: transparent;
        border: 1px solid var(--accent-red);
        color: var(--accent-red);
        border-radius: 4px;
        padding: 0.1rem 0.5rem;
        cursor: pointer;
        font-size: 0.8rem;
    }

    .connection-banner-retry:hover:not(:disabled) {
        opacity: 0.8;
    }

    .connection-banner-retry:disabled {
        opacity: 0.5;
        cursor: not-allowed;
    }

    .archived-banner {
        display: flex;
        align-items: center;
        justify-content: center;
        gap: 0.5rem;
        padding: 0.4rem 1rem;
        background: var(--accent-yellow-bg);
        color: var(--accent-yellow);
        font-size: 0.85rem;
        border-bottom: 1px solid var(--accent-yellow);
        flex-shrink: 0;
        flex-wrap: wrap;
    }

    .totp-banner {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        padding: 0.4rem 1rem;
        background: var(--accent-yellow-bg);
        color: var(--accent-yellow);
        font-size: 0.85rem;
        border-bottom: 1px solid var(--accent-yellow);
        flex-shrink: 0;
        flex-wrap: wrap;
    }

    .totp-banner-settings {
        margin-left: 0.5rem;
        background: transparent;
        border: 1px solid var(--accent-yellow);
        color: var(--accent-yellow);
        border-radius: 4px;
        padding: 0.1rem 0.5rem;
        cursor: pointer;
        font-size: 0.8rem;
    }

    .totp-banner-settings:hover {
        background: var(--accent-yellow-bg);
        opacity: 0.8;
    }

    .totp-banner-close {
        margin-left: auto;
        background: transparent;
        border: none;
        color: var(--accent-yellow);
        cursor: pointer;
        display: flex;
        align-items: center;
        padding: 0.1rem;
    }

    .totp-banner-close:hover {
        opacity: 0.7;
    }

    .email-banner {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        padding: 0.4rem 1rem;
        background: var(--accent-blue-bg);
        color: var(--accent-blue);
        font-size: 0.85rem;
        border-bottom: 1px solid var(--accent-blue);
        flex-shrink: 0;
        flex-wrap: wrap;
    }

    .email-banner-resend {
        margin-left: 0.5rem;
        background: transparent;
        border: 1px solid var(--accent-blue);
        color: var(--accent-blue);
        border-radius: 4px;
        padding: 0.1rem 0.5rem;
        cursor: pointer;
        font-size: 0.8rem;
    }

    .email-banner-resend:hover {
        opacity: 0.8;
    }

    .email-banner-close {
        margin-left: auto;
        background: transparent;
        border: none;
        color: var(--accent-blue);
        cursor: pointer;
        display: flex;
        align-items: center;
        padding: 0.1rem;
    }

    .email-banner-close:hover {
        opacity: 0.7;
    }
</style>