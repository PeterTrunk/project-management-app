<script lang="ts">
    import { onMount, onDestroy } from 'svelte';
    import { boardStore } from '../stores/boardStore';
    import { createBoardAsync } from '../api/boardApi';
    import type { BoardResponse } from '../api/boardApi';
    import type { ProjectResponse } from '../api/projectApi';

    import { notify } from '../stores/notificationStore';
    
    import { X } from 'lucide-svelte';

    export let onClose: () => void = () => {};
    export let isBoardCreationOpen = false;
    export let projectId: string;
    export let activeProject: ProjectResponse;

    let modalRef: HTMLElement;

    onMount(() => {
        modalRef?.focus();
    });

    function closeModal() {
        isBoardCreationOpen = false;
        onClose();
    }
    
    let boards: BoardResponse[];
    let currentDefaultBoard: BoardResponse | null = null;
    onDestroy(boardStore.subscribe(state => {
        boards = state.boards;
        currentDefaultBoard = state.boards.find(b => b.isDefault) ?? null;
    }));
    
    let name: string = '';
    let description: string = '';
    let isDefault:boolean = false;

    let error = '';
    let success = '';
    
    async function handleCreateBoard() {
        error = '';
        success = '';
        try {
            await createBoardAsync(projectId, { name, description, isDefault });
            const button = document.getElementById('create') as HTMLButtonElement;
            button.disabled = true;
            success = 'Board létrehozva!';
            notify.success('Board létrehozva!');
        } catch (e: any) {
            const message = e.response?.data ?? e.message ?? 'Hiba történt a board létrehozásakor!';
            error = message;
            notify.error(message);
        }
    }
</script>

<div class="modal-overlay" on:click|self={closeModal}
    bind:this={modalRef}
    on:keydown={(e) => e.key === 'Escape' && closeModal()}
    role="dialog"
    aria-modal="true"
    tabindex="-1"
    >
    <div class="modal-content">
        <button class="close-btn" type="button" on:click={closeModal}>
            <X size={16} />
        </button>
        <form on:submit|preventDefault={handleCreateBoard}>
            <h1>Új Board Létrehozás {activeProject.name}-hoz</h1>
            <label>Új board neve:
                <input type="text" placeholder="Board Név" bind:value={name}>
            </label>
            <label> Új board leírása:
                <textarea placeholder="Board Leírása (Opcionális)" bind:value={description}></textarea>
            </label>
            <label>
                Legyen alapvető board? <input type="checkbox" bind:checked={isDefault}>
            </label>
            <label>Jelenlegi alapvető board 
                <span>{currentDefaultBoard ? currentDefaultBoard.name : 'Nincs alapvető board!'}</span>
                <button style="visibility: hidden;">Dummy</button>
            </label>
            {#if error}
                <p id="failed">{error}</p>
            {/if}
            {#if success}
                <p id="success">{success}</p>
            {/if}
            <button type="submit" id="create">Létrehozás</button>
        </form>
    </div>
</div>
    
<style>
    .modal-overlay {
        position: fixed;
        top: 0;
        left: 0;
        width: 100%;
        height: 100%;
        background: var(--shadow);
        display: flex;
        justify-content: center;
        align-items: center;
        z-index: 1000;
    }

    .modal-content {
        background: var(--bg-card);
        border: 1px solid var(--border);
        padding: 2rem;
        border-radius: 8px;
        width: 500px;
        max-width: 95vw;
        display: flex;
        flex-direction: column;
        gap: 1rem;
        position: relative;
    }

    @media (max-width: 480px) {
        .modal-content {
            padding: var(--card-padding);
        }
    }

    form {
        display: flex;
        flex-direction: column;
        gap: 1rem;
    }

    input[type="text"],
    textarea {
        background: var(--bg-input);
        border: 1px solid var(--border-hover);
        border-radius: 6px;
        color: var(--text-primary);
        padding: 0.5rem;
        font-size: 1rem;
        width: 100%;
    }

    input[type="text"]:focus,
    textarea:focus {
        outline: none;
        border-color: var(--accent-blue);
    }

    span {
        font-weight: bold;
        color: var(--accent-blue);
        word-break: break-word;
    }

    button {
        padding: 0.5rem 1rem;
        border-radius: 6px;
        cursor: pointer;
        width: fit-content;
        align-self: center;
    }

    button[type="submit"] {
        display: flex;
        align-items: center;
        gap: 0.4rem;
        background: var(--accent-blue-bg);
        border: 1px solid var(--accent-blue);
        color: var(--accent-blue);
        font-size: 0.9rem;
        transition: background 0.15s;
    }

    button[type="submit"]:hover {
        background: var(--accent-blue);
        color: #fff;
    }

    .close-btn {
        position: absolute;
        top: 0.75rem;
        right: 0.75rem;
        display: flex;
        align-items: center;
        background: transparent;
        border: none;
        color: var(--text-secondary);
        cursor: pointer;
        padding: 0.25rem;
        border-radius: 4px;
    }

    .close-btn:hover {
        color: var(--text-primary);
        background: var(--bg-hover);
    }

    .modal-content h1 {
        margin-top: 1.5rem;
        margin-bottom: 0.5rem;
        font-size: 1.5rem;
        word-break: break-word;
    }

    label { color: var(--text-muted); }

    #success { color: var(--accent-green); }
    #failed  { color: var(--accent-red); white-space: pre-line; word-break: break-word; }
</style>