<script lang="ts">
    import type { TaskResponse } from '../api/taskApi';
    import LabelCard from './LabelCard.svelte';
    import TaskGitBadges from './TaskGitBadges.svelte';
    import { projectStore } from '../stores/projectStore';
    import type { LabelResponse } from '../api/labelApi';
    import { teamStore } from '../stores/teamStore';
    import type { MemberResponse } from '../api/teamApi';
    import { notify } from '../stores/notificationStore';
    import { onDestroy } from 'svelte';

    import { Check, Copy } from 'lucide-svelte';

    let allLabels: LabelResponse[] = [];
    onDestroy(projectStore.subscribe(state => {
        allLabels = state.labels;
    }));

    let members: MemberResponse[] = [];
    onDestroy(teamStore.subscribe(state => {
        members = state.members;
    }));

    export let task: TaskResponse;
    export let onClick: (task: TaskResponse) => void = () => {};

    $: assignees = task.assigneeIds
        .map(id => members.find(m => m.userId === id))
        .filter(m => m !== undefined) as MemberResponse[];

    $: isOverdue = task.dueDate != null 
        && new Date(task.dueDate) < new Date() 
        && task.completedAt == null;

    // 1 napon belül
    $: isDueSoon = task.dueDate != null 
        && !isOverdue
        && task.completedAt == null
        && (new Date(task.dueDate).getTime() - new Date().getTime()) < 1 * 24 * 60 * 60 * 1000; 

    $: isCompleted = task.completedAt != null;

    //A kulcs másolása: a commit üzenetébe és a PR címébe kerül, ezért szükséges UX (git illesztés ebből dolgozik)
    let copied = false;
    let copiedTimer: ReturnType<typeof setTimeout> | undefined;

    async function copyTaskKey() {
        try {
            await navigator.clipboard.writeText(task.taskKey);
        } catch {
            //A vágólap nem biztonságos környezetben (http, nem localhost) 
            //vagy megtagadott engedélynél nem érhető el
            notify.error('Nem sikerült a vágólapra másolni!');
            return;
        }

        copied = true;
        notify.success(`${task.taskKey} a vágólapra másolva!`);

        clearTimeout(copiedTimer);
        copiedTimer = setTimeout(() => copied = false, 1500);
    }

    onDestroy(() => clearTimeout(copiedTimer));
</script>

<div 
    class="task-card card-overflow-hidden" 
    class:overdue={isOverdue} 
    class:due-soon={isDueSoon}
    class:completed={isCompleted}
    on:click={() => onClick(task)}
    on:keydown={(e) => e.key === 'Enter' && onClick(task)}
    role="button"
    tabindex="0"
    >
    <div class="task-header">
        <!-- A kulcson a hover esetében a helyén másológomb jelenik meg. 
             A kattintás nem jut el a kártyáig, különben a másolás a TaskDetailsModal-t is megnyitná. -->
        <div class="task-key-slot" class:copied>
            <p class="task-key">{task.taskKey}</p>
            <button
                type="button"
                class="copy-key-btn"
                title="Kulcs másolása"
                aria-label="{task.taskKey} másolása"
                on:click|stopPropagation={copyTaskKey}
                on:keydown|stopPropagation
            >
                {#if copied}
                    <Check size={12} /> Másolva
                {:else}
                    <Copy size={12} /> Másolás
                {/if}
            </button>
        </div>
        {#if task.priority === 'high' || task.priority === 'critical'}
            <span class="priority priority-{task.priority}">{task.priority}</span>
        {/if}
    </div>
    <p class="task-title">{task.title}</p>
    {#if task.labelIds.length > 0}
        <div class="labels-row">
            <!-- {console.log(JSON.stringify(task.labelIds))} -->    
            {#each task.labelIds as labelId (labelId)}
                {@const label = allLabels.find(l => l.id === labelId)}
                {#if label}
                    <LabelCard {label} showDelete={false} small={true} />
                {/if}
            {/each}
        </div>
    {/if}
    {#if assignees.length > 0}
        <div class="assignees-row">
            {#each assignees as member}
                <span class="assignee-badge" title={member.displayName}>
                    {member.displayName.split(' ').map(n => n[0]).join('').toUpperCase().slice(0, 2)}
                </span>
            {/each}
        </div>
    {/if}
    {#if task.dueDate}
        <span class="due-date" class:overdue={isOverdue} class:due-soon={isDueSoon}>
            {new Date(task.dueDate).toLocaleString('hu-HU', { year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit' })}
        </span>
    {/if}
    {#if isCompleted}
        <span class="completed-badge"><Check size={12} /> Kész</span>
    {/if}
    
    <TaskGitBadges
        taskId={task.id}
        {isCompleted}
        isClosed={task.closedAt != null}
        isInProjectBacklog={task.sprintId == null} 
    />
</div>

<style>
    .task-card {
        background: var(--bg-hover);
        border-radius: 1px;
        padding: 0.75rem;
        margin: 0.5rem;
        border: 1px solid var(--border-subtle);
        cursor: pointer;
        display: flex;
        flex-direction: column;
        gap: 0.25rem;
        transition: border-color 0.15s;

    }

    .task-card:hover {
        border-color: var(--border-hover);
    }

    .task-header {
        display: flex;
        justify-content: space-between;
        align-items: center;
    }

    .task-key {
        font-size: 0.75rem;
        color: var(--text-muted);
    }

    /* Kulcs másolása */
    .task-key-slot {
        position: relative;
        display: flex;
        align-items: center;
    }

    /* A gomb a kulcs helyén áll, alapból láthatatlanul és kattinthatatlanul. 
       Nem display: none, mert úgy Tab-bal sem lehetne elérni. */
    .copy-key-btn {
        position: absolute;
        left: 0;
        top: 50%;
        transform: translateY(-50%);
        display: flex;
        opacity: 0;
        pointer-events: none;
        align-items: center;
        gap: 0.25rem;
        padding: 0.1rem 0.35rem;
        border: 1px solid var(--border-hover);
        border-radius: 4px;
        background: var(--bg-secondary);
        color: var(--text-secondary);
        font-size: 0.7rem;
        white-space: nowrap;
        cursor: pointer;
    }

    .copy-key-btn:hover {
        color: var(--text-primary);
    }

    .task-key-slot.copied .copy-key-btn {
        color: var(--accent-green);
        border-color: var(--accent-green);
    }

    /* A billentyűzetes fókusz megjeleníti, és a pipa a sikeres másolás után kint marad.
       Nem :focus-within: kattintás után a gomb fókuszban marad, és a "Másolva" lejárta után
       a gomb állna a kulcs helyén akkor is, ha az egér már elment. 
       A :focus-visible csak billentyűzetes fókusznál teljesül, egérkattintásnál nem. */
    .task-key-slot:has(.copy-key-btn:focus-visible) .copy-key-btn,
    .task-key-slot.copied .copy-key-btn {
        opacity: 1;
        pointer-events: auto;
    }

    .task-key-slot:has(.copy-key-btn:focus-visible) .task-key,
    .task-key-slot.copied .task-key {
        visibility: hidden;
    }

    /* Egérrel a hover is. Érintőképernyőn nincs hover: ott a kulcsra koppintás a kártyát nyitja. */
    @media (hover: hover) {
        .task-key-slot:hover .copy-key-btn {
            opacity: 1;
            pointer-events: auto;
        }

        .task-key-slot:hover .task-key {
            visibility: hidden;
        }
    }

    .task-title {
        font-size: 0.9rem;
        color: var(--text-primary);
        overflow-wrap: break-word;
    }

    .due-date {
        font-size: 0.75rem;
        color: var(--text-muted);
        font-weight: bold;
    }

    .due-date.overdue  { color: var(--accent-red); }
    .due-date.due-soon { color: var(--accent-yellow); }

    .labels-row {
        display: flex;
        flex-wrap: wrap;
        gap: 0.25rem;
        margin-top: 0.25rem;
    }

    .assignees-row {
        display: flex;
        flex-wrap: wrap;
        gap: 0.25rem;
        margin-top: 0.25rem;
    }

    .assignee-badge {
        width: 28px;
        height: 28px;
        border-radius: 50%;
        background: var(--accent-blue-bg);
        color: var(--accent-blue);
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 0.75rem;
        font-weight: bold;
    }

    .task-card.overdue   { border-left: 3px solid var(--accent-red); }
    .task-card.due-soon  { border-left: 3px solid var(--accent-yellow); }
    .task-card.completed { border-left: 3px solid var(--accent-green); }

    .priority {
        padding: 0.15rem 0.5rem;
        border-radius: 4px;
        font-size: 0.75rem;
        font-weight: 500;
        text-transform: uppercase;
    }

    .priority-high     { background: var(--accent-red-bg);    color: var(--accent-yellow); }
    .priority-critical { background: var(--accent-red-bg);    color: var(--accent-red); }

    .completed-badge {
        display: flex;
        align-items: center;
        gap: 0.25rem;
        font-size: 0.75rem;
        color: var(--accent-green);
        font-weight: bold;
    }
</style>