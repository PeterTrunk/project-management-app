# Project Schedule
- 2026-02-22: Development Environment Setup & Database Design
- 2026-03-01: EF Core Models, Migrations & Database Infrastructure
- 2026-03-08: Authentication & Authorization (JWT + RBAC)
- 2026-03-15: Project & Task CRUD API
- 2026-03-22: Svelte Frontend Setup & Core Layout
- 2026-03-29: Kanban Board & Task Management
- 2026-04-05: SignalR Real-Time Updates & Notifications _(tavaszi szunet - kiemelt fejlesztesi het)_
- 2026-04-12: Sprint Management & Team Management
- 2026-04-19: Git Webhook Integration & MinIO File Storage
- 2026-04-26: Statistics Dashboard & ECharts Integration
- 2026-05-03: Search/Filter, UI Polish & Responsive Design
- 2026-05-10: Testing, Bug Fixes & Final Integration
- 2026-05-17: Deployment, Documentation & Presentation Preparation

# Continuation (After MVP - kötetlen idő beosztással)
- x: SignalR Architecture Refactor
- x: Team & Project Improvements
- x: File Upload Improvements
- x: Security Hardening (TOTP 2FA)
- x: Git Webhook Enhancements
- x: Git View Sprint Overview
- x: Git Intelligence – Branches & Insights
- x: Multi-Sprint Analytics

## Development Environment Setup & Database Design
Docker Compose environment setup with PostgreSQL, MinIO (S3-compatible object storage), and Nginx reverse proxy. PostgreSQL schema design using dbdiagram.io, defining all core entities (users, projects, tasks, sprints, labels, comments, attachments, activity_log) with proper relations, constraints, and indexing strategy. Project repository initialization with backend (ASP.NET Core) and frontend (Svelte) folder structure.

**Kihagyott elemek (tudatos döntés)**
- MinIO és Nginx konfiguráció - a Git Webhook & MinIO héten kerül sorra
- Svelte frontend inicializálás - még nincs kipróbálható funkció

## EF Core Models, Migrations & Database Infrastructure
Entity Framework Core Code First model classes and initial migration. Npgsql provider configuration for PostgreSQL. Database triggers for automated fields (updated_at, task_key generation). Statistical views for reporting queries. Seed data for development and testing.

**Kihagyott elemek (tudatos döntés)**
- Statisztikai view-ok - a Statistics Dashboard héten (10. hét) kerül sorra
- task_key generálás - a CRUD API héten kerül sorra a ProjectCounter alapján

## Authentication & Authorization (JWT + RBAC)
JWT-based authentication with login, registration, refresh, logout, 
profile and password change endpoints. Password hashing with BCrypt. 
Token rotation: short-lived access token + long-lived refresh token 
stored in PostgreSQL (RevocationHandler alapú visszavonással).
Role-based access control implementation with 4 project roles: 
Owner, Maintainer, Member, Viewer - hierarchikus jogosultság ellenőrzéssel
(Owner >= Maintainer >= Member >= Viewer). Custom AuthorizationHandler 
route-alapú projectId kinyeréssel. 4 policy definiálva:
ProjectOwner, ProjectMaintainer, ProjectMember, ProjectViewer.

**Kihagyott elemek (tudatos döntés)**
- Svelte frontend JWT token handling (localStorage) - 
  frontend inicializálás a CRUD API hét után kerül sorra
- Role nevek eltérnek az eredetitől - általánosabb, 
  iparági standard elnevezések (Owner/Maintainer/Member/Viewer) 
  amelyek bármilyen csapattípusra alkalmazhatók.

## Project & Task CRUD API
RESTful API endpoints for project and task management: creation, reading, updating, and deletion. Task model with priority, status, due date, and assignee. Label and comment CRUD operations. Input validation with FluentValidation. Swagger/OpenAPI documentation for all endpoints.

**Elvégzett munkák**
- API-nkénti DTO-k.
- Kiemelt DTO: AttachmentDto (Shared/) - proxy download pattern előkészítve
- FluentValidation: Project, Task, Label, Comment validátorok
- IProjectService + ProjectService: Create, GetAll, GetById, Update, Archive, Unarchive, Delete
  - CreateProjectAsync: auto board + Backlog/Done oszlop létrehozás
  - ProjectCounter-alapú TaskKey generálás (PM-1, PM-2...)
- ITaskService + TaskService: Create, GetAll, GetById, Update, Move, Delete
  - MoveTaskAsync: maps_to_status invariáns betartása (státusz frissítése move operáció esetén)
  - GetTasksAsync: opcionális boardId/sprintId szűrés, batch aggregáció (későbbi fejlesztésre szorul, lásd lentebb)
- ILabelService + LabelService: CRUD + task hozzárendelés/eltávolítás
- ICommentService + CommentService: CRUD + callerId ellenőrzés (csak saját komment törölhető)
- ProjectController, ProjectTaskController, LabelController, CommentController

**Tudatos döntések**
- ColumnId nem nullable: minden task mindig egy oszlopban van (Backlog is oszlop)
- SprintId nullable: task létrehozáskor opcionális sprint hozzárendelés (lehetőség projekt szervezés egyszerűsítésére)
- Board kötelező oszlopai: Backlog (position: 0) és Done (position: 99) auto-létrehozva
- PrUrl hozzáadva PrLink-hez, CommitUrl hozzáadva CommitLink-hez (webhook előkészítés)
- Attachment.SizeBytes: BigInteger -> long (PostgreSQL bigint kompatibilitás, hiba lehetőségek csökkentése)

**Kihagyott elemek (tudatos döntés)**
- GetTasksAsync: Pagination - jövőbeli fejlesztés, kommentben jelölve (Oka:nagyon sok adatot húzhat be egyetlen kérésben, magas DB Query leterhelés).

## Svelte Frontend Setup & Core Layout
Svelte SPA initialization with Vite. Client-side routing with svelte-spa-router. Core layout components: Navbar, project selector, tabbed navigation (Overview, Board, Team, Recent Activity, Statistics, Manager, Team Resources, Project Settings). API service layer with JWT header injection. Auth store and project store setup.

### Elvégzett munkák

**TypeScript migráció**
- Svelte projekt átállítva TypeScript-re
- tsconfig.json létrehozva strict módban, noEmit (Vite kezeli a buildet)
- Összes fájl .ts kiterjesztésre átnevezve, lang="ts" hozzáadva

**API Service Layer**
- client.ts: axios instance JWT request interceptor + 401 response interceptor
- authApi.ts: loginAsync, registerAsync, refreshAsync, logoutAsync, meAsync, changePasswordAsync, updateProfileAsync
- projectApi.ts: getProjectsAsync, createProjectAsync, updateProjectAsync, archiveProjectAsync, unarchiveProjectAsync, deleteProjectAsync, getProjectByIdAsync

**Stores**
- authStore.ts: token, user, isAuthenticated + login/logout helper függvények
- projectStore.ts: projects, activeProject, labels + setProjects, setActiveProject, setLabels, clearProjects

**Validators (validators.ts)**
- validateEmail, validateDisplayName, validatePassword, validateProjName, validateDescription
- validateColumnName, validateColumnStatus, validateTaskTitle, validateTaskDescription, validateTaskDueDate
- validateBoardName, validateBoardDescription, validateCommentBody
- Újrafelhasználható, minden komponensből importálható

**Oldalak**
- Login.svelte: form, JWT auth, redirect Főoldalra, regisztráció gomb
- Register.svelte: form, validáció (email, displayName, jelszó erősség + megerősítés), redirect Login-ra
- AppLayout.svelte: fő layout, Discord-szerű single-page design, aktív projekt alapján dinamikus tartalom

**Komponensek**
- CreateProjectModal.svelte: projekt létrehozás, validáció, overlay, Escape bezárás
- ConfirmModal.svelte: újrafelhasználható megerősítő modal (title, message, confirmText prop-ok)
- ProjectOverview.svelte: projekt alapadatok megjelenítése
- ProjectSettings.svelte: projekt szerkesztés, archiválás, törlés + Label kezelés
- UserSettingsModal.svelte: profil megtekintés/szerkesztés, jelszó változtatás

**Backend kiegészítések**
- CORS konfiguráció: AllowFrontend policy (localhost:5173)
- UpdateProfileDto, UpdateUserValidator, UserProfileDto
- PATCH /api/auth/profile endpoint + ChangeUserProfileAsync

## UI architektúrával kapcsolatos döntések:

**Layout**
- Discord-szerű single-page layout: bal oldali sidebar + jobb oldali dinamikus tartalom
- Nincs oldalváltás - aktív nézet változóval vezérelt tartalom, vagy modal felugrik
- Route-ok: "/" (Login), "/register" (Register), "/app" (AppLayout)

**Navbar opciók:**
  Overview | Board | Sprints | Team | Git | Statistics | Team Resources | Project Settings

**Nézetek tartalma**
- Overview - projekt alapadatok (név, kulcs, leírás, tulajdonos, dátumok, státusz)
- Board - Kanban tábla, oszlop létrehozás modal-ban ("+ Oszlop hozzáadása")
- Sprints - sprint kezelés + backlog taskok + task létrehozás
- Team - tagok listája/kezelése + Recent Activity feed
- Git - összekapcsolt commitok/PR-ek + manuálisan hozzáköthető össze nem kötött commitok
- Statistics - grafikonok, metrikák
- Team Resources - erőforrás elosztás
- Project Settings - projekt beállítások, archiválás, törlés

**Modal pattern**
- Projekt létrehozás -> CreateProjectModal
- Oszlop létrehozás -> CreateColumnModal (Board fülön)
- Task részletes nézet -> TaskDetailModal (kommentek, commitok, PR-ek, labelek)
- Label hozzáadás taskhoz -> TaskDetailModal-on belül
- stb

## Kanban Board & Task Management (Ez fejezet leírás frissítve lett)
Interactive Kanban board with drag-and-drop functionality (svelte-dnd-action). Board columns with task cards. Task detail modal with comments, labels, (késöbb: commit/PR links, assignees (git és team crud után)).

### TO-DO:
- Overdue task visual indicator

### Elvégzett backend munkák

**Board CRUD**
- BoardResponseDto, CreateBoardDto, UpdateBoardDto + validátorok
- IBoardService + BoardService: GetBoards, CreateBoard, UpdateBoard, DeleteBoard
- CreateBoardAsync: auto-létrehozza a Backlog (pos:0), To Do (pos:1), Done (pos:99) oszlopokat
- IsDefault kezelés: új default board beállításakor a régi automatikusan false-ra vált
- BoardController: GET/POST/PATCH/DELETE /api/projects/{projectId}/boards

**Column CRUD**
- ColumnResponseDto, CreateColumnDto, UpdateColumnDto, ColumnOrderDto + validátorok
- IColumnService + ColumnService: GetColumns, CreateColumn, UpdateColumn, DeleteColumn, OrderColumns
- DeleteColumn: csak üres oszlop törölhető, Backlog oszlop (Position=0) nem törölhető
- OrderColumnsAsync: két fázisú update (-1 dummy érték -> végleges pozíció)
- Backlog oszlop (Position=0) pozíciója nem változtatható reorder során sem
- Position > 0 kötelező Column létrehozáskor és reordernél (Backlog védelem)
- ColumnDefinitionController: GET/POST/PATCH/DELETE + POST reorder

**Sprint CRUD**
- SprintResponseDto, CreateSprintDto, UpdateSprintDto + validátorok
- State management: "Planning" | "Active" | "Completed"
- State csak dedikált endpointokon változtatható
- Sprint.BoardId eltávolítva - sprint több boardhoz is tartozhat
- ISprintService + SprintService:
  - GetSprints, CreateSprint, UpdateSprint, DeleteSprint
  - ActivateSprintAsync: Planning -> Active + taskok az első nem-Backlog oszlopba kerülnek boardonként
  - PlanSprintAsync: Active -> Planning + taskok visszakerülnek a Board Backlog oszlopba
  - CompleteSprintAsync: Active -> Completed
    - Csak akkor engedélyezett ha minden task CompletedAt != null
    - Befejezetlen taskok -> Backlogba (SprintId=null) VAGY következő sprintbe (targetSprintId)
    - ClosedAt beállítása minden sprint taskján lezáráskor
  - GetUnfinishedTasksAsync: sprint lezárás előtti befejezetlen task lista
- AssignTaskToSprintAsync: task hozzárendelése sprinthez
- RemoveTaskFromSprintAsync: task eltávolítása sprintből (Backlogba kerül)
- SprintController: GET/POST/PUT/DELETE + activate/plan/complete/unfinished/tasks endpointok

**Refaktorálás**
- Data Annotations eltávolítva az összes DTO-ból -> csak FluentValidation
- XML dokumentáció hozzáadva a DTO-khoz Swagger UI-hoz
- MoveTaskDtoValidator: NotEmpty() eltávolítva Position-ről (0 érték valid)

**Swagger + FluentValidation integráció**
A Swagger UI jelenleg nem jeleníti meg a FluentValidation szabályokat. (pl.: Name: maxvalue, min., illetve hogy kötelező mezőröl van e szó, stb)
Telepítendő csomag: MicroElements.Swashbuckle.FluentValidation
- Automatikusan beolvassa a validációs szabályokat
- minLength, maxLength, pattern megjelenik a Swagger UI-ban

### Elvégzett frontend munkák

**API Service Layer**
- boardApi.ts, columnApi.ts, taskApi.ts, commentApi.ts, labelApi.ts, sprintApi.ts

**Stores**
- boardStore.ts: boards, activeBoard, columns
- taskStore.ts: tasks, activeTask
- sprintStore.ts: sprints, activeSprint (auto-detektált)

**Komponensek**
- BoardView.svelte: board toolbar, dropdown board választó, oszlop/task hozzáadás, átrendezés lock
- ColumnCard.svelte: oszlop + task dndzone + drag handle
- TaskCard.svelte: task kártya (key, cím, prioritás, határidő, labelek)
- CreateColumnModal.svelte: oszlop létrehozás, pozíció reorder-rel kezelve, Backlog kizárva a pozíció selectorból
- ColumnDetailModal.svelte: oszlop szerkesztés és törlés
- CreateBoardModal.svelte + UpdateBoardModal.svelte: board kezelés
- CreateTaskModal.svelte: isBacklogMode támogatás (boardId/columnId null), Backlog oszlop kizárva az oszlop selectorból
- TaskDetailModal.svelte: két oszlopos layout, szerkesztés/törlés, label kezelés, board név + sprint név megjelenítés, null boardId/columnId kezelés
- CommentSection.svelte: komment kezelés
- LabelCard.svelte + CreateLabelModal.svelte: label kezelés
- SprintsView.svelte: sprint lista (aktív kiemelve, planning/completed collapselhető), fix toolbar + scrollolható tartalom
- SprintCard.svelte: sprint kártya board-csoportosított task megjelenítéssel, default board először, BacklogTaskCard komponens használata
- ProjectBacklog.svelte: projekt szintű backlog (collapselhető), task létrehozás + részletes nézet támogatás
- BacklogTaskCard.svelte: backlog task kártya (sprint/board hozzárendelés hamburger menüből, törlés, detail megnyitás)
- CreateSprintModal.svelte: sprint létrehozás névvel, céllal, dátumokkal
- UpdateSprintModal.svelte: sprint szerkesztés
- CompleteSprintModal.svelte: sprint lezárás, befejezetlen taskok kezelése (Backlog vagy következő sprint)

**Drag & Drop**
- svelte-dnd-action: oszlop átrendezés (lock gombbal) + task mozgatás
- Lexorank string pozíció: localeCompare alapú rendezés
- columnTasks Record: oszloponkénti task kezelés
- isDragging flag: store felülírás megakadályozása

### Sprint & Task Modell Architektúra Döntések
**Task modell refaktorálás**
- Task.Status eltávolítva - computed property: ColumnDefinition?.MapsToStatus ?? "Backlog"
- Task.BoardId nullable: ha null -> Projekt Backlogban van
- Task.ColumnId nullable: ha null -> Projekt Backlogban van
- Task.CompletedAt: amikor a task az utolsó oszlopba ér (MoveTaskAsync állítja be), visszamozgatáskor nullázódik
- Task.ClosedAt: amikor a sprint le lett zárva (CompleteSprintAsync állítja be, csak befejezett taskokon)
- Backlog definíció: BoardId=null AND ColumnId=null AND SprintId=null

**AssignTaskToBoardAsync logika**
- BoardId=null -> Projekt Backlogba (BoardId, ColumnId, CompletedAt nullázva)
- BoardId megadva + nincs sprint -> Board Backlog oszlopba (Position=0)
- BoardId megadva + aktív sprint -> Első valódi oszlopba (Position>0)
- BoardId megadva + nem aktív sprint -> Board Backlog oszlopba
- Board váltáskor CompletedAt mindig nullázódik

**AssignTaskToSprintAsync logika**
- SprintId=null -> Backlogba visszarakás (SprintId null, ColumnId Board Backlogba, CompletedAt null)
- Aktív sprinthez adás + van board -> Első valódi oszlopba kerül
- Nem aktív sprinthez adás -> Pozíció nem változik

**CompleteSprintAsync logika**
- Csak akkor engedélyezett ha minden task CompletedAt != null
- Befejezetlen taskok -> Backlogba (BoardId, ColumnId, SprintId nullázva) VAGY következő sprintbe
- ClosedAt CSAK a befejezett (CompletedAt != null) taskokon kerül beállításra
- Sprint State -> Completed

**Backlog oszlop védelem**
- Position=0 oszlop: nem törölhető, pozíciója nem változtatható
- CreateColumnDto: Position > 0 kötelező
- ColumnOrderDto: Position > 0 kötelező
- BoardView: Backlog oszlop elrejtve (csak Position>0 oszlopok láthatók)
- CreateColumnModal: Backlog kizárva a pozíció selectorból
- CreateTaskModal: Backlog kizárva az oszlop selectorból

**Sprint modell refaktorálás**
- Sprint.BoardId eltávolítva - egy sprint több boardhoz is tartozhat
- Indok: egy projekten belül több board is lehet (pl. Frontend Board + Backend Board)
  és egy sprint mindkét board taskjait tartalmazhatja

**Task életciklus**
Létrehozás -> Projekt Backlog (BoardId=null, ColumnId=null, SprintId=null)
           -> AssignTaskToBoardAsync -> Board Backlog oszlop (Position=0)
           -> AssignTaskToSprintAsync -> SprintId beállítva
           -> ActivateSprintAsync -> Első valódi oszlop (Position>0)
           -> MoveTaskAsync -> Oszlopok között mozog
           -> Utolsó oszlopba ér -> CompletedAt beállítva
           -> CompleteSprintAsync -> ClosedAt beállítva, sprint Completed

**Új endpoint: Sprint-Task hozzárendelés**
- POST /tasks/{taskId}/board -> AssignTaskToBoardAsync (Board Backlog oszlopba)
- POST /sprints/{sprintId}/tasks/{taskId} -> sprinthez adás
- DELETE /sprints/{sprintId}/tasks/{taskId} -> Backlogba visszarakás

**Tervezett Sprint UI**
- Sprint lista időrendben, aktív sprint kiemelve
- Sprint kártyán: név, dátum, cél, státusz, taskok listája
- Backlog szekció: sprint nélküli taskok drag & drop-pal sprinthez adhatók
- Gombos hozzáadás: melyik sprintbe dropdown választóval
- Eltávolítás sprintből: task visszakerül Backlogba
- CompleteSprintModal: befejezetlen taskok -> Backlog vagy következő sprint

### Technikai döntések
- Backlog oszlop: minden boardon fix Position=0, nem törölhető, nem rendezhető
- BoardView: Backlog oszlop elrejtve (Position>0 oszlopok láthatók csak) - TODO
- Label kezelés: Project Settings-ben
- Column törlés: csak üres, nem-Backlog oszlop törölhető
- Sprint aktiválás: taskok automatikusan az első valódi oszlopba kerülnek
- Sprint visszatervezés: taskok visszakerülnek a Board Backlog oszlopba
- Sprint lezárás: csak ha minden task CompletedAt != null


### Task/Column Pozíció Kezelési Módszerek - Döntési Dokumentáció

#### Vizsgált megoldások

**1. Szekvenciális frissítés (1, 2, 3, 4...)**
Minden mozgatásnál az összes utána lévő task pozícióját frissítjük sorozatosan.
- pozitívum: Egyszerű implementáció, könnyen érthető
- pozitívum: Kis projekteknél (< 100 task/oszlop) elfogadható teljesítmény
- negatívum: N darab task mozgatásakor N db UPDATE szükséges
- negatívum: Párhuzamos mozgatásnál könnyen ütközések keletkeznek

**Megjegyzés:** Konzulens tanár visszajelzése alapján ennél a use-case-nél
(projekt menedzsment tool, nem Twitter skála) ez a megoldás is elfogadható
lett volna. Az egyszerűség szempontjából valóban versenyképes alternatíva.

**2. Linked List (nextTaskId mutató)**
Minden tasknak van egy nextTaskId mutatója a következő taskra.
- pozitívum: Közbeszúrás mindig csak 2 sor frissítése
- pozitívum: Sosem fogy el a "hely"
- negatívum: ORDER BY nem működik egyszerűen - rekurzív CTE szükséges (O(n))
- negatívum: Indexeléssel sem oldható meg a sorrendezési probléma
- negatívum: Lánc integritás sérülhet (FK constraint + tranzakció részben megoldja)
- negatívum: Párhuzamos mozgatásnál optimistic locking szükséges
- negatívum: Iparági szinten nem elfogadott megoldás erre a problémára

**3. Float alapú pozíció (első implementált megoldás)**
Közbeszúrásnál a két szomszéd átlaga lesz az új pozíció (pl. 1 és 2 közé -> 1.5).
- pozitívum: Egyszerű implementáció
- pozitívum: ORDER BY egyszerű és gyors
- pozitívum: Közbeszúráshoz csak 1 sor frissítése kell
- negatívum: IEEE 754 float precizitási korlát - sok közbeszúrás után elfogy a hely
- negatívum: Renormalizálás szükséges (manuális trigger)
- negatívum: Párhuzamos ütközésnél nem determinisztikus sorrend

**Megjegyzés:** A Lexorank elvében nagyon hasonló a float megoldáshoz
(mindkettő átlagot számít közbeszúrásnál) - a fő különbség a precizitási
korlát hiánya és az öngyógyító bucket rendszer.

**4. Lexorank (Jira megoldása) - VÁLASZTOTT MEGOLDÁS**
String alapú pozíció Base36 karakterkészlettel, bucket rendszerrel.
Például: "0|a", "0|am", "0|b" - közbeszúráskor: "0|a" és "0|b" közé -> "0|am"

**Bucket rendszer:**
- 3 bucket (0, 1, 2) körkörösen - a prefix jelzi melyik bucketben van az elem
- Ütközés esetén (két azonos pozíció) az egész oszlop átkerül a következő bucketbe
- String hossz > 50 karakter esetén automatikus rebalancing triggerelődik
- Bucket 2 exhaustion után visszaáll bucket 0-ra (öngyógyító, végtelen ciklus)
- Inicializálás "0|i"-vel (Base36 közép) - mindkét irányban egyenlő hely

**Base36 kapacitás:**
- 1 karakter: 36^1 = 36 pozíció
- 2 karakter: 36^2 = 1,296 pozíció
- 3 karakter: 36^3 = 46,656 pozíció
- String csak hosszabbodik, sosem fogy el a hely

- pozitívum: Végtelen közbeszúrás - sosem fogy el a hely
- pozitívum: ORDER BY egyszerű és gyors (localeCompare / ABC sorrend)
- pozitívum: SignalR barát - csak a position stringet kell broadcastolni
- pozitívum: Öngyógyító bucket rendszer - automatikus rebalancing ütközéskor
- pozitívum: Iparági standard (Jira, Linear)
- pozitívum: Adatbázis szinten hatékony index támogatás
- negatívum: Komplexebb implementáció mint a float vagy int megoldás
- negatívum: Párhuzamos dupla mozgatás esetén a task "kicsit más helyre" kerülhet
  (nem adatvesztés, csak nem determinisztikus sorrend - elfogadható tradeoff)

#### Döntés
A **Lexorank** implementálása mellett döntöttünk. Konzulens tanár visszajelzése
alapján az egyszerűbb int/szekvenciális megoldás is elfogadható lett volna
ennél a méretskálánál - azonban a Lexorank mellett szóló érvek:

1. **Skálázhatóság:** Közbeszúrás O(1) - mérettől függetlenül 1 UPDATE
2. **Precizitási korlát hiánya:** A float megoldással ellentétben sosem fogy el a hely
3. **Öngyógyító rendszer:** Automatikus rebalancing, nincs manuális beavatkozás
4. **Iparági standard:** Jira, Linear ugyanezt az algoritmust használja
5. **Szakmai megalapozottság:** A védésen jól indokolható tudatos technikai döntés

A komplexitás növekedés elfogadható tradeoff a fenti előnyökért -
különösen mivel a Redis backplane + SignalR architektúrával együtt
egy production-ready skálázható megoldást alkot.

#### Implementáció
- Position mező típusa: float -> string (migration elvégezve)
- LexorankService: GetInitialPosition, GetMiddle, RebalancePositions, HasCollision
- MoveTaskAsync: AfterTaskId alapú pozicionálás (backend számítja)
- RebalanceColumnAsync: automatikus rebalancing ütközés vagy hossz túllépés esetén
- Frontend: sort by position -> localeCompare alapú rendezés

## SignalR Real-Time Updates & Notifications
Spring break week dedicated to the real-time layer - the most complex cross-cutting feature. SignalR hub implementation on the backend (BoardHub, NotificationHub) for real-time task movement, status changes, and new comments. SignalR client connection manager with automatic reconnection. Nginx WebSocket proxy configuration for the /hubs/* route. In-app notification system: notification bell in navbar, unread count, notification list. SignalR-based real-time notification delivery for task assignment, comments, and sprint changes.

### Elvégzett munkák

**Backend**
- ProjectHub implementáció: JoinProject, LeaveProject, JoinBoard, LeaveBoard metódusok
- JWT WebSocket token kezelés Program.cs-ben (OnMessageReceived event)
- IHubContext<ProjectHub> injection a következő service-ekbe:
  - TaskService, SprintService, CommentService, LabelService, ProjectService
  - ColumnService, BoardService

**Broadcastolt események:**

| Esemény | Trigger | Csoport |
|---------|---------|---------|
| TaskMoved | MoveTaskAsync | board-{boardId} |
| TaskCreated | CreateTaskAsync | project-{projectId} |
| TaskUpdated | UpdateTaskAsync, AssignTaskToBoardAsync, AssignTaskToSprintAsync | project-{projectId} |
| TaskDeleted | DeleteTaskAsync | project-{projectId} |
| TasksRebalanced | RebalanceColumnAsync | board-{boardId} |
| TaskLabelAdded | AddLabelToTaskAsync | project-{projectId} |
| TaskLabelRemoved | RemoveLabelFromTaskAsync | project-{projectId} |
| ColumnCreated | CreateColumnAsync | board-{boardId} |
| ColumnUpdated | UpdateColumnAsync | board-{boardId} |
| ColumnDeleted | DeleteColumnAsync | board-{boardId} |
| ColumnsReordered | OrderColumnsAsync | board-{boardId} |
| BoardCreated | CreateBoardAsync | project-{projectId} |
| BoardUpdated | UpdateBoardAsync | project-{projectId} |
| BoardDeleted | DeleteBoardAsync | project-{projectId} |
| SprintCreated | CreateSprintAsync | project-{projectId} |
| SprintUpdated | ActivateSprintAsync, PlanSprintAsync, CompleteSprintAsync | project-{projectId} |
| SprintDeleted | DeleteSprintAsync | project-{projectId} |
| CommentAdded | CreateCommentAsync | project-{projectId} |
| CommentDeleted | DeleteCommentAsync | project-{projectId} |
| LabelCreated | CreateLabelAsync | project-{projectId} |
| LabelDeleted | DeleteLabelAsync | project-{projectId} |
| ProjectUpdated | UpdateProjectAsync | project-{projectId} |
| ProjectArchived | ArchiveProjectAsync | project-{projectId} |
| ProjectUnarchived | UnarchiveProjectAsync | project-{projectId} |

**Frontend**
- signalRService.ts: connect, disconnect, joinProject, leaveProject, joinBoard, leaveBoard, on, off, getConnectionId
- @microsoft/signalr npm csomag
- AppLayout.svelte: connect on mount, joinProject on active project change
- Komponens szintű eseménykezelők:
  - BoardView.svelte: Task, Column, Board, Sprint, Label események
  - SprintsView.svelte: Sprint, Task, Label események
  - CommentSection.svelte: Comment események
  - AppLayout.svelte: Label, Project események

**Technikai döntések**
- JWT token WebSocket handshake-nél query string-en keresztül kerül átadásra
- Room rendszer: project-{id} és board-{id} csoportok
- Komponens szintű subscription: minden komponens saját maga iratkozik fel/le
- TaskLabelAdded/Removed: ha a TaskDetailModal nyitva van az adott taskra -> kihagyjuk a store frissítést
- LabelIds használata LabelNames helyett a TaskResponseDto-ban (pontosabb azonosítás)
- closedAt szűrés: BoardView csak nem lezárt taskokat jelenít meg

**Ismert limitációk**
- Notification rendszer (in-app értesítési bell) nincs implementálva
- Komponens szintű subscription miatt ha egy nézet nincs megnyitva akkor az esemény nem kerül feldolgozásra

### Tervezett fejlesztések

**Activity Log alapú Notification rendszer**

A jelenlegi komponens szintű SignalR megközelítés megtartása mellett
egy Activity Log rendszer kerül bevezetésre amely:

1. Perzisztálja a projekt eseményeket az adatbázisban
2. Notification bell UI komponenst biztosít az AppLayout-ban
3. Egyetlen SignalR eseményre épül: ActivityCreated

**Működési elv:**
Service metódus fut (pl. CreateTaskAsync)
-> Activity bejegyzés DB-be írva
-> ActivityCreated broadcast -> project-{projectId} csoport
-> AppLayout notification bell frissül
-> Team fül Recent Activity feed frissül

**Tervezett Activity típusok:**
- TaskCreated, TaskUpdated, TaskDeleted
- SprintCreated, SprintActivated, SprintCompleted
- CommentAdded
- LabelCreated
- ProjectUpdated, ProjectArchived
- BoardCreated

**Előnyök a centralizált SignalR megközelítéssel szemben:**
- Perzisztens értesítések (DB-ben tárolva)
- Egyetlen SignalR esemény az AppLayout-ban
- Nem igényel komponens szintű refaktort
- Recent Activity feed és Notification bell ugyanazt az adatot használja
- Olvasott/olvasatlan állapot kezelés lehetséges

**Implementáció a Team fül fejlesztésekor kerül sorra**

### Tervezett SignalR Optimalizáció & Refaktor

#### 1. Redis Backplane integráció
**Backend változtatások:**
- NuGet csomag: Microsoft.AspNetCore.SignalR.StackExchangeRedis
- Program.cs: AddSignalR().AddStackExchangeRedis(...) - egyetlen sor változtatás
- Docker Compose: Redis service hozzáadása

**Frontend változtatások:** Semmi - teljesen transzparens!

---

#### 2. Broadcast payload optimalizáció
**Jelenlegi probléma:**
N user × M event = N×M felesleges DB lekérdezés
(minden SignalR eventnél teljes task lista újralekérése)

**Backend változtatások:**
- TaskCreated broadcast: teljes TaskResponseDto küldése payload-ban
- TaskUpdated broadcast: teljes TaskResponseDto küldése payload-ban
- SprintCreated broadcast: teljes SprintResponseDto küldése
- SprintUpdated broadcast: teljes SprintResponseDto küldése
- Többi event payload-ja már elegendő adatot tartalmaz

**Frontend változtatások:**
TaskCreated:  payload tartalmazza a teljes TaskResponse-t -> store-ba rakjuk API kérés nélkül
TaskUpdated:  payload tartalmazza a teljes TaskResponse-t -> store-ban frissítjük
TaskDeleted:  már optimális (csak taskId kell)
TaskMoved:    már optimális (taskId, columnId, position)
SprintCreated: payload tartalmazza a teljes SprintResponse-t
SprintUpdated: payload tartalmazza a teljes SprintResponse-t

**Kivételek ahol API kérés maradhat:**
- SprintUpdated -> loadAll() maradhat (komplex state változás, taskok is mozognak)
- BoardDeleted -> getBoardsAsync() maradhat (ritka esemény)

---

#### 3. Centralizált SignalR architektúra
**Jelenlegi probléma:**
BoardView   -> saját SignalR feliratkozások
SprintsView -> saját SignalR feliratkozások
AppLayout   -> saját SignalR feliratkozások
-> Duplikált kód, nehéz követni, notification rendszer nehezen megvalósítható

**Tervezett megoldás:**
AppLayout -> ÖSSZES SignalR esemény kezelése
-> Store frissítések
-> Komponensek store-ból olvasnak reaktívan

**Frontend változtatások:**
- signalRStore.ts létrehozása (kapcsolat állapot kezelés)
- AppLayout.svelte: centralizált eseménykezelők
- BoardView.svelte: saját SignalR kód eltávolítása
- SprintsView.svelte: saját SignalR kód eltávolítása  
- CommentSection.svelte: saját SignalR kód eltávolítása

**Ismert kihívások:**
- Komponens belső state frissítése (pl. columnTasks Record, isDragging flag)
- Explicit Svelte reaktivitás kényszerítés szükséges ([...arr], {...obj})
- Drag & Drop közbeni store frissítések kezelése

---

#### 4. Activity Log alapú Notification rendszer
*(Részletesen a Team Management fejezetben)*
- ActivityCreated SignalR event -> notification bell frissítése
- Egyetlen feliratkozás az AppLayout-ban
- Recent Activity feed és Notification bell ugyanazt az adatot használja

---

#### Implementációs sorrend

1. Redis Backplane (deployment fázisban)
2. Broadcast payload optimalizáció (backend + frontend együtt)
3. Centralizált SignalR architektúra refaktor
4. Activity Log + Notification rendszer (Team Management fejezet)

## Sprint Management & Team Management
Sprint lifecycle API: creation, activation, closing. Sprint-to-task assignment. Constraint enforcement (one active sprint per project). Sprint manager interface with sprint status transitions (Open - Active - Closed). 
Team management interface: member list, role display, member invitation (invite link). Permission-based UI rendering based on user roles.

**Megjegyzés:** A Sprint Management frontend és backend implementációja 
a "Kanban Board & Task Management" fejezetben került megvalósításra, 
mivel szorosan kapcsolódik a task életciklushoz és a board kezeléshez.

Az ott elvégzett Sprint munkák összefoglalója:
- Sprint CRUD + státusz kezelés (Planning/Active/Completed)
- Sprint aktiválás/visszatervezés/lezárás logika
- Task életciklus Sprint kontextusban (CompletedAt, ClosedAt)
- Sprint UI: SprintsView, SprintCard, ProjectBacklog, BacklogTaskCard
- CompleteSprintModal, CreateSprintModal, UpdateSprintModal

### Tervezett technikai fejlesztések

#### CurrentUserService - Egységes felhasználó azonosítás

Jelenleg a controllerekben egyedi megoldások vannak a bejelentkezett felhasználó azonosítására.

Tervezett egységes megoldás interface + service class-al.
**Előnyök:**
- Nem kell callerId paramétert átadni Controller -> Service hívásokban
- Service-ekbe közvetlenül injektálható
- Activity Log implementációhoz szükséges
- Egységes megoldás az egész projektben
- Tesztelhető

**Implementáció az Activity Log rendszerrel együtt kerül sorra**

#### ProjectNotArchivedFilter - Archivált projekt védelem

Jelenleg az archivált projektek nem tiltják meg a műveletek elvégzését
- csak a státusz jelzésére szolgál.

Tervezett megoldás - `ProjectNotArchivedFilter` Action Filter:
- Automatikusan ellenőrzi hogy a projekt archivált-e
- Ha archivált -> 403 Forbidden visszaadása
- Alkalmazható controller osztály szinten vagy metódus szinten
- Nem kell minden service metódusba külön ellenőrzés

**Érintett controllerek:**
- ProjectTaskController
- ColumnDefinitionController
- BoardController
- SprintController
- LabelController
- CommentController

**Kivételek (ahol archivált projekten is engedélyezett):**
- GET metódusok - olvasás archivált projekten is megengedett
- UnarchiveProjectAsync - dearchiválás nyilván engedélyezett
- ProjectController GET végpontjai

**Implementáció a Team Management fejlesztésekor kerül sorra**

**Activity Log i18n terv (jövőbeli fejlesztés)**
Jelenleg a Description mező magyarul tartalmazza a leírást.
Jövőbeli fejlesztésként az i18n támogatáshoz:
- Description mező opcionálissá tétele
- Action + Payload alapján frontend fordítás
- Nyelvi fájlok: hu.json, en.json
- Példa: Action="TaskCreated", Payload={"taskKey":"TP-5"}
  -> hu: "{actorName} létrehozta a {taskKey} taskot"
  -> en: "{actorName} created task {taskKey}"

### Elvégzendő ebben a fejezetben:
- Team Management UI: tagok listája, szerepkörök megjelenítése
- Tag meghívás (meghívó link generálás)
- Recent Activity feed (Activity Log rendszer alapjai)
- Jogosultság alapú UI renderelés (szerepkör alapján)

### Elvégzett munkák
**Backend**
- ProjectInvite model + migration (Token, ExpiresAt, MaxUses, UseCount)
- Team DTO-k: ProjectMemberResponseDto, UpdateMemberRoleDto, GenerateInviteLinkDto, InviteLinkResponseDto
- ITeamService + TeamService: GetMembers, RemoveMember, UpdateMemberRole, GenerateInviteLink, JoinProject
- TeamController: GET/DELETE/PATCH members + POST invite
- ProjectJoinController: POST /api/projects/join/{token}
- SignalR broadcasts: MemberAdded, MemberRemoved, MemberRoleUpdated
- ProjectNotArchivedFilter: archivált projekten nem engedélyezett módosítás
- CurrentUserService: egységes JWT identity kinyerés
- AddAssigneeAsync + RemoveAssigneeAsync: task hozzárendelés service + controller
- AssigneeIds refaktor: TaskResponseDto AssigneeNames -> AssigneeIds
- SignalR broadcasts: TaskAssigneeAdded, TaskAssigneeRemoved

- Activity model kiegészítés: Description mező hozzáadása
- AddDescriptionToActivity migration
- ActivityResponseDto: ActorName, EntityType, Action, Description, Payload, CreatedAt
- IActivityService + ActivityService: LogActivityAsync (pagination), GetActivitiesAsync
- ActivityController: GET /api/projects/{projectId}/activities (page, pageSize query paraméterek)
- LogActivityAsync hívások service metódusokban:
  - TaskService: CreateTask, UpdateTask, DeleteTask, AssignTaskToBoard, AssignTaskToSprint, AddAssignee, RemoveAssignee
  - SprintService: CreateSprint, UpdateSprint, ActivateSprint, PlanSprint, CompleteSprint, DeleteSprint
  - CommentService: CreateComment, DeleteComment
  - TeamService: JoinProject, RemoveMember, UpdateMemberRole
  - ProjectService: CreateProject, UpdateProject, ArchiveProject, UnarchiveProject
  - BoardService: CreateBoard, UpdateBoard, DeleteBoard
  - ColumnService: CreateColumn, UpdateColumn, DeleteColumn
- ActivityCreated SignalR broadcast minden LogActivityAsync hívás után
- Minden activity logging try/catch-ben - másodlagos nem kritikus funkció

**Frontend**
- teamApi.ts: getMembersAsync, removeMemberAsync, updateMemberRoleAsync, generateInviteLinkAsync, joinProjectAsync
- teamStore.ts: members, refreshTrigger, setMembers, triggerTeamRefresh, clearTeam
- MemberCard.svelte: tag megjelenítés, szerepkör módosítás, eltávolítás
- InviteModal.svelte: meghívó link generálás MaxUses + ExpiresInDays beállítással
- TeamView.svelte: tagok listája rendezve (Owner -> Admin -> Member -> Viewer)
- InvitePage.svelte: token alapú csatlakozás, pending invite token kezelés
- SignalR: MemberAdded, MemberRemoved, MemberRoleUpdated kezelés AppLayout-ban
- taskApi.ts: AssigneeIds, addAssigneeAsync, removeAssigneeAsync
- TaskDetailModal: assignee view + edit mód
- TaskCard: assignee initials megjelenítés
- BacklogTaskCard: assignee initials + labelek egy sorban
- SignalR: TaskAssigneeAdded/Removed kezelés BoardView + SprintsView-ban
- AppLayout: tagok betöltése projekt váltáskor (teamStore)

- activityApi.ts: ActivityResponse interface, getActivitiesAsync (pagination)
- ActivityFeed.svelte: pagination, real-time SignalR frissítés, relatív idő formázás
- Entity típus ikonok: Task, Sprint, Comment, Board, Column, Member, Project
- Actor név kiemelés: fehér félkövér
- Leírás és idő egy sorban, idő jobbra igazítva
- TeamView: Recent Activity placeholder -> ActivityFeed komponens

### Tervezett jövőbeli fejlesztések
**Invitation kezelés a TeamView-on**
- Létrehozott meghívó linkek listázása
- Link másolás újra
- Meghívó törlés
- Lejárat és használati szám megjelenítése

**Activity Log i18n terv**
Jelenleg a Description mező magyarul tartalmazza a leírást.
Jövőbeli fejlesztésként az i18n támogatáshoz:
- Description mező opcionálissá tétele
- Action + Payload alapján frontend fordítás
- Nyelvi fájlok: hu.json, en.json
- Példa: Action="TaskCreated", Payload={"taskKey":"TP-5"}
  -> hu: "{actorName} létrehozta a {taskKey} taskot"
  -> en: "{actorName} created task {taskKey}"

**Actor szerepkör megjelenítés az Activity Feed-ben**
- ActorRole visszaadása az ActivityResponseDto-ban
- Rang alapú színkiemelés (Owner=narancs, Admin=kék, Member=zöld, Viewer=szürke)
- Jelenleg fehér félkövér kiemelés - szerepkör nem egyértelműen azonosítható csak névből

## Git Webhook Integration & MinIO File Storage
GitHub/GitLab webhook receiver endpoint (POST /api/git/webhook) with secret validation. Commit and pull request event parsing, task matching by identifier pattern (e.g., PM-123). Git activity display on task detail view. MinIO integration via IFileStorageService interface: file upload, download, and deletion. Attachment metadata storage in PostgreSQL, binary files in MinIO. Team Resources page for shared project documents.

### Architekturális döntések

**Environment Variables**
- Érzékeny adatok (JWT secret, MinIO credentials) .env fájlban
- ASP.NET Core AddEnvironmentVariables() + Docker Compose env átadás
- PostgreSQL credentials is environment variable-ökből

**Git Webhook - Per-Integration Secret**
- Projekt + repo specifikus token alapú URL: POST /api/git/webhook/{webhookToken}
- Minden integrációhoz egyedi WebhookToken és WebhookSecret generálódik
- WebhookSecret DB-ben tárolva (per-integration) - nem globális env variable!
- HMAC-SHA256 validáció az integration-specifikus secrettel
- Secret soha nem kerül vissza a frontend felé - csak beállításkor adja meg a user
- Secret reset lehetséges - régi secret érvénytelen, új secret megadása szükséges
- Token regenerálás: régi webhook URL érvénytelen -> GitHub/GitLab-on frissíteni kell
- Ping event kezelés: IsVerified flag beállítása + SignalR broadcast

**WebhookSecret tárolás biztonsági terv:**
Jelenlegi: Plain text DB tárolás (fejlesztési fázis)
Tervezett (production):
1. AES-256 titkosítás + ENCRYPTION_KEY environment variable
- DB-ben titkosított string
- Szerver oldali visszafejtés webhook érkezésekor
- DB breach esetén értéktelen adatok
2. HashiCorp Vault (nagy skálán):
- Self-hosted, Docker-ben futtatható
- Centralizált secret kezelés
- Audit log, automatikus rotation
- Fine-grained access control

**File Storage - Streaming megközelítés**
- Fájl letöltés backend streaminggel (nem presigned URL)
- Biztonsági indok: minden letöltésnél auth ellenőrzés történik
- Tag eltávolítás után azonnal elvész a hozzáférés
- IFileStorageService interface mögé bújtatva -> könnyen cserélhető

**Skálázhatóság - Monolith first**
- Jelenlegi: Monolith + IFileStorageService interface
- Jövőbeli optimalizáció szükség esetén:
  - File Service kiszervezése külön microservice-be
  - Redis backplane SignalR-hez
  - Kubernetes ha szükséges
- Performance tesztelés után döntés a kiszervezésről

**Integration modell**
- Egy projekthez több integráció is tartozhat (több repo, több provider)
- Provider: GitHub | GitLab
- Ismeretlen token -> request ignorálva
- IsEnabled flag -> integráció bármikor letiltható
- IsVerified flag -> GitHub ping event után true

### Elvégzett munkák
#### Backend

**File Storage:**

IFileStorageService - fájltárolás absztrakt interfész:
- `UploadFileAsync` - fájl feltöltése MinIO-ra
- `GetFileStreamAsync` - fájl streamelése letöltéshez
- `DeleteFileAsync` - fájl törlése MinIO-ról
- `GenerateStorageKey` - egyedi tárolási kulcs generálása (projectId/taskId/uuid_filename)

MinIOFileStorageService - MinIO implementáció:
- Bucket automatikus létrehozás ha nem létezik
- StorageKey alapú objektum kezelés
- Environment variable-ökből konfiguráció (MINIO_ENDPOINT, MINIO_ACCESS_KEY stb.)

IAttachmentService / AttachmentService - attachment kezelés:
- `UploadTaskAttachmentAsync` - task szintű fájl feltöltés
- `UploadProjectAttachmentAsync` - projekt szintű fájl feltöltés (Team Resources)
- `GetTaskAttachmentsAsync` - task attachmentjeinek lekérése
- `GetProjectAttachmentsAsync` - projekt szintű attachmentek lekérése
- `DownloadAttachmentAsync` - fájl stream visszaadása letöltéshez
- `DeleteAttachmentAsync` - attachment törlése DB-ből és MinIO-ról
- `GetAttachmentType` - content type alapján típus meghatározása (image/pdf/spreadsheet/document/other)

TaskAttachmentController - task szintű attachment endpointok:
- `GET /api/projects/{projectId}/tasks/{taskId}/attachments`
- `POST /api/projects/{projectId}/tasks/{taskId}/attachments`
- `GET /api/projects/{projectId}/tasks/{taskId}/attachments/{attachmentId}/download`
- `DELETE /api/projects/{projectId}/tasks/{taskId}/attachments/{attachmentId}`

ProjectAttachmentController - projekt szintű attachment endpointok (Team Resources):
- `GET /api/projects/{projectId}/attachments`
- `POST /api/projects/{projectId}/attachments`
- `GET /api/projects/{projectId}/attachments/{attachmentId}/download`
- `DELETE /api/projects/{projectId}/attachments/{attachmentId}`

---

**Git Integration:**

Integration modell - Git integráció tárolása:
- `Provider` - GitHub vagy GitLab
- `RepoFullName` - owner/repo formátum
- `WebhookToken` - egyedi URL token (publikus endpoint azonosításához)
- `WebhookSecret` - HMAC-SHA256 validációhoz (per-integration, plain text jelenleg)
- `IsVerified` - ping event után true
- `IsEnabled` - integráció on/off kapcsoló
- `AccessToken` - opcionális, jövőbeli API hívásokhoz

CommitLink modell - commit <=> task kapcsolat:
- `TaskId` - nullable (null = unmatched)
- `IntegrationId` - melyik integrációból érkezett
- `CommitSha` - commit hash
- `CommitUrl` - GitHub/GitLab commit URL
- `Message` - commit üzenet
- `AuthorName`, `AuthorEmail` - commit szerzője
- `CommittedAt` - commit időpontja

PrLink modell - PR <=> task kapcsolat:
- `TaskId` - nullable (null = unmatched)
- `IntegrationId` - melyik integrációból érkezett
- `PrNumber` - PR sorszáma
- `PrUrl` - GitHub/GitLab PR URL
- `Title` - PR cím (frissül edited eventnél)
- `State` - open/closed/merged
- `AuthorName` - PR szerzője
- `MergedAt` - merge időpontja (nullable)

IIntegrationService / IntegrationService - integráció kezelés:
- `GetIntegrationsAsync` - projekt integrációinak lekérése
- `CreateIntegrationAsync` - új integráció létrehozása WebhookToken generálással
- `DeleteIntegrationAsync` - integráció törlése
- `RegenerateWebhookTokenAsync` - új token generálása (régi URL érvénytelen lesz)
- `GetByWebhookTokenAsync` - token alapján integráció keresése (webhook fogadáshoz)
- `EnableDisableIntegrationAsync` - integráció engedélyezése/letiltása
- `VerifyIntegrationAsync` - IsVerified = true beállítása ping event után
- `ResetWebhookSecretAsync` - új secret beállítása (IsVerified visszaáll false-ra)

IntegrationController - integráció endpointok:
- `GET /api/projects/{projectId}/integrations`
- `POST /api/projects/{projectId}/integrations`
- `DELETE /api/projects/{projectId}/integrations/{integrationId}`
- `POST /api/projects/{projectId}/integrations/{integrationId}/regenerate`
- `PATCH /api/projects/{projectId}/integrations/{integrationId}/toggle`
- `POST /api/projects/{projectId}/integrations/{integrationId}/reset-secret`

IGitWebhookService / GitWebhookService - webhook feldolgozás:
- `ValidateGitHubSignature` - HMAC-SHA256 validáció integration-specifikus secrettel
- `ValidateGitLabSignature` - GitLab token validáció
- `ProcessPushEventAsync` - push event feldolgozása:
  - Commitok iterálása
  - Task matching regex alapján
  - CommitLink létrehozás (matched TaskId-val, unmatched null TaskId-val)
  - Force push kezelés (meglévő SHA frissítése)
  - Duplicate check (unique constraint védelem)
  - Activity log + SignalR broadcast
- `ProcessPullRequestEventAsync` - PR event feldolgozása:
  - opened/closed/merged/reopened/edited action kezelés
  - Létező PR frissítése (state, mergedAt, title)
  - Új PR task matching + PrLink létrehozás
  - Activity log + SignalR broadcast
- `MatchTasksAsync` - task kulcs keresés regex-szel:
  - Pattern: `/(?:^|[\s\[(\#])({projKey}-\d+)(?:$|[\s\])\.,!])/gi`
  - PM-123, #PM-123, [PM-123], (PM-123) mind felismeri

WebhookController - publikus webhook fogadó endpoint:
- `POST /api/git/webhook/{webhookToken}` - nincs JWT auth
- Token alapján integráció azonosítás
- Provider alapján signature validáció
- GitHub: `X-GitHub-Event` header alapján event routing
- GitLab: `X-Gitlab-Event` header alapján event routing
- Ping event -> `VerifyIntegrationAsync`
- Push event -> `ProcessPushEventAsync`
- PR/MR event -> `ProcessPullRequestEventAsync`

IGitService / GitService - unmatched kezelés és manuális hozzárendelés:
- `GetUnmatchedCommitsAsync` - TaskId=null commitok lekérése projekt alapján
- `GetUnmatchedPrsAsync` - TaskId=null PR-ok lekérése projekt alapján
- `AssignCommitToTaskAsync` - commit manuális hozzárendelése taskhoz
- `AssignPrToTaskAsync` - PR manuális hozzárendelése taskhoz

GitController - git kezelő endpointok:
- `GET /api/projects/{projectId}/git/unmatched-commits`
- `GET /api/projects/{projectId}/git/unmatched-prs`
- `POST /api/projects/{projectId}/git/commits/{commitId}/assign/{taskId}`
- `POST /api/projects/{projectId}/git/prs/{prId}/assign/{taskId}`

**Activity Log kiegészítések:**
- `Activity.ActorId` nullable - system eventeknél null
- `LogSystemActivityAsync` - actor nélküli activity logolás (GitHub/GitLab eventekhez)
- `GetActivitiesAsync` - null ActorId esetén "System" ActorName

**SignalR broadcasts:**
- `CommitLinked` - commit taskhoz kapcsolva
- `PrLinked` - PR taskhoz kapcsolva
- `IntegrationCreated` - új integráció létrehozva
- `IntegrationDeleted` - integráció törölve
- `IntegrationVerified` - ping event után verified
- `IntegrationUpdated` - token regenerálás / enable/disable / secret reset

**MinIO bucket struktúra:**
  project-manager/
  attachments/
  {projectId}/
  tasks/
    {taskId}/
      {fileId}{fileName}
  shared/
  {fileId}{fileName}  <- Team Resources

#### Frontend

**File Storage:**
- `attachmentApi.ts` - upload, download, delete task és projekt szintű attachmentekhez
- `AttachmentCard.svelte` - egy attachment megjelenítése (ikon, fájlnév, méret, feltöltő, letöltés, törlés)
- `TaskDetailModal` - Attachment szekció (feltöltés + AttachmentCard lista)
- `TeamResources.svelte` - projekt szintű dokumentumok + task attachmentek szekciókra bontva

**Git Integration:**
- `integrationApi.ts` - CRUD, regenerate, toggle, reset-secret endpointok
- `integrationStore.ts` - integrációk store (setIntegrations, updateIntegration, addIntegration, removeIntegration, clearIntegrations)
- `gitApi.ts` - unmatched commitok/PR-ok lekérése, manuális task hozzárendelés
- `CreateIntegrationModal.svelte` - provider select (GitHub/GitLab), repoFullName, webhookSecret input
- `IntegrationCard.svelte` - webhook URL másolás, beállítási útmutató, toggle, token regenerálás, secret reset, törlés, verified/unverified badge
- `CommitCard.svelte` - egy commit megjelenítése (SHA, üzenet, szerző, dátum, link)
- `PrCard.svelte` - egy PR megjelenítése (szám, cím, state badge, szerző, dátum, merge dátum, link)
- `GitView.svelte` - Git nézet: integráció státuszok, unmatched commitok és PR-ok manuális task hozzárendeléssel
- `TaskDetailModal` - Git szekció (CommitCard + PrCard lista)
- `ProjectSettings.svelte` - Git Integration szekció
- `AppLayout` - IntegrationCreated/Deleted/Verified/Updated SignalR kezelés, loadIntegrations projekt váltáskor

**Git Webhook Routing & Tesztelés**

*Routing:*
- Publikus endpoint: POST /api/git/webhook/{webhookToken} - nincs JWT auth
- Token alapú biztonság: csak érvényes, engedélyezett integration token fogadható el
- Elkülönített controller (WebhookController) - nem tartozik a projekt RBAC rendszeréhez
- ProjectNotArchivedFilter nem szükséges - webhook fogadás archivált projekten is működhet

*Lokális tesztelés ngrok-kal:*
- GitHub/GitLab nem éri el a localhost-ot -> ngrok tunnel szükséges
- `ngrok http 5178` -> ideiglenes publikus URL generálódik
- `API_BASE_URL` environment variable-be kell az ngrok URL
- Backend újraindítás szükséges az új URL felvételéhez
- Ingyenes ngrok fiók: minden indításkor új URL -> `API_BASE_URL` frissítendő
- Production-ban fix URL lesz -> ngrok nem szükséges

*Webhook verifikáció flow:*
- Integration létrehozás -> WebhookToken + WebhookSecret generálva
- User beállítja GitHub-on: Payload URL + Secret
- GitHub küld ping ->
- Backend validálja HMAC-SHA256 signature-t
- Sikeres -> IsVerified = true -> SignalR IntegrationVerified broadcast
- IntegrationCard-on Verified badge megjelenik

---

### Jövőbeli fejlesztések

**Biztonsági fejlesztések:**
- AES-256 titkosítás WebhookSecret tárolásához
  - `ENCRYPTION_KEY` environment variable
  - `AesEncryptionService` helper class
  - Visszafejtés webhook érkezésekor
- HashiCorp Vault integráció (production skálán)
- TOTP 2FA:
  - Bejelentkezéskor opcionális
  - Kritikus műveleteknél (secret reset, integráció törlés) kötelező
  - Google Authenticator kompatibilis (`Otp.NET` NuGet)

**Git fejlesztések:**
- GitLab webhook tesztelés
- PR státusz szinkronizálás AccessToken alapján (opcionális)
- Task matching kiterjesztése PR body-ra is
- Webhook edge case-ek:
  - PR title változtatás body-ban is keresés
  - Large push (50+ commit) batch optimalizáció
  - PR review events kezelése

## Statistics Dashboard & ECharts Integration

Statistics view with ECharts visualizations: task status distribution (pie chart), sprint burndown and burnup charts (line chart), team workload distribution (bar chart), sprint velocity over time, cumulative flow diagram (stacked area chart). Backend reporting endpoints using EF Core ORM queries. Filterable by sprint and date range.

### Elvégzett munkák

#### Backend

**TaskStatusHistory tábla - CFD alapja:**
- `TaskId`, `ColumnId` (nullable = Backlog), `Status`, `CreatedAt`
- `MoveTaskAsync`-ban minden oszlopváltásnál bejegyzés létrehozva
- History bejegyzések NEM törlődnek sprint lezáráskor - visszamenőleges statisztika megőrzése
- `ClosedAt` alapú védelem megakadályozza az újabb bejegyzések keletkezését lezárt taskoknál
- Migration: `AddTaskStatusHistory`

**ClosedAt alapú task védelem:**
- `MoveTaskAsync`: `ClosedAt != null` -> exception - lezárt sprint taskja nem mozgatható
- Konzisztens history megőrzés - lezárt sprint után nem keletkezhet új bejegyzés

**TaskMoved Activity Log:**
- Csak az utolsó oszlopba kerüléskor logolunk (`Action: "Completed"`)
- Közbülső mozgatások nem logolódnak - túl frequent esemény
- `isLastColumn` flag alapján döntés a `SaveChangesAsync` után

**IStatisticsService / StatisticsService:**

- `GetTaskStatusDistributionAsync(projectId, sprintId?)` 
  -> Task státusz eloszlás GroupBy MapsToStatus alapján
  -> Opcionális sprint szűrés

- `GetBurndownAsync(projectId, sprintId)`
  -> Naponta: RemainingTasks, TotalTasks, CompletedTasks
  -> Sprint.StartDate -> EndDate intervallum
  -> CompletedAt alapján számított napi előrehaladás
  -> Burndown és Burnup is ugyanebből az adatból frontend oldalon

- `GetWorkloadAsync(projectId, sprintId?)`
  -> Ki hány aktív (ClosedAt=null) taskot kezel
  -> TaskAssignment + User GroupBy
  -> Opcionális sprint szűrés

- `GetVelocityAsync(projectId)`
  -> Befejezett sprintek velocity adatai
  -> CompletedTasks count sprintenként
  -> Átlag velocity számítás frontend oldalon

- `GetCumulativeFlowAsync(projectId, dateFrom, dateTo)`
  -> Naponta státuszonként hány task volt adott állapotban
  -> TaskStatusHistory alapján
  -> Minden taskra az adott napig érvényes utolsó státusz

**StatisticsController:**
- `GET /api/projects/{projectId}/statistics/task-status?sprintId=`
- `GET /api/projects/{projectId}/statistics/burndown?sprintId=`
- `GET /api/projects/{projectId}/statistics/workload?sprintId=`
- `GET /api/projects/{projectId}/statistics/velocity`
- `GET /api/projects/{projectId}/statistics/cumulative-flow?dateFrom=&dateTo=`

**Döntések:**
- Burnup eltávolítva mint külön endpoint - ugyanaz az adat mint burndown, frontend kezeli
- DateTime UTC konverzió szükséges a CFD és burndown endpointoknál (PostgreSQL timestamp with time zone)
- Sprint + projekt szintű szűrés opcionális `sprintId` query paraméterrel

---

#### Frontend

**Telepített csomag:** `echarts`

**statisticsApi.ts:**
- `getTaskStatusDistributionAsync(projectId, sprintId?)`
- `getBurndownAsync(projectId, sprintId)`
- `getWorkloadAsync(projectId, sprintId?)`
- `getVelocityAsync(projectId)`
- `getCumulativeFlowAsync(projectId, dateFrom, dateTo)`

**Chart komponensek:**
- `TaskStatusPieChart.svelte` - donut chart, legend jobb oldalon vertikálisan, hash alapú szín generálás ismeretlen státuszokhoz
- `SprintBurndownChart.svelte` - burndown/burnup mód toggle, ideális vonal, ResizeObserver
- `TeamWorkloadChart.svelte` - gradient bar chart, felső label
- `VelocityChart.svelte` - gradient bar chart, átlag velocity vonal
- `CumulativeFlowChart.svelte` - stacked area chart, hash alapú szín generálás

**StatisticsView.svelte:**
- Sprint szűrő (task-status, burndown, workload)
- Dátum intervallum szűrő (CFD)
- Burndown/Burnup mód toggle
- Loading state minden chart-hoz külön
- Empty state kezelés (pl. "Válassz sprintet a burndown megjelenítéséhez")
- 2 oszlopos layout (pie + workload), teljes szélességű sorok (burndown, velocity, CFD)

**Technikai döntések:**
- Store nem szükséges - statisztikák csak StatisticsView-ban használtak
- ResizeObserver minden chart komponensben - reszponzív átméretezés
- `echarts.dispose()` onDestroy-ban - memory leak megelőzés
- Hash alapú szín generálás: ismeretlen státuszokhoz

### Jövőbeli fejlesztési lehetőség:
- Exportálás (PDF/PNG) ECharts beépített funkcióval

### Lexorank Hibás logika javítása! (sajnos hibás logika lett bemutatva az MVP előadáson)
#### A probléma
A `GetBetween` metódus long alapú számítással dolgozott, ami két helyen is hibás viselkedést okozott:
- Ha két szomszédos pozíció közé kellett beszúrni (pl. 0|a és 0|b), a különbség 1 volt, így nem fért be közbülső érték – ilyenkor a kód egyszerűen hozzáfűzte a `MIDDLE_CHAR`-t a stringhez (aa, aaa, stb.), ahelyett hogy numerikusan interpolált volna
- A long típus ~12 karakter hosszú pozíciónál túlcsordult (`36^12 ≈ long.MaxValue`), miközben a `MAX_POSITION_LENGTH = 50` volt beállítva

#### Javítások – LexorankService

**`GetBetween` – teljes újraírás**
String hozzáfűzés helyett hossz-növeléses BigInteger interpoláció: ha az aktuális hosszon nincs hely két érték között, a metódus eggyel hosszabb stringként próbálkozik, egészen `MAX_POSITION_LENGTH`-ig. Ha még így sem talál helyet, `InvalidOperationException`-t dob (rebalancing szükséges).
// Példa: 0|a és 0|b között
// Régi logika: 0|ai  (string hozzáfűzés)
// Új logika:   0|ai  (len=2: a0=360, b0=396, mid=378 -> "ai")

**`long` -> `BigInteger`**
A `ToBase10` / `ToBase36` metódusok ki lettek cserélve `ToBigInt` / `ToBigBase36` metódusokra, amelyek BigInteger-t használnak – így tetszőleges pozíció hosszon túlcsordulás nélkül működnek.

**`RebalancePositions` – javítás**
Az előző implementáció `step = 36 / (count+1)` képlettel dolgozott, ami 36+ task esetén duplikált pozíciókat generált. Az új verzió fix 6 karakteres (`REBALANCE_POSITION_LENGTH = 6`) pozíciókat generál `BigInteger`-alapú lépésszámítással (`36^6 ≈ 2 milliárd slot`).

**Bucket öröklés**
A `GetInitialPosition` és `GetMiddle` metódusok mostantól a meglévő pozíciók bucketjét öröklik át az explicit paraméter helyett, így a bucket rotáció konzisztensen megmarad mozgatáskor.

**`ToBigInt` – defenszív kisbetűsítés**
A Base36 karakter keresés előtt `.ToLower()` hívás történik, hogy nagybetűs karakter esetén se térjen vissza `-1` az IndexOf.

#### Javítások – `MoveTaskAsync`

**`try/catch` a pozíció számítás köré**
Extrém edge case-ben (ha `GetBetween` mégis `InvalidOperationException`-t dobna) a metódus automatikusan rebalance-ol és újra megpróbálja a pozíció számítást, így a felhasználó felé soha nem kerül ki a kivétel.

#### Javítások – `RebalanceColumnAsync`
**`Count == 0` early return**
Ha az oszlop üres, a metódus azonnal visszatér `SaveChanges` és SignalR hívás nélkül.

---

## Search/Filter, UI Polish & Responsive Design
Task search and filtering on the board (by assignee, priority, keyword, label). Activity log view with filtering by user and event type. Responsive UI refinements for desktop and notebook resolutions. Consistent spacing, color scheme, and typography across all views. Dark/light mode toggle in profile settings. Overview dashboard with personal task summary, overdue items, and recent activity.

### Elvégzett munkák

#### Backend

**Activity Log szűrés:**
- `GetActivitiesAsync` kiegészítve opcionális szűrő paraméterekkel: `entityType`, `actorName`, `dateFrom`, `dateTo`
- `IActivityService` interfész frissítve
- `ActivityController` frissítve query paraméterekkel
- DateTime UTC konverzió a dátum szűrőknél

---

#### Frontend

**Task Search & Filter (BoardView):**
- Kulcsszó keresés (title + taskKey alapján, real-time)
- Assignee szűrő (teamStore alapján)
- Prioritás szűrő (low/medium/high/critical)
- Label szűrő (projectStore.labels alapján)
- Határidő szűrő (lejárt / hamarosan lejár)
- Szűrők törlése gomb (csak aktív szűrő esetén látszik)
- Frontend only - nincs új backend endpoint
- Reaktív `filteredTasks` számítás AND logikával
- `distributeTasks(filteredTasks)` reaktív blokk

**Overdue / Due Soon / Completed vizuális jelzés:**
- `isOverdue` - piros border-left
- `isDueSoon` - sárga border-left
- `isCompleted` - zöld border-left + ikon
- Implementálva: `TaskCard.svelte`, `BacklogTaskCard.svelte`
- Dátum megjelenítés: dátum + óra:perc formátum

**Activity Log szűrés (ActivityFeed.svelte):**
- Felhasználó szűrő (actorName alapján)
- Entitás típus szűrő (Task/Sprint/Comment/Board/Column/Member/Project/Commit/PullRequest/Integration)
- Dátum intervallum szűrő (dateFrom/dateTo)
- Mai nap szűrő gomb toggle-lel
- Szűrők törlése gomb (isTodayFilter reset)
- Relatív időmegjelenítés pontos idővel (pl. "2 órája (14:35)")
- Régi bejegyzéseknél teljes dátum + idő

**Overview Dashboard (ProjectOverview.svelte):**
- Üdvözlő fejléc (displayName, projekt státusz, meta infók)
- Összefoglaló statisztika kártyák (OverviewStatCard.svelte):
  - Összes/kész/folyamatban taskok száma
  - Lejárt taskok száma
  - Aktív sprint progress
- Hozzám rendelt taskok lista (BacklogTaskCard showMenu=false)
  - Rendezés: overdue -> due-soon -> normal -> kész -> ABC
  - Scrollolható szekció
- Recent Activity szekció (ActivityFeed komponens újrafelhasználás)
  - Scrollolható szekció
- SignalR: TaskMoved, TaskCreated, TaskUpdated, TaskDeleted, SprintUpdated events
- Frontend only - meglévő store-ok alapján

**UI Strukturális változások:**
- `ProjectSettings.svelte` - füles navigáció: Általános / Labelek / Git, veszélyzóna szekció
- `TaskDetailModal.svelte` - füles navigáció: Részletek / Csatolmányok / Git / Kommentek, scrollolható szerkesztő mód, min-height az összeugrás ellen
- `UserSettingsModal.svelte` - témaváltó gomb sidebar aljára, aktív nézet kiemelése
- `SprintsView.svelte` / `ProjectBacklog.svelte` - összecsukható szekciók ChevronDown/ChevronRight ikonnal

**AppLayout megújítás:**
- Lucide ikonok a sidebar és topbar navigációban
- Összecsukható sidebar collapse gombbal
- Aktív nézet és aktív projekt kiemelése
- Téma toggle gomb (Sun/Moon) a sidebarban
- CSS variables használata hardcoded színek helyett
- Reszponzív sidebar: 220px -> 180px (1366px) -> 60px (768px)

**Theme System:**
- `themeStore.ts` - dark/light toggle, localStorage mentés
- `global.css` - CSS variables dark/light témához
- `App.svelte` - theme class alkalmazása `<html>` tagre
- `UserSettingsModal` - Megjelenés szekció dark/light toggle gombokkal
- `cssVars.ts` - utility helper ECharts CSS variable olvasáshoz
- ECharts komponensek: `getChartColors()` + `themeStore` reaktivitás témaváltáskor

**Responsive Design alapozás:**
- CSS variables breakpointonként (1366px, 768px, 480px):
  - `--sidebar-width`, `--topbar-height`, `--content-padding`
  - `--font-size-base`, `--font-size-sm`, `--font-size-xs`
  - `--modal-width`, `--modal-width-lg`
  - `--gap-sm`, `--gap-md`, `--gap-lg`
- Helper classok: `hide-mobile`, `show-mobile-only`, `hide-tablet`, `stack-mobile`, `full-width-mobile`

**UI Polish alapozás (global.css):**
- Egységes focus state-ek (`outline: 2px solid var(--accent-blue)`)
- Input/select/textarea focus box-shadow
- Smooth transitions buttonokon és form elemekon
- `.empty-state` és `.loading-state` helper classok
- Scrollbar stílus
- Alap tipográfia (h1-h4)

**Technikai döntések:**
- Szűrések frontend only ahol lehetséges (BoardView) - nincs extra backend load
- Reaktív `distributeTasks` blokk: `$: distributeTasks(filteredTasks)`
- `cssVars.ts`: ECharts nem fér hozzá CSS variable-okhoz direkten (mert az echarts options-ön keresztüli stílust használ) -> DOM API-n keresztül olvassuk
- Reszponzív CSS variables: csak `global.css` módosítás szükséges, később a teljes reszponzív designhoz
- Fokozatos UI megújítás: `global.css`-jelenleg mindenhol, de a responzibilitást megvalósítás még nincs kész.

### Jövőbeli fejlesztések

**UI Polish (következő iteráció):**
- `.empty-state` és `.loading-state` classok alkalmazása az összes komponensben
- Tablet/mobile layout finomítás (csak alapozás van)
- Focus state-ek tesztelése accessibility szempontból
- Transition animációk finomítása

**Funkcionális fejlesztések:**
- Activity Log: lapozás helyett infinite scroll
- BoardView: keresési eredmények számlálója

## Testing, Bug Fixes & Final Integration
(Régi leírás:)
Unit tests for relevant API endpoints and service layers (xUnit). Integration tests for database operations. End-to-end testing of critical user flows (task creation, board interaction, sprint management). Bug fixing and edge case handling. Full system integration testing across all components (frontend, backend, SignalR, MinIO, PostgreSQL). Performance review and query optimization where needed.
(Új átgondolt leírás:)
Unit tests for critical service layer components (xUnit). Bug fixes for known issues. Documentation of known limitations and planned improvements. Manual integration testing of critical user flows.

### Tervezett implementáció

#### Unit Tesztek (xUnit)

**LexorankService tesztek - KRITIKUS:**
Tesztelendő metódusok:

- GetMiddle: bucket öröklés prevPosition-ből
- GetMiddle: bucket öröklés nextPosition-ből
- GetMiddle: null prev és next esetén
- GetMiddle: csak prev esetén (increment)
- GetMiddle: csak next esetén (getbefore)
- GetBetween: pozíció közé kerülés
- GetBetween: hossz növelés ha nincs hely
- GetBetween: InvalidOperationException ha kimerül
- GetInitialPosition: bucket öröklés lastPosition-ből
- GetInitialPosition: null lastPosition esetén
- RebalancePositions: egyenletes elosztás
- RebalancePositions: helyes bucket használat
- NeedsRebalancing: hosszú pozíció esetén true
- HasCollision: egyező pozíciók esetén true

Elkészült (28 teszt):
- GetInitialPosition: null input, increment, bucket öröklés
- GetMiddle: null prev/next, két pozíció közé kerülés, bucket öröklés, közeli pozíciók hossznövelése
- GetBetween: legrosszabb eset (mindig ugyanoda szúr be 50-szer), soha nem dob kivételt
- NeedsRebalancing: rövid pozíció false, hosszú pozíció true, határesetek (50/51 karakter)
- HasCollision: egyező és különböző pozíciók
- RebalancePositions: helyes darabszám, rendezettség, helyes bucket, 100 task egyediség
- GetBucket / GetNextBucket: helyes értékek, wrap around

**Validátor tesztek:**
**CreateTaskDtoValidator:**

- Title: üres, túl hosszú
- Priority: érvényes/érvénytelen értékek
- EstimateInMinutes: negatív érték

**CreateProjectDtoValidator:**

- Name: üres, túl hosszú
- ProjKey: kisbetű, speciális karakter, túl rövid/hosszú

**CreateIntegrationDtoValidator:**

- Provider: érvénytelen provider
- RepoFullName: helytelen formátum
- WebhookSecret: túl rövid

Elkészült:
**CreateProjectDtoValidator tesztek:**
- Name: üres, túl hosszú, valid, pontosan 120 karakter
- ProjKey: üres, túl rövid/hosszú, kisbetű, speciális karakter, szóköz, valid esetek
- Description: túl hosszú, null, pontosan 1000 karakter

**CreateIntegrationDtoValidator tesztek:**
- Provider: üres, érvénytelen, GitHub, GitLab
- RepoFullName: üres, slash nélkül, csak slash, valid, kötőjel és pont
- WebhookSecret: üres, túl rövid, pontosan 15/16 karakter határeset, valid

**CreateSprintDtoValidator tesztek:**
- Name: üres, túl hosszú, valid
- Dátum logika: EndDate < StartDate, EndDate == StartDate, EndDate > StartDate
- Null dátumok kezelése
- Goal: túl hosszú, null, pontosan 500 karakter

#### Ismert Bugfixek (Észlelt és javított)

**1. LexorankService BigInteger refactor:**
- long -> BigInteger alapú számítás
- GetMiddle és GetInitialPosition bucket öröklés fix
- MoveTaskAsync try/catch InvalidOperationException fallback
- RebalanceColumnAsync Count == 0 early return

**2. ProjKey uniqueness fix:**
- Unique constraint eltávolítva
- CreateProjectAsync service szintű check eltávolítva

**3. TaskMoved completedAt fix:**
- completedAt hozzáadva board és projekt szintű broadcasthoz
- BoardView TaskMoved handler: null completedAt helyesen törli az értéket
- BoardView és SprintsView handler frissítve

**4. CreateTaskModal alapértelmezett oszlop fix:**
- Hiányzó alapértelmezett érték beállítva reaktív blokkal
- Első oszlop automatikusan kiválasztva modal megnyitáskor

**5. Login redirect bug:**
- Duplicate push('/app') eltávolítva
- Pending invite token kezelés try blokkba helyezve
- Sikertelen bejelentkezés nem irányít át

**6. TeamView végtelen loop fix:**
- lastRefreshTrigger változó hozzáadva
- loadMembers csak refreshTrigger értékváltozáskor fut
- Recursive loop megszüntetve: loadMembers -> setMembers -> subscribe -> loadMembers

**7. CompletedAt beállítás task létrehozáskor:**
- Ha task közvetlenül az utolsó oszlopba kerül létrehozáskor
- CompletedAt = DateTime.UtcNow beállítva
- Konzisztens MoveTaskAsync viselkedéssel

**8. Archivált projekt jelzés:**
- Sárga banner megjelenítése archivált projektnél a topbar alatt
- Egyértelmű visszajelzés hogy csak olvasható hozzáférés

**9. Projekt váltáskor automatikus Overview megnyitás:**
- activeView = 'overview' beállítva projekt váltáskor
- Overview automatikusan betölti az adott projekt adatait

#### Optimalizálások

**N+1 query javítások:**
- GetVelocityAsync: foreach -> egyetlen LINQ projekció
- GetTaskStatusDistributionAsync: in-memory GroupBy -> DB szintű GroupBy
- GetCumulativeFlowAsync: Include -> Select projekció, előre csoportosított history
- GetUnmatchedCommitsAsync / GetUnmatchedPrsAsync: két lekérdezés -> JOIN

**ColumnDefinition Soft Delete:**
- IsDeleted és DeletedAt mezők hozzáadva
- DeleteColumnAsync: hard delete -> soft delete
- Minden ColumnDefinition lekérdezés szűri a törölt oszlopokat
- TaskStatusHistory megőrzi a törölt oszlopok adatait a CFD-hez

**TaskStatusHistory pótlások:**
- CreateTaskAsync: kezdeti bejegyzés task létrehozáskor
- AssignTaskToBoardAsync: bejegyzés minden oszlopváltozáskor
- AssignTaskToSprintAsync: bejegyzés oszlopváltozáskor
- ActivateSprintAsync: bejegyzés minden sprint task mozgatásakor
- PlanSprintAsync: bejegyzés backlogba visszarakáskor
- CompleteSprintAsync: bejegyzés befejezetlen taskok backlogba kerülésekor

**TaskStatusHistory refactor:**
- Status mező eltávolítva - Column navigation property alapján számított
- Konzisztens adatok oszlop státusz változásakor
- Törölt oszlopok adatai megmaradnak a CFD-ben

**CFD Board szűrő:**
- Opcionális boardId paraméter hozzáadva GetCumulativeFlowAsync-hoz
- Statuses és histories egyaránt szűrve boardId alapján
- History bejegyzések a Column boardja alapján szűrődnek (nem task jelenlegi boardja)
- Board selector hozzáadva a StatisticsView CFD szekciójában

#### Ismert Limitációk & Tervezett Fejlesztések

##### SignalR Centralizálás (post-deployment):
Jelenlegi probléma:

Komponensenkénti SignalR regisztráció:
onDestroy leiratkozás -> nézetek közötti race condition
Teljes getTasksAsync() újratöltés sok eventnél
-> Felesleges DB lekérdezések és hálózati forgalom

Tervezett megoldás:

Centralizált event kezelés AppLayout szinten
Store-alapú kommunikáció komponensekkel
Event payload közvetlen feldolgozása store-ban
-> Csak a változott adat frissül
-> Jelentősen kevesebb hálózati forgalom


##### File Feltöltés Optimalizálás (post-deployment):
Jelenlegi problémák:

Fájl méret limit (ASP.NET Core alapból 30MB)
Content-Type validáció hiányosságok
Nagyobb fájloknál timeout lehetséges

Tervezett megoldás:

Méret limit konfiguráció .env-ből
Engedélyezett content-type-ok explicit listája
Chunked upload vagy presigned URL megközelítés


##### Egyéb tervezett fejlesztések:

- TOTP 2FA (bejelentkezés + kritikus műveletek)
- AES-256 WebhookSecret titkosítás
- HashiCorp Vault (production skálán)
- Redis backplane SignalR horizontális skálázáshoz
- PR body alapú task matching (pull_request.body mező)
- Invitation management TeamView-ban
- Team Workload szétválasztás:
  - Aktív load: aktív sprintben + boardon lévő taskok (ténylegesen folyamatban)
  - Tervezett load: sprinthez rendelt de még nem aktív, illetve backlogban lévő hozzárendelt taskok
  - Pontosabb képet ad a csapat tényleges vs tervezett terheléséről
- Git View sprint nézet:
  - Sprintenként csoportosított taskok megjelenítése
  - Taskokhoz rendelt commitok és PR-ok listája (CommitCard, PrCard)
  - Commit/PR átrendelés másik taskhoz ha hibásan lett hozzárendelve
  - Sprint szűrő selector a Git View-ban
  - Megvalósítható a meglévő TaskResponse.commitLinks/prLinks alapján
  - Új backend endpoint nem szükséges
- GitLab webhook teljes támogatás és tesztelés
- Git provider absztrakció refactor:
  - IGitProvider interface
  - GitHubProvider, GitLabProvider implementációk
  - Könnyen bővíthető új providerekkel (Bitbucket, Gitea stb.)

#### Manuális Tesztelési Területek
Kritikus user flow-k:

Task létrehozás -> board hozzárendelés -> sprint hozzárendelés -> mozgatás -> lezárás
Sprint lifecycle: Planning -> Active -> Completed
Git webhook: push -> commit matching -> PR -> merge
File feltöltés: task és projekt szintű
Team management: meghívó -> csatlakozás -> role változtatás
Statisztikák: burndown, velocity, CFD adatok helyessége

Checklist a tesztekről: TESTING.md (repó root-ban)

## Deployment, Documentation & Presentation Preparation
(Régi leírás:)
Docker Compose production configuration with HTTPS (Let's Encrypt) and optimized Nginx config. Final (MVP level) README with setup instructions, architecture overview, and API reference. Project documentation update (Functional and Technical Specification alignment with implemented features). Demo data preparation for presentation. Final smoke testing in production-like environment.
(Új átgondolt leírás:)
Hetzner VPS alapú production deployment Dokploy PaaS platformon. Cloudflare DNS + SSL (Full Strict) konfiguráció. SignalR WebSocket keepalive a Cloudflare timeout kezeléshez. README frissítés production deployment instrukciókkal. Final smoke testing production környezetben.

### Infrastruktúra döntések

**Platform:**
- **Szerver:** Hetzner VPS
- **Domain & DNS:** Cloudflare
- **PaaS:** Dokploy (self-hosted, Docker Compose alapú)

**Cloudflare konfiguráció:**
- Proxy: BE (Orange Cloud) - DDoS védelem, IP elrejtés
- SSL mód: Full Strict
- Dokploy automatikusan kezeli a Let's Encrypt tanúsítványt

**Miért Dokploy:**
- Beépített Traefik reverse proxy (WebSocket / SignalR támogatás)
- Automatikus Let's Encrypt megújítás
- Git-based auto deploy (push -> deploy)
- Environment variables kezelés UI-ból
- Docker Compose közvetlen import
- Beépített monitoring és logok
- Nginx és Certbot manuális konfiguráció NEM szükséges

**Domain struktúra:**
- app.trunkpeter.com -> Frontend (Svelte SPA)
- api.trunkpeter.com -> Backend API + SignalR hub

**Cloudflare + Let's Encrypt kombináció:**
- Cloudflare Proxy ON -> DDoS védelem, IP elrejtés
- Full Strict SSL mód -> Dokploy Let's Encrypt tanúsítvány szükséges
- certresolver neve Dokploy Traefik-ben: letsencrypt

---

### Tervezett implementáció

#### Docker Compose Production konfiguráció

**Szolgáltatások:**
services:
- api:          # ASP.NET Core production build
- db:           # PostgreSQL production konfiguráció
- minio:        # MinIO object storage
- Nginx és Certbot NEM kell - Dokploy Traefik kezeli

**Environment Variables production értékek:**
- JWT
JWT_SECRET=
- PostgreSQL
DB_HOST=
DB_PORT=
DB_NAME=
DB_USER=
DB_PASSWORD=
- MinIO
MINIO_ENDPOINT=
MINIO_ACCESS_KEY=
MINIO_SECRET_KEY=
MINIO_BUCKET=
- API
API_BASE_URL=
- SignalR keepalive
VITE_SIGNALR_KEEPALIVE_ENABLED=true
VITE_SIGNALR_KEEPALIVE_SECONDS=15
- Jövőbeli
ENCRYPTION_KEY=
REDIS_CONNECTION=

**ASP.NET Core production build:**
- ASPNETCORE_ENVIRONMENT=Production
- Health check endpoint (`/health`)
- Production logging konfiguráció

#### SignalR WebSocket keepalive

**Probléma:** Cloudflare 100 másodperces WebSocket timeout
Megoldás:
- 15mp-enként ping -> Cloudflare timeout sosem következik be
- Backend konfiguráció NEM szükséges
- Environment variable alapú kapcsoló

---

#### README kiegészítés a régebbi haladásra építve

**Tartalom:**
- Projekt áttekintés és funkciók listája
- Architektúra áttekintés (Backend, Frontend, Infrastructure)
- Development setup instrukciók
- Production deployment instrukciók
- Environment variables referencia
- API végpontok áttekintése
- Ismert limitációk és tervezett fejlesztések

---
#### Security Headers Implementáció
**Implementált fejlécek: Traefik middleware (frontend-security):**
- X-Frame-Options: DENY - clickjacking védelem
- Referrer-Policy: strict-origin-when-cross-origin
- Cross-Origin-Resource-Policy: same-origin
- Content-Security-Policy:
  - script-src 'self' - nincs unsafe-inline (Svelte build nem használ inline scriptet)
  - object-src 'none' - plugin tartalmak tiltása
  - frame-ancestors 'none' - CSP szintű clickjacking védelem
  - form-action 'self' - form submit csak saját domainre
  - connect-src kiegészítve API + WebSocket (wss://) domainnel

**Ismert kompromisszum:**
- style-src 'unsafe-inline' megmaradtak, Svelte komponensek inline style-t generálnak, eltávolítása törné a UI-t, túl sok munka lenne jelenleg.

**Security scannerek és eredmények:**
- MDN HTTP Observatory (https://developer.mozilla.org/en-US/observatory) 125/100-as A+ értékelés a scanner elvárásai alapján
- SSL Labs (https://www.ssllabs.com): SSL/TLS konfiguráció ellenőrizve
- OWASP ZAP Quick Scan: frame-ancestors és form-action hiány azonosítva és javítva
- OWASP ZAP Manual Scan: később

#### Production Smoke Testing

**Tesztelendő:**
- SSL tanúsítvány érvényessége (Full Strict) (SSL Labs scann alapján helyes és minden rendben)
- SignalR WebSocket kapcsolat HTTPS-en
- Cloudflare timeout nem következik be (keepalive teszt)
- MinIO fájl feltöltés/letöltés
- PostgreSQL kapcsolat és migrációk
- Git webhook fogadás éles URL-lel
- TESTING.md kritikus flow-k production környezetben

### Implementációs sorrend

1. Hetzner VPS bérlés + Dokploy telepítés (kész)
  - Dokploy telepítés: curl -sSL https://dokploy.com/install.sh | sh
  - Docker Swarm manuális init szükséges volt: docker swarm init --advertise-addr {IP}
2. Cloudflare DNS beállítás (A record -> Hetzner IP) (kész)
  - app.trunkpeter.com -> Frontend
  - api.trunkpeter.com -> Backend API
3. Docker Compose production konfiguráció kiegészítése
  - Network konfiguráció: dokploy-network (Traefik) + default (belső kommunikáció)
  - Minden service saját redirect middleware-t kap (Traefik Docker provider limitáció)
4. SignalR keepalive implementálás (frontend) (kész)
  - VITE_API_URL environment variable hub URL-hez
  - VITE_SIGNALR_KEEPALIVE_ENABLED / VITE_SIGNALR_KEEPALIVE_SECONDS
  - ImportMetaEnv type declaration (vite-env.d.ts)
5. Health check endpoint hozzáadása (backend)
6. Production .env összeállítása
7. Dokploy-ba Docker Compose import + env vars beállítás
  - Minden env var explicit megadandó a docker-compose environment szekciójában
8. First-time setup: DB migráció, MinIO bucket létrehozás
9. Cloudflare SSL Full Strict beállítás
10. Git webhook URL frissítés éles domain-re (kész volt, invite-esetében volt elmaradás)
11. Production smoke testing (TESTING.md alapján)
12. README production deployment instrukciók megírása

#### Build & Deployment stratégia

**Megközelítés: Dokploy beépített build**
- Dokploy figyeli a GitHub repót
- Push esetén Dokploy lehúzza a kódot és buildelel Dockerfile alapján
- Újraindítja a service-t automatikusan
- Minden konfiguráció Dokploy UI-ból kezelhető
- GitHub Actions nem szükséges (később könnyen hozzáadható)

**Infrastruktúra döntések:**
- Lokális: `docker-compose.yml` változatlan (postgres + minio)
- Production: `docker-compose.prod.yml` (postgres + minio + api + Traefik)
- Production fájlok NEM kerülnek git-be (.gitignore)
- Production fájlok közvetlenül a szerveren hozandók létre

**Docker fájlok:**
- `backend/Dockerfile` - ASP.NET Core production build
- `frontend/Dockerfile` - Svelte production build + static serving

#### Ismert gotchák és megoldások

**Dokploy environment variables:**
- Minden változót explicit kell a docker-compose environment szekciójában megadni
- Csak a docker-compose-ban felsorolt változók kerülnek a konténerbe, ami nincs azt a környezet nem teszi elérhetővé az instance számára

**Traefik middleware scope:**
- Docker provider esetén middleware-ek service-specifikusak
- Minden service saját redirect middleware-t kap egyedi névvel
- Pl.: api-https-redirect, frontend-https-redirect

**Docker network:**
- API-nak mindkét network-ön kell lennie:
  - dokploy-network: Traefik látja
  - default: postgres/minio belső kommunikáció

**PostgreSQL migration:**
- depends_on healthcheck
- Retry logika szükséges, ne egyből induljon újra (10 retry)

**ASP.NET Core .env betöltés:**
- Production-ban NE töltsük be a .env fájlt
- ASPNETCORE_ENVIRONMENT=Production esetén kihagyandó
- Docker environment variables közvetlenül elérhetők

**Invite link URL:**
- FRONTEND_URL environment variable alapján generálandó
- Ne legyen hardcode-olva localhost:5173

**SSH hozzáférés új gépről meglévő Hetzner szerverhez:**
- Hetzner felületen utólag hozzáadott SSH kulcs NEM kerül fel automatikusan a már futó szerverre, csak szerver létrehozásakor adott kulcsok kerülnek be automatikusan
- Megoldás: Rescue System bekapcsolása, rescue módban manuális felvétel, ujraindítás

**(After MVP - starting point)**
## SignalR Architecture Refactor
Centralized SignalR event handling at AppLayout level. Direct store updates from event payloads instead of full API reloads. Redis backplane support for horizontal scaling. Migration from dual-group (board + project) to single project-level broadcasting.

### Tervezett implementáció

#### Backend változások

**Broadcast egységesítés:**
- Összes event projekt szintű csoportba kerül (project-{projectId})
- board-{boardId} csoport eltávolítva
- joinBoard / leaveBoard Hub metódusok eltávolítva
- TaskCreated projekt szintű broadcast + position mező hozzáadva
- TaskMoved payload kiegészítve (boardId, sprintId, completedAt)
- TaskUpdated payload csak módosítható mezőket tartalmaz (title, description, priority, dueDate, estimateInMinutes) - teljes DTO helyett kompakt payload, mivel label/assignee/attachment változások saját dedikált eventeken érkeznek
- Összes service payload standardizálva (BoardUpdated description, ColumnCreated WipLimit, CommentAdded createdById, TaskLabelAdded/Removed labelId, SprintCreated teljes payload, stb.)
- ProjectDeleted broadcast hozzáadva

**Endpoint optimalizálások:**
- `GET /api/projects/{id}/tasks?scope=initial`
  -> Backlog + Active + Planning sprint taskok egy kérésben
  -> scope=initial névkonvenció egységes mindhárom endpointon
- `GET /api/projects/{id}/sprints?scope=initial`
  -> Csak Active + Planning sprintek projekt megnyitáskor
  -> scope=completed: Completed sprintek lazy load SprintsView-ban
- `GET /api/projects/{id}/boards?scope=initial`
  -> Board + oszlopok egy kérésben (columns mező a BoardResponseDto-ban)

**Redis Backplane (production):**
- docker-compose.prod.yml: redis:alpine service + redis_data volume + pma-internal network
- docker-compose.yml (lokális): redis:alpine service ports: 6379:6379 fejlesztési teszteléshez
- Program.cs: REDIS_CONNECTION env var jelenlétében aktiválódik az AddStackExchangeRedis()
- ChannelPrefix: "ProjectManager" (több app ugyanazon Redis-en)
- Microsoft.AspNetCore.SignalR.StackExchangeRedis NuGet csomag telepítve
- Fejlesztésben nem szükséges - csak production horizontális skálázásnál

---

#### Frontend változások

**Architektúra döntés - Store alapú megközelítés event store-ok helyett:**

Eredetileg külön event store-ok lettek tervezve (taskEventStore, sprintEventStore stb.) 
mint közvetítő réteget a SignalR és a meglévő store-ok között. 

Végül ezt a réteget implementáció közben feleslegesen komplexnek találtam:
- A meglévő store-ok közvetlenül kapják a handle metódusokat
- Az AppLayout -> signalRClientService -> store.handleXxx() lánc elegendő
- Kevesebb kód, könnyebb debuggolás, ugyanolyan hatékony

**Store bővítések handle metódusokkal:**
- taskStore: handleTaskCreated/Updated/Moved/Deleted/Rebalanced/AssigneeAdded/Removed/LabelAdded/Removed/CommitLinked/PrLinked
- sprintStore: handleSprintCreated/Updated/Deleted
- boardStore: handleBoardCreated/Updated/Deleted + handleColumnCreated/Updated/Deleted/Reordered
- projectStore: handleProjectUpdated/Archived/Unarchived/Deleted + handleLabelCreated/Deleted
- teamStore: handleMemberAdded/Removed/RoleUpdated
- integrationStore: handleIntegrationCreated/Updated/Verified/Deleted
- activityStore: liveActivities (max 50, SignalR) + pagedActivities (API, lapozható) szétválasztva

**signalRClientService.ts (új fájl, a meglévő signalRService.ts-re építve):**
- Egyetlen helyen az összes SignalR event regisztráció
- Minden event -> megfelelő store.handleXxx() hívás
- MemberRemoved speciális kezelés: bejelentkezett user eltávolításakor navigáció
- AppLayout csak registerSignalREvents() / unregisterSignalREvents() hívásokat tartalmaz

**AppLayout - Centralizált event kezelés:**
- Összes SignalR event az AppLayout-ban regisztrálva (signalRClientService.registerSignalREvents metódussal)
- Komponensek (Nagyrészt) NEM regisztrálnak SignalR eventeket
- signalRClientService.registerSignalREvents() az onMount-ban
- signalRClientService.unregisterSignalREvents() az onDestroy-ban és handleLogout-ban
- joinBoard / leaveBoard hívások eltávolítva mindenhonnan
- Projekt váltáskor párhuzamos Promise.all initial load
- authStore.subscribe alapú SignalR kapcsolódás (token biztosan elérhető)

**Komponensek migrálása (signalRService.on/off eltávolítva):**
- BoardView: összes SignalR handler eltávolítva, store-okból olvas, egyéb egyszerűsítések
- SprintsView: összes SignalR handler eltávolítva, taskStore + sprintStore subscribe
- ProjectOverview: összes SignalR handler eltávolítva, store-okból olvas
- TeamView: összes SignalR handler eltávolítva, teamStore subscribe
- ProjectSettings: onMount és refreshProject eltávolítva, store-ok kezelik a frissítést
- GitView: CommitLinked/PrLinked komponens szintű kezelés marad (lokális unmatched lista)
- ActivityFeed: SignalR handler eltávolítva, activityStore liveActivities figyelése
- CommentSection: komponens szintű SignalR kezelés marad (csak nyitott task kommentjei)

**SprintCard és SprintsView kiegészítések:**
- SprintCard összecsukható (Completed sprintek alapból összecsukva)
- Completed sprintek lazy load: scope=completed API hívás első megnyitáskor
- Completed sprint taskok lazy load: "Taskok betöltése" gomb SprintCard-ban
- tasksLoaded prop: megkülönbözteti a "nincs task" és "még nem töltöttük be" állapotokat

**Projekt megnyitáskor párhuzamos betöltés:**
- A frontenden egy Promise-ban kérjük le a szükséges alap adatokat (Nem egy GOD endpoint hanem a meglévő endpointok hívása párhuzamosan).

**Lazy loading stratégia:**
Azonnal (projekt megnyitáskor):
- Aktív sprint taskjai
- Projekt backlog taskjai
- Aktív + Planning sprintek
- Összes board + oszlop
- Labelek, tagok, integrációk
Igény szerint:
- Completed sprint taskjai (SprintsView megnyitáskor)
- Completed sprintek listája (SprintsView megnyitáskor)
- Statistics adatok (StatisticsView megnyitáskor)

---

### Implementációs sorrend (elvégezve)

Backend:
1. Payload standardizálás minden service-ben 
2. board-{boardId} broadcast csoport eltávolítása 
3. Összes event projekt szintű csoportba migrálása 
4. scope paraméter: tasks, sprints, boards endpointokon 
5. Redis backplane konfiguráció 

Frontend:
6. Store handle metódusok implementálása 
7. signalRClientService létrehozása 
8. AppLayout refactor: párhuzamos initial load, centralizált SignalR 
9. BoardView refactor 
10. SprintsView refactor + lazy loading 
11. ProjectOverview refactor 
12. TeamView refactor 
13. ProjectSettings refactor 
14. ActivityFeed refactor + activityStore 
15. GitView egyszerűsítés 
16. SprintCard összecsukható + taskok lazy load 

### Megvalósult előnyök
- Board váltás azonnali (nincs API hívás)
- Nincs race condition nézetek váltásakor
- Kevesebb hálózati forgalom (payload alapú frissítés, nem teljes újratöltés)
- Komponensek könnyen cserélhetők/tesztelhetők (store-okból olvasnak)
- Horizontálisan skálázható (Redis backplane)
- Egységes event kezelés egy helyen (signalRClientService)
- Lazy loading -> gyorsabb kezdeti betöltés
- activityStore: live + paged szétválasztás, értesítési rendszer alapja

### Ismert korlátok és kompromisszumok
- Completed sprint taskok nem töltődnek be automatikusan -> manuális "Taskok betöltése" gomb szükséges ha vissza akarjuk nézni a régebbi Sprintek taskjait
- ActivityFeed szűrés továbbra is API alapú (kliens oldali szűrés hiányos adatokon félrevezető lenne)
- GitView unmatched commit/PR lista komponens szintű SignalR kezelés marad -> minden megnyitáskor API hívás
- CommentSection komponens szintű SignalR kezelés marad -> csak nyitott task kommentjei frissülnek
- Redis backplane csak production-ban aktív -> lokális fejlesztésben single-instance működés is lehetséges
- Attachment broadcast még nincs implementálva -> fájl feltöltés/törlés nem frissül real-time más felhasználóknál

## Security Hardening (TOTP 2FA) 
AES-256 encryption for WebhookSecret storage with server-side master key. TOTP 2FA implementation for login and critical operations (Google Authenticator compatible). Considering HashiCorp Vault integration for production-scale secret management.

### Elvégzett implementáció

#### AES-256 WebhookSecret titkosítás

**Cél:** A webhook secret-ek plain text helyett titkosítva kerüljenek az adatbázisba. (Minimális védelem)

**Implementáció:**
- IEncryptionService + EncryptionService - AES-256-GCM alapú titkosítás
- Minden Encrypt hívás random 12 byte nonce-t generál
- Visszatérési formátum: `nonce || ciphertext || authTag` (base64 string)
- `ENCRYPTION_KEY` env var: pontosan 32 byte, base64 kódolt
  - Soha nem kerül git-be
  - Soha nem kerül ugyanabba a backupba mint a DB
- App induláskor fail-fast validáció: ha kulcs nem pontosan 32 byte -> app nem indul el
- `System.Security.Cryptography.AesGcm` - .NET beépített implementáció, nincs extra dependency

**IntegrationService:**
- CreateIntegrationAsync: WebhookSecret mentése előtt Encrypt()
- ResetWebhookSecretAsync: WebhookSecret mentése előtt Encrypt()
- Decrypt hibakezelés: AuthTag validáció bukásakor explicit exception (nem silent fail)
- Migration script: app induláskor egyszer fut, meglévő plain text secret-eket titkosítja
  - Detektálás: Decrypt() hívással - ha sikeres már titkosított, ha hibát dob plain text

**GitWebhookService:**
- HMAC validáció előtt Decrypt() hívás
- Decryptelt secret csak a HMAC számítás idejére él memóriában (local változó)
- Nem cache-elhető, nem logolható
- HMAC összehasonlítás constant-time compare-rel: CryptographicOperations.FixedTimeEquals()
- ValidateGitLabSignature fix: korábban globális env var-t használt, most integration-specifikus titkosított secret-et használ

---

#### TOTP 2FA

**Cél:** Opcionális kétfaktoros hitelesítés Google Authenticator kompatibilis TOTP tokenekkel.

**Backend:**
- Otp.NET NuGet csomag
- User modell kiegészítés: TotpSecret, IsTotpEnabled mezők + migration
- Új endpointok:
  - POST /api/auth/totp/setup -> TOTP secret + otpauth:// URI generálás
  - POST /api/auth/totp/verify -> token validáció és 2FA aktiválás
  - POST /api/auth/totp/disable -> 2FA kikapcsolás
  - POST /api/auth/totp/login -> TOTP token + credentials validálás -> JWT visszaadás
- Login endpoint módosítás:
  - Ha IsTotpEnabled -> JWT nem kerül visszaadásra, helyette requiresTotp: true flag
    - Ez megakadályozza hogy a TOTP második lépés kikerülhető legyen
- UserProfileDto és MeAsync kiegészítve IsTotpEnabled mezővel

**Frontend:**
- qrcode npm csomag QR kód generáláshoz
- Regisztrációkor felugró kérdés: "Szeretnél 2FA-t beállítani?"
  - Igen -> QR kód megjelenítés -> Google Authenticator scan -> token verify -> aktiválás
  - Nem -> később UserSettings-ben elérhető
- Bejelentkezéskor ha IsTotpEnabled:
  - Email + jelszó után -> TOTP token megadása külön képernyőn
- Bezárható banner bejelentkezés után ha 2FA nincs beállítva:
  - "Javasoljuk a kétfaktoros hitelesítés beállítását a biztonságod érdekében!"
- UserSettings: 2FA beállítás / kikapcsolás tab
  - QR kód megjelenítés + manuális kód másolása (copy ikon -> pipa ikon visszajelzés)
  - Token verify lépés
  - 2FA kikapcsolás ConfirmModal-lal
  - Státusz jelző (zöld ha aktív)
  - authStore frissítése TOTP enable/disable után
- Login.svelte: TOTP második lépés képernyő ha requiresTotp: true
- Regisztrációkor felugró 2FA beállítási folyamat (prompt -> setup -> verify -> success lépések)
- Bezárható banner ha 2FA nincs beállítva (userId alapú localStorage perzisztencia)

#### Email Verification & Password Reset

**Cél:** Email megerősítés regisztrációkor és elfelejtett jelszó funkció.

**Email infrastruktúra:**
- **Production:** Resend (https://resend.com) - ingyenes tier 3000 email/hó, nem kell hitelkártya
- **Fejlesztés (opcionális):** Mailhog Docker konténer - fake SMTP szerver, web UI-on láthatók a küldött emailek, valódi email nem kerül ki

- IEmailService interface - provider-független absztrakció (könnyen cserélhető SendGrid, Mailgun stb.-re)
- ResendEmailService - production email küldés Resend API-n keresztül
- ConsoleEmailService - fejlesztői mód, konzolra írja az email tartalmát, nem küld valódi emailt (Pozitívum hogy nagyon egyszerűvé teszi a dolgokat, viszont az email HTML felépítését később kellhet finomhangolni amennyiben nem felel meg)
- RESEND_API_KEY env var jelenléte alapján aktiválódik a Resend - ha nincs beállítva, Console service fut
- Resend domain verification: SPF + DKIM DNS rekordok Cloudflare Autoconfigure-rel beállítva
- Mailhog (opcionális, tervezett): fake SMTP szerver lokális fejlesztéshez

**Email megerősítés:**
- User modell: IsEmailVerified, EmailVerificationToken mezők + migration
- RegisterAsync: token generálás + SendEmailVerificationAsync() hívás
- GET /api/auth/verify-email?token=... -> IsEmailVerified = true, token törlése
- POST /api/auth/resend-verification -> új token generálás + email újraküldés
- Lazább megközelítés: nem verified user is be tud lépni, de banner figyelmeztet
- Frontend:
  - /verify-email route: loading/success/error állapotok Lucide ikonokkal
  - Regisztrációkor emailNotice lépés a TOTP prompt előtt
  - Email verification banner AppLayout-ban (kék, bezárható, userId alapú localStorage)
  - UserSettings Biztonság tab: email státusz + resend gomb
  - Modal megnyitáskor meAsync() hívás -> friss adatok a backendről

**Elfelejtett jelszó:**
- PasswordResetToken modell: Id, UserId, Token, ExpiresAt (1 óra), IsUsed + migration
- ForgotPasswordAsync: régi tokenek érvénytelenítése, új token generálás, email küldés
  - Biztonsági okokból mindig OK választ ad (nem deríthető ki hogy létezik-e az email)
- ResetPasswordAsync: token validálás + lejárat ellenőrzés + jelszó frissítés + token érvénytelenítés
- POST /api/auth/forgot-password -> email küldés (public endpoint)
- POST /api/auth/reset-password -> jelszó frissítés (public endpoint)
- Frontend:
  - ForgotPassword.svelte: email input + elküldve visszajelzés
  - ResetPassword.svelte: jelszó validáció + sikeres visszajelzés + automatikus átirányítás
  - link Login oldalon a jelszó input alatt

**Env vars:**
RESEND_API_KEY=re_xxxxxxxxxxxx
EMAIL_FROM=noreply@yourdomain.com

#### HashiCorp Vault (elhalasztva)
(alsóhang tól komplex, nem annyira éri meg ha csak self hosted megoldást nézünk, külső service-ek pedig nem voltak beletervezve a budgetbe)

Scope-on kívül a jelenleg projektben. Az `ENCRYPTION_KEY` és egyéb szenzitív env var-ok megfelelő biztonságot nyújtanak production skálán. Vault integráció csak akkor indokolt ha több szolgáltatás, több környezet és audit log igény merül fel. (Valamiféle audit vagy logololás általánosan még szóba jöhet viszont könnyebb menedzsment érdekében)

### Implementációs sorrend

**Elvégzett:**
1.  EncryptionService implementáció (IEncryptionService, AES-256-GCM)
2.  Program.cs: ENCRYPTION_KEY betöltés, fail-fast validáció, DI regisztráció
3.  IntegrationService: Encrypt mentéskor, Decrypt olvasáskor
4.  GitWebhookService: Decrypt + FixedTimeEquals HMAC validáció
5.  Migration script: meglévő plain text secret-ek titkosítása
6.  User modell: TotpSecret, IsTotpEnabled mezők + migration
7.  Otp.NET csomag telepítése
8.  TOTP endpointok implementálása
9.  Login endpoint módosítása (requiresTotp flag)
10. Frontend: login TOTP lépés, UserSettings Biztonság tab, authStore frissítés
11. Regisztrációkor TOTP felugró kérdés (prompt/setup/verify/success flow)
12. Bezárható 2FA banner AppLayout-ban (userId alapú localStorage)
13. IEmailService + ResendEmailService + ConsoleEmailService
14. Resend domain verification (Cloudflare Autoconfigure)
15. User modell: IsEmailVerified, EmailVerificationToken + migration
16. Email verification endpointok (verify-email, resend-verification)
17. Email küldés regisztrációkor
18. PasswordResetToken modell + migration
19. Forgot-password + reset-password endpointok
20. Frontend: verify-email oldal, forgot-password oldal, reset-password oldal
21. Login: "Elfelejtett jelszó?" link
22. Register: emailNotice lépés + email verification banner AppLayout-ban
23. UserSettings Biztonság tab: email státusz + resend gomb

## Team & Project Improvements
Invitation management in TeamView (list, copy, delete invites). Team Workload split: active load (tasks in active sprint on board) vs planned load (sprint-assigned or backlog tasks).

### Elvégzett implementáció

#### Invitation Management

**Backend:**
- GetInvitationsAsync: meghívók listázása projekt alapján, csökkenő létrehozási sorrendben
- DeleteInvitationAsync: meghívó törlése token alapján
- GET /api/projects/{id}/members/invites endpoint (ProjectAdmin jogosultság)
- DELETE /api/projects/{id}/members/invites/{token} endpoint (ProjectAdmin jogosultság)

**Frontend:**
- InviteCard komponens: meghívó URL link, másolás (copy->check ikon), törlés ConfirmModal-lal
  - Lejárt/limit elért badge megjelenítés (zöld/piros/sárga)
  - Szürke megjelenítés lejárt meghívóknál
- TeamView toolbar: Meghívás gomb mellé "Meghívók" toggle gomb
- Lazy load: meghívók csak első megnyitáskor töltődnek le
- Frissítés gomb a meghívók szekciójában
- Csak Admin/Owner felhasználóknak látható

#### Bugfix
- SignalR újracsatlakozás bug javítva: signalRConnected flag resetelése logout-kor 
(Ez egy az utóbbi fejezetek alatt érzékelt probléma volt azonban nem volt biztosan beazonosítva hogy mikor jön elő, ezért csak most lett javítva, a bug maga valószínüleg a SignalR Architecture Refactor fejezet alatt jöhetett létre - amikor a teljes rendszer új megoldásra váltott a kapcsolatok terén)
  - Symptom: második bejelentkezés (két külön felhasználóval egymás után) után üres/szürke képernyő, F5 szükséges
  - Fix: handleLogout-ban signalRConnected = false

---

### Halasztott implementáció

#### Team Workload (Multi-Sprint Analytics fejezetbe)
Az aktív sprint tagonkénti terhelés megjelenítése és a backlog összesített statisztikák halasztva, mivel:
- Completed sprint statisztikák helyesen csak sprint snapshot-tal valósíthatók meg
- A továbbvitt taskok (carried over) nyomon követése backend támogatást igényel
- A Multi-Sprint Analytics fejezet úgyis tervez historikus sprint adatokat

## Scalability & Concurrency
Optimistic and pessimistic concurrency control for concurrent modifications. Presigned URL approach for instance-independent file uploads. Horizontal scaling with multiple backend instances behind Nginx load balancer.

### Tervezett implementáció

#### Concurrency Control

**Optimistic Concurrency (PostgreSQL xmin system column):**

Azon entitásoknál ahol több felhasználó egyszerre interaktálhat:
- Task -> mozgatás, szerkesztés, sprint/board hozzárendelés
- Column -> szerkesztés, átrendezés
- Sprint -> státusz változás, szerkesztés
- Board -> szerkesztés

PostgreSQL xmin system column használata concurrency token-ként:
- Minden sornak van egy implicit xmin értéke ami automatikusan változik UPDATE-nél
- EF Core IsConcurrencyToken() + HasColumnName("xmin") + HasColumnType("xid") konfiguráció
- [Timestamp] attribútum NEM használható PostgreSQL-en (SQL Server specifikus)
- Migration: AddColumn<uint>("xmin") sorokat el kell távolítani - xmin system column, nem kell létrehozni
- uint típus a C# modellben, number a TypeScript interface-ekben
- Frontend minden szükséges API hívásban elküldi a rowVersion-t
- Backend OriginalValues["xmin"] beállítás -> EF Core ellenőrzi mentéskor
- Conflict esetén: DbUpdateConcurrencyException -> 400 Bad Request -> "próbáld újra" üzenet

**Pesszimista Lock (Serializable tranzakció):**

Kritikus műveleteknél ahol üzleti szabály sérülhet vagy több sor módosul egyszerre:
- RebalanceColumnAsync -> oszlop összes taskjának position frissítése
- ActivateSprintAsync -> egyszerre csak egy aktív sprint lehet projektenként
- CompleteSprintAsync -> befejezetlen taskok áthelyezése
- PlanSprintAsync -> taskok visszahelyezése backlogba
- OrderColumnsAsync -> kétlépéses pozíció frissítés (-1 -> végleges)

**Sprint lifecycle broadcast javítások:**
- ActivateSprintAsync, PlanSprintAsync, CompleteSprintAsync -> TaskMoved broadcast minden érintett taskra
- Sprint lezárásakor carry-over taskok az első oszlopból kezdenek (egységes viselkedés)
- TaskStatusHistory bejegyzés minden sprint lifecycle változáskor
- completedAt = null visszatervezéskor és carry-over esetén

**SignalR broadcast javítások:**
- Minden broadcast explicit rowVersion = entity.xmin névvel küldi az értéket
- C# shorthand property syntax (entity.Xmin) helyett explicit naming szükséges
- Frontend handleColumnsReordered position szerinti rendezést végez a store frissítéskor (kiemelne mert ez több kihívás volt mint vártam)

---

#### Presigned URL File Upload

**Probléma a jelenlegi megközelítéssel:**
- File stream az API instance memóriáján megy át
- Nagy fájloknál memory spike
- Párhuzamos feltöltések memory exhaustion-t okozhatnak
- Nem skálázható több instance esetén

**Aszimmetrikus architektúra:**

Feltöltés: Client -> MinIO (direkt, API bypass-olva)
Letöltés: Client -> API -> MinIO (streaming proxy, friss auth-ellenőrzéssel)

A két irány különböző kockázati profillal rendelkezik ezért különböző védelmi mechanizmust kap:
- Feltöltésnél a kockázati ablak rövid életű (2 perc) és jól behatárolható
- Letöltésnél nincs megosztható/kiszivárogtatható URL, minden kérés friss auth-ellenőrzésen megy át

**Feltöltési flow:**
1. Client -> API: fileName, contentType, fileSize
2. API: jogosultság + fájlméret + content-type whitelist ellenőrzés
3. API -> MinIO: presigned PUT URL generálás (2 perces TTL)
4. API -> Client: presignedUrl, storageKey, expiresAt
  - PresignedUrlLog DB bejegyzés létrehozása (orphan cleanup-hoz)
5. Client -> MinIO: direkt feltöltés (bypass-olja az API-t!)
6. Client -> API: confirm (storageKey, fileName, contentType, fileSize)
7. API -> MinIO: StatObject -> tényleges méret/típus ellenőrzés
  (ez a tényleges méretkorlát-kikényszerítés, presigned PUT nem támogatja)
8. API -> DB: Attachment rekord létrehozása
9. API -> SignalR broadcast

**Letöltési flow:**
1. Client -> API: GET /attachments/{id}/download (JWT-vel)
2. API: friss jogosultság ellenőrzés (project tagság)
3. API -> MinIO: stream lekérés
4. API -> Client: 
   - Content-Disposition: attachment -> böngésző letöltésre kényszeríti (stored XSS védelem scan nélkül)
   - X-Content-Type-Options: nosniff -> MIME-sniffing védelem

**Endpoint megállapodások:**
Presigned URL generálás (task és projekt szintű):
- POST /api/projects/{projectId}/tasks/{taskId}/attachments/presigned
- POST /api/projects/{projectId}/attachments/presigned
- Request: { fileName, contentType, fileSize }
- Response: { presignedUrl, storageKey, expiresAt }

Confirm (task és projekt szintű):
- POST /api/projects/{projectId}/tasks/{taskId}/attachments/confirm
- POST /api/projects/{projectId}/attachments/confirm
- Request: { storageKey }
- Response: AttachmentResponseDto
- Védelem: unique constraint storageKey-en + duplikált confirm ellenőrzés

Download (egységes, task és projekt szintű egyaránt):
- GET /api/projects/{projectId}/attachments/{id}/download
- Streaming proxy, sosem látja a kliens a MinIO URL-t
- Content-Disposition: attachment + X-Content-Type-Options: nosniff

Delete (egységes):
- DELETE /api/projects/{projectId}/attachments/{id}

**MinIO konfiguráció:**
- Community Edition -> csak globális CORS (nem per-bucket)
- MINIO_API_CORS_ALLOW_ORIGIN: ${FRONTEND_URL}
- MINIO_SERVER_URL: ${MINIO_PUBLIC_URL} -> publikus presigned URL generáláshoz
- Két MinIO kliens a backendben:
  - Belső műveletek (upload, download, delete): minio:9000
  - Presigned URL generálás: files.trunkpeter.com (signature a publikus URL-re)
- files.trunkpeter.com Traefik route + Cloudflare DNS A rekord szükséges

**Orphan fájlok kezelése:**
- PresignedUrlLog tábla tárolja a generált presigned URL-eket
- OrphanCleanupJob (BackgroundService, PeriodicTimer alapú)
- Default futási intervallum: 24 óra (ORPHAN_CLEANUP_INTERVAL_HOURS env var)
- Csak azokat törli ahol expiresAt + 15 perces puffer már lejárt
  (edge case: késett confirm hálózati döcögés esetén)
- Két replika esetén race condition minimális -> EF Core tranzakció véd

**Adatbázis változások:**
- Attachment tábla: StorageKey unique constraint (duplikált confirm ellen)
- PresignedUrlLog tábla (új): StorageKey, ExpiresAt, Confirmed, CreatedAt, ProjectId, TaskId

**Frontend változások:**
- attachmentApi.ts: presigned URL flow (getPresignedUrlAsync, uploadToMinIOAsync, confirmUploadAsync)
- Egységes downloadAttachmentAsync és deleteAttachmentAsync (taskId paraméter eltávolítva)
- TaskDetailModal és TeamResources: presigned URL flow, több fájl egyszerre, progress bar
- AttachmentCard: egységes API hívások
- CSP frissítve: connect-src https://files.trunkpeter.com hozzáadva

**Ami most ki lesz hagyva (késöbb még ráépíthető):**
- Karantén/scan workflow
- pending_scan/approved/rejected státuszok
- Vírusellenőrzés
Ennél a projektnél jelenleg túlzás, architektúra felkészített rá, akkor lenne ajánlott ha tényleges piacra lépésröl lenne szó!

**Implementációs sorrend (elvégzett):**
1. AttachmentType konstansok (Common/Constants)
2. StorageKey unique constraint + migration
3. Controller összevonás (AttachmentController)
4. Download streaming javítás + Content-Disposition + nosniff headerek
5. Fájlméret + content-type whitelist validáció (MAX_UPLOAD_SIZE_MB env var)
6. PresignedUrlLog model + migration
7. Presigned PUT endpoint (backend)
8. Confirm endpoint (backend)
9. Projekt törléskor MinIO cleanup
10. OrphanCleanupJob (PeriodicTimer, 24h default)
11. Frontend: presigned URL flow, több fájl, progress bar
12. docker-compose.prod.yml: MinIO publikus route, CSP frissítés

**Előnyök:**
- API memória nem terhelt feltöltésnél
- Skálázható több instance esetén
- Friss auth-ellenőrzés minden letöltésnél
- Stored XSS védelem (Content-Disposition: attachment)
- Duplikált confirm védelem (unique constraint + ellenőrzés)
- Orphan fájlok automatikus cleanup-ja
- Karantén workflow later ráépíthető

---

#### Rate Limiting
**Probléma több replikával:**

IP/email alapú számolás instance-onként történne
- Round-robin miatt mindkét instance külön számolja
- 2 replika esetén duplájára nő az effektív limit
- Megoldás: Redis alapú distributed rate limiting

**Implementáció — egyedi Redis megoldás:**

**RateLimitService:**
- Redis INCR + EXPIRE kombináció
- Ha count == 1 -> első kísérlet -> window indítása
- Ha count > maxAttempts -> limitálva

```csharp
// IRateLimitService:
Task<bool> IsRateLimitedAsync(string key, int maxAttempts, TimeSpan window);
```

**Limitált endpointok:**
- Login: 5 kísérlet / 15 perc / email alapú
- Forgot password: 3 kísérlet / 1 óra / email alapú
- Register: 5 kísérlet / 1 óra / IP alapú
(email helyett IP mert regisztrációkor még nincs fiók)

**Miért email alapú és nem IP?**
Login/Forgot password esetén:
- IP alapú: VPN-nel megkerülhető
- Email alapú: konkrét fiókot véd
- Célzott brute force ellen hatékonyabb

Register esetén:
- Email minden kísérletnél más lehet
- IP alapú limitálás hatékonyabb spam ellen

**Redis key struktúra:**
- login_attempts:{email}
- forgot_password_attempts:{email}
- register_attempts:{ip}

**Implementációs sorrend:**
- IRateLimitService + RateLimitService (Redis INCR/EXPIRE)
- AuthService: Login + ForgotPassword rate limiting
- AuthController: Register rate limiting (IP kinyerése)
- Tesztelés: limit elérése után 429 visszaadása

**HTTP státuszkód:**
429 Too Many Requests + Retry-After header
- Frontend: "Túl sok kísérlet, próbáld újra X perc múlva!"

---

#### Horizontális Skálázás

**Jelenlegi architektúra:**
- Internet -> Cloudflare -> Nginx -> 1x Backend
- PostgreSQL
- MinIO
- Redis

**Skálázott architektúra:**
- Internet -> Cloudflare -> Nginx (load balancer) -> Backend instance 1
- Backend instance 2
- Backend instance N
- PostgreSQL (közös)
- MinIO (közös)
- Redis (közös, SignalR backplane)

**Ami már kész a skálázáshoz:**
- Redis backplane -> SignalR stateless
- PostgreSQL -> közös adatbázis
- MinIO -> közös fájltárolás
- JWT -> stateless autentikáció
- Traefik -> automatikus round-robin load balancing

**Dokploy replika beállítás:**
deploy:
  replicas: 2

- container_name eltávolítva (több replika esetén nem használható)
- Traefik automatikusan észleli az új instance-okat
- Zero downtime deploy: Traefik csak a működő instance-okra irányít

---

### Implementációs sorrend

**Elvégzett:**
1.  xmin system column konfiguráció: Task, Column, Sprint, Board
2.  DbUpdateConcurrencyException kezelés minden érintett service-ben
3.  Serializable tranzakció: RebalanceColumnAsync, OrderColumnsAsync
4.  Serializable tranzakció: Sprint lifecycle metódusok
5.  rowVersion propagálás minden SignalR broadcastban
6.  Frontend API interface-ek frissítése (byte[]  -> number)
7.  Frontend store handle metódusok rowVersion propagálással
8.  Frontend komponensek rowVersion küldéssel
9.  Dokploy replika beállítás (replicas: 2)
10. Sprint lifecycle TaskMoved broadcast javítás
11. handleColumnsReordered rendezési bug javítás

**Következő:**
12. Presigned URL file upload (MinIO presigned URL)
13. ProjectCounter race condition fix
14. Tesztelés: párhuzamos kérések több instance-szal

### Várható előnyök
- Konkurens módosítások biztonságosan kezelve
- Horizontálisan skálázható backend
- File upload instance-független
- Production-ready architektúra

### Tanulságok
- PostgreSQL xmin system column natív concurrency token, de EF Core migration-ben manuálisan kell kezelni
- C# shorthand property syntax SignalR broadcast-ban helytelen névvel küldi az adatot -> explicit naming szükséges
- [Timestamp] byte[] SQL Server specifikus, PostgreSQL-en nem működik
- Traefik Dokploy-ban automatikusan kezeli a load balancingot, külön Nginx konfiguráció nem szükséges

---

## Auth Token Security
Improve token storage security by moving refresh tokens from localStorage to HttpOnly cookies. Access tokens remain in memory (authStore) only - not persisted to localStorage. This eliminates XSS vulnerability while maintaining stateless JWT-based authentication and horizontal scaling compatibility.

### Biztonsági szintek

**Jelenlegi (localStorage):**
- XSS támadással mindkét token ellopható

**1. fázis - SameSite=None (tervezett):**
- Refresh token HttpOnly cookie-ban, access token memóriában

- Fő gyengeség: SameSite=None kényszermegoldás cross-subdomain miatt
- CORS AllowCredentials kompenzálja

**2. fázis - SameSite=Strict (jövőbeli):**
- Frontend és backend ugyanazon a domainen

- trunkpeter.com/ -> frontend
- trunkpeter.com/api -> backend (Traefik path routing)
- SameSite=Strict lehetséges -> maximális CSRF védelem
- CORS teljesen eltűnik (same-origin)

### 1. fázis implementáció (SameSite=None)

#### Miért SameSite=None és nem Strict?
Frontend: app.trunkpeter.com
Backend: api.trunkpeter.com
- Különböző subdomainek = cross-site kérés
- SameSite=Strict esetén a böngésző NEM küldi el a cookie-t!
- SameSite=None kötelező cross-subdomain esetén
- SameSite=None + CORS AllowCredentials véd a CSRF ellen

#### Cookie konfiguráció példa
```csharp
var isProd = app.Environment.IsProduction();

new CookieOptions
{
    HttpOnly = true,
    Secure = isProd,                                           // prod: HTTPS kötelező
    SameSite = isProd ? SameSiteMode.None : SameSiteMode.Lax,  // dev: Lax elegendő
    Domain = isProd ? ".trunkpeter.com" : null,                // prod: mindkét subdomain
    Path = "/api/auth",                                        // csak auth endpointokhoz
    Expires = DateTime.UtcNow.AddDays(30)                      // refresh token lejáratával egyező
}
```

#### Backend változtatások

**Login/Register:**
- RefreshToken törlése az AuthResponseDto-ból
- HttpOnly Cookie-ban visszaküldve a fenti konfigurációval

**Refresh endpoint:**
- [FromBody] RefreshTokenRequest törlendő
- Request.Cookies["refreshToken"] olvasás helyette
- Új refresh token szintén cookie-ban visszaküldve

**Logout endpoint:**
- Response.Cookies.Delete("refreshToken")

**Program.cs:**
- Cookie policy konfiguráció
- CORS: AllowAnyOrigin() -> WithOrigins() explicit originekkel
- CORS: AllowCredentials() hozzáadása
- AllowAnyOrigin() + AllowCredentials() NEM kompatibilis!

```csharp
policy.WithOrigins(
    "https://app.trunkpeter.com",
    "http://localhost:5173",
    "http://localhost:4173"
)
.AllowCredentials()
.AllowAnyMethod()
.AllowAnyHeader();
```

#### Frontend változtatások

**authStore.ts:**
- localStorage.setItem/getItem('refreshToken') törlendő
- refreshToken mező törlendő az AuthState-ből
- Access token törlendő localStorage-ból -> csak memóriában (authStore)
- Oldal frissítéskor: refresh cookie alapján új access token automatikusan

**apiClient.ts:**
- withCredentials: true hozzáadása -> cookie automatikusan megy

**authApi.ts:**
- refreshAsync: ne küldje a refresh tokent body-ban
- loginAsync/registerAsync: ne tárolja a tokeneket localStorage-ban

**Érintett komponensek:**
- AppLayout.svelte -> localStorage token hivatkozások törlése
- Login.svelte -> refreshToken tárolás törlése
- Register.svelte -> refreshToken tárolás törlése

#### Cloudflare beállítások
- SSL/TLS Full Strict mód -> Secure flag működik
- Cache bypass nem szükséges: POST kérések és cookie-s response-ok
  automatikusan ki vannak zárva a Cloudflare cache-ből
- Cookie-kat Cloudflare nem módosítja -> nem kell külön konfiguráció

#### SignalR kompatibilitás
- SignalR accessTokenFactory tokenStore.get()-et hív -> mindig friss token
- Affinity cookie biztosítja a negotiate/connect routing konzisztenciáját
- Token refresh interceptor + proaktív megújítás -> SignalR nem szakad meg
- Részletek: SignalR multi-replica fix szekció

---

### 2. fázis implementáció (SameSite=Strict) - (1. fázis után meggondolandó - Elhalasztva)
- Előfeltétel: 1. fázis teljes implementációja

**Változtatások az 1. fázisra épülve:**
- Traefik path routing: trunkpeter.com/ -> frontend, trunkpeter.com/api -> backend
- Frontend API URL: https://api.trunkpeter.com -> /api (relatív)
- Cookie: SameSite=None -> SameSite=Strict
- Cookie: Domain=.trunkpeter.com -> törölhető (same-origin)
- CORS konfiguráció törölhető (same-origin)
- api.trunkpeter.com DNS rekord törölhető
- SignalR URL frissítése
- Email verification/password reset linkek frissítése

---

### Implementációs sorrend (1. fázis)
- Program.cs: Cookie policy + CORS WithOrigins + AllowCredentials
- AuthController: refresh token -> HttpOnly Cookie
- AuthResponseDto: RefreshToken mező törlése (végül megmaradt, de nullozva lett, így nem lesz ténylegesen kiküldve)
- Frontend: apiClient withCredentials: true
- Frontend: authStore localStorage cleanup
- Frontend: komponensek frissítése
- Cloudflare: cache bypass auth endpointokra
- Tesztelés: login/logout/refresh flow

### Biztonsági javulás
**Előtte:**
- Access token: localStorage <- XSS veszélyes
- Refresh token: localStorage <- XSS veszélyes

**1. fázis után:**
- Access token: memória (authStore) <- XSS ellen védett
- Refresh token: HttpOnly Cookie + SameSite=None + CORS <- XSS ellen védett

**2. fázis után:**
- Access token: memória (authStore) <- XSS ellen védett
- Refresh token: HttpOnly Cookie + SameSite=Strict <- maximális védelem

### Elvégzett implementáció

### 1. fázis:

### SignalR multi-replica fix

#### Probléma
Több backend replika esetén a SignalR kapcsolat megszakadt:
Negotiate (HTTP POST) -> Traefik -> api-1 -> connection ID létrejön
WebSocket connect -> Traefik -> api-2 -> "No Connection with that ID" -> 404
A Redis backplane csak a broadcast-ot osztja meg instance-ok között, a connection ID-kat nem.

#### Megoldás - Traefik affinity cookie
Rövid életű (30 másodperc) affinity cookie biztosítja hogy a negotiate és WebSocket connect ugyanarra az instance-ra kerüljön. Utána lejár -> a Redis backplane kezeli a broadcastot.

#### Miért nem sticky session?
Végtelen életű sticky session -> egy instance-hoz kötné a klienst
- Ha az instance meghal -> kapcsolat elveszik (bár reconnection logika van, de playback stb nincs)
- Nem igazi horizontális skálázás

30 másodperces affinity cookie:
- "Csak" a negotiate/connect időtartamára sticky
- Utána round-robin load balancing visszaáll
- Redis backplane kezeli a broadcastot
- Fallback transport (SSE, LongPolling) megmarad


#### Token refresh és proaktív megújítás

Probléma: ha a user nem csinál semmit -> access token lejár
- Következő API kérés 401 -> interceptor megújítja
- DE ha a SignalR kapcsolat közben szakad meg -> lejárt tokennel próbál reconnect-elni

Megoldás: tokenRefreshService.ts
- 1 perccel lejárat előtt automatikusan megújítja az access tokent
- scheduleTokenRefresh() login után, cancelTokenRefresh() logout után
- SignalR accessTokenFactory mindig tokenStore.get()-et hív -> mindig friss token


#### JWT konfiguráció

- ClockSkew = TimeSpan.Zero -> kötelező! (Problémát okoz az expiriti paraméterezése esetén)
Alapértelmezetten 5 perces "grace period" van -> token látszólag nem jár le
- Refresh interceptor nem aktiválódik az elvárt időben

- JWT_EXPIRY_MINUTES env var -> access token élettartam (perc)
- JWT_REFRESH_TOKEN_LIFETIME env var -> refresh token élettartam (perc)
- VITE_JWT_ACCESS_TOKEN_LIFETIME -> frontend proaktív refresh ütemezéséhez
(docker-compose.prod.yml-ben: VITE_JWT_ACCESS_TOKEN_LIFETIME: ${JWT_EXPIRY_MINUTES})

#### SignalR kompatibilitás (frissítve)

accessTokenFactory: () => tokenStore.get() ?? token
- Mindig a legfrissebb access tokent adja -> reconnect esetén is

- Affinity cookie -> negotiate + WebSocket connect ugyanarra az instance-ra kerül
- Redis backplane -> broadcast instance-ok között
- tokenRefreshService -> proaktív token megújítás -> SignalR nem szakad meg lejárt token miatt
(egy fontos hiányosság: nincs playback vagy stream, egyszerű lehetőség: reconnect esetén teljes adatlekérés, egyenlőre nincs implementálva)

#### Implementációs sorrend (elvégzett)
- tokenStore.ts -> in-memory access token tárolás
- authStore.ts -> localStorage cleanup
- apiClient.ts -> withCredentials: true + refresh interceptor + ClockSkew fix
- tokenRefreshService.ts -> proaktív token megújítás
- signalRService.ts -> accessTokenFactory -> tokenStore.get()
- AuthController -> HttpOnly cookie refresh token
- JWT_EXPIRY_MINUTES, JWT_REFRESH_TOKEN_LIFETIME env vars
- docker-compose.prod.yml -> affinity cookie + VITE_JWT_ACCESS_TOKEN_LIFETIME build arg

---

## General Improvements & Fixes
Kisebb javítások és fejlesztések amelyek nem illeszkednek egy specifikus fejezetbe.

### Ismert szerkezeti adósság: a taskStore mérete

**Nem hiba, csak feljegyzés** - hogy ne kelljen újra felfedezni.

A frontend store-ok felosztása domain-entitásonként koherens (`auth`, `board`, `integration`,
`project`, `sprint`, `task`, `team`, plusz három segéd és az `activity`). Egy kivétel van:

| Store | Sor | Feladat |
|---|---|---|
| `taskStore.ts` | ~340 | taskok, felelősök, címkék, git hivatkozások, csatolmányok - **öt** |
| `boardStore.ts` | 131 | board + oszlop |
| a többi | 7-105 | egy-egy |

A szétbontása tisztán refaktor lenne, felhasználói haszon nélkül, és ez az egyetlen store,
amire teszt van. Ezért **tudatosan nem történt meg**. Ha a projekt folytatódik, a természetes
törésvonalak: a git hivatkozások és a csatolmányok kezelése.

Ugyanitt egy elvarratlan szál: a git hivatkozások két helyen is elérhetők - a
`TaskResponse.commitLinks`-ben (task részletnézet) és a projekt szintű végponton (git nézet).
Ez két **projekció** ugyanarra a táblára, nem két igazságforrás: a git nézet nem gyorsítótáraz,
minden belépéskor frissen kér. Ez szándékos - a git hivatkozás az egyetlen adat az
alkalmazásban, aminek KÜLSŐ írója van (a webhook), tehát egy kliensoldali gyorsítótár itt
hajlamosabb elavulni, mint bárhol máshol.


### A TOTP titok titkosítása nyugalmi állapotban

**Probléma:**
A `User.TotpSecret` nyers base32 alakban állt az adatbázisban: nem volt rá value converter, és az `AuthService` sehol nem hívta az `EncryptionService`-t. Eközben az adatkezelési tájékoztató - egy élő, GDPR 13. cikkes dokumentum - három helyen állította, hogy a kétfaktoros hitelesítés kulcsa titkosítva van, a 32. cikk szerinti intézkedések felsorolásában is.

Miért épp ez a titok számít: az `ENCRYPTION_KEY` környezeti változóban él, nem az adatbázisban, tehát egy adatbázis-oldali szivárgás (kiszivárgott mentés, ellopott dump, csak olvasó SQL injection) nem adja meg. A TOTP titok pedig az egyetlen olyan érték a táblában, ami ÁLLANDÓ - sosem jár le, nincs rotáció - és a JELSZÓTÓL FÜGGETLEN: pont az a dolga, hogy túlélje a jelszó kompromittálódását. Plaintextben tárolva egy szivárgás a 2FA-t nullára csökkenti.

**Megoldás:**
A `SetupTotpAsync` titkosítva menti a titkot. Az olvasás mind a négy helyen egy privát
`ReadTotpSecret` helperen át megy, ami MEGENGEDŐ: `IsEncrypted(x) ? Decrypt(x) : x`.

Ez nem óvatoskodás. A titkosítás bevezetése előtt mentett értékek prefix nélkül, nyersen
álltak az adatbázisban, és azokat nem szabad megpróbálni visszafejteni: a base32 szöveg
átmegy a base64 dekódoláson, a `Decrypt` szeletelése viszont kivétellel szállna el - vagyis a
meglévő 2FA-felhasználók nem tudnának bejelentkezni.

A régi sorokat egy induláskor futó `EncryptExistingTotpSecretsAsync` számolja fel, a meglévő
`MigrateWebhookSecretsAsync` mintájára. Idempotens: a már jelölt (`enc:v1:`) sorokhoz hozzá sem
nyúl, így minden indulásnál lefuthat, és egy régi mentésből visszaállított sort is rendbe tesz.

A tájékoztató 32. cikkes mondata ezzel pontossá vált.

### Refresh token visszajátszás felismerése

**Probléma:**
A feltételes `ExecuteUpdateAsync` miatt egy már felhasznált token `rowsAffected == 0`-t adott,
és a kód ezt naplózta is - a REAKCIÓ viszont hiányzott. A forgatókönyv: a támadó megszerez egy
refresh tokent és rotál vele. A jogos felhasználó következő megújítása elbukik, de csak annyit
vesz észre, hogy ki kellett jelentkeznie - a támadó tokenje viszont érvényben marad.

**Megoldás:**
`rowsAffected == 0` esetén a kód megkeresi a sort. Ha létezik és visszavont, akkor
visszajátszásról van szó, és a felhasználó ÖSSZES tokenje visszavonódik. Ha nem létezik, az
találgatás - marad a korábbi viselkedés.

A nem nyilvánvaló rész: a `LogoutAsync` eddig szintén `IsRevoked = true`-t állított, tehát egy
kijelentkezés utáni ártatlan versenyhelyzet - a háttérfül még egyszer megpróbálja - riasztást
váltott volna ki, és a felhasználót minden eszközről kilépteti. Ezért a kijelentkezés mostantól
TÖRLI a sort. Így az `IsRevoked == true` egyértelműen azt jelenti, hogy rotáció miatt vonódott
vissza. Séma-változtatás nem kellett.

Ugyanitt törlésre került a halott `IsTotpRequiredAsync`: nem tartozott hozzá végpont, és a
frontend sem hívta sehol. Kiaknázható nem volt, de egy későbbi "bekötöm, hiszen ott van"
reflex valódi 2FA-állapot szivárgást csinált volna belőle.

### IP-szintű rate limit a bejelentkezésen és a megerősítő levél újraküldésén

**Probléma:**
A `login:{ip}:{email}` és a `resend_verification:{ip}:{email}` kulcs az e-mail címet is
tartalmazza, tehát minden új címhez ÚJ vödör tartozik - egyetlen gépről korlátlanul végig
lehetett próbálni egy címlistát. A jelszó-visszaállításnál ez már orvosolva volt egy tágabb
`forgot_password_ip:{ip}` korláttal, a másik két végponton viszont nem.

**Megoldás:**
`login_ip:{ip}` (50 kísérlet / 15 perc) és `resend_verification_ip:{ip}` (15 / óra) társkorlát.
A szűkebb kulcs marad: önmagában az IP-alapú korlát egy megosztott kijáratról kizárná a
jóhiszemű felhasználókat. A bejelentkezés küszöbe azért magasabb a jelszó-visszaállításénál,
mert gyakoribb művelet.

### Az AuthService tesztelése valódi adatbázissal

**Probléma:**
Az `AuthService` a projekt legbiztonság-érzékenyebb szolgáltatása, és NULLA tesztje volt. A
fenti három javítás egyike sem lett volna ellenőrizhető.

**Megoldás:**
Két kézzel írt dupla a meglévő `FakeCurrentUserService` / `RecordingHubContext` mintájára, mock
könyvtár nélkül:
- `FakeRateLimitService` - rögzíti a megkérdezett kulcsokat, és kérésre bármelyiket
  korlátozottnak jelöli. A tesztek nem azt mérik, hogy a Redis jól számol, hanem hogy a
  szolgáltatás a HELYES kulcsokra kérdez rá
- `RecordingEmailService` - listába gyűjti a kiküldött leveleket. A tesztek a levélbe került
  tokent olvassák, nem az adatbázisból másolják: a kettő eltérhet, és ezt csak így lehet mérni

Plusz `ServiceFactory.CreateAuthService`: valódi `AppDbContext`, valódi BCrypt, valódi JWT
előállítás és valódi titkosítás. Dupla csak ott van, ahol külső hatás lenne. Az
`IHttpContextAccessor` kézi `DefaultHttpContext`-et kap rögzített IP-vel, különben minden rate
limit kulcs "unknown" lenne.

15 új teszt: `TotpSecretEncryptionTests` (5) és `RefreshTokenRotationTests` (10).

### A használaton kívüli git access token eltávolítása

**Probléma:**
Az `Integration.AccessToken` oszlop egy hitelesítő adatot tárolt, amit **semmi nem olvasott**.
A teljes lábnyoma a modell, a `CreateIntegrationDto`, egy `HasAccessToken` bool a válaszban,
és két leképezés az `IntegrationService`-ben. A git integráció kizárólag a beérkező webhook
payloadból dolgozik, tehát a token sosem került felhasználásra; a `HasAccessToken` a
frontenden sem volt sehol megjelenítve, csak a típusban és egy store alapértékben élt.

Ráadásul plaintextként tárolódott (`IntegrationService.cs:66`), miközben mellette a
`WebhookSecret` AES-GCM-mel titkosítva ment be - az adatkezelési tájékoztató pedig mindkettőt
titkosítottnak nevezte.

**Megoldás:**
Az oszlop és a hozzá tartozó DTO mezők törlése, `RemoveUnusedIntegrationAccessToken`
migrációval. A felületről eltűnt az "Access Token (opcionális)" űrlapmező is.

Egy sosem használt hitelesítő adat **törlése jobb, mint a titkosítása**: így a kockázat nem
csökken, hanem megszűnik. Ez a döntés abban tér el az `AuthorEmail` kezelésétől, hogy ott az
oszlopnak van tervezett célja (a commit-szerző összekapcsolása), csak a megjelenítése szűnt
meg - itt viszont nincs mire várni.

A tájékoztató git integrációs sorából ezzel kikerült a "hozzáférési token" említése.


### Validátor átnézés és javítás

**Probléma:**
Számos DTO-hoz hiányzott a validátor, meglévő validátoroknál hiányoztak a hibaüzenetek, 
RowVersion validáció, illetve konstansok helyett magic string-ek voltak használva.

**Megoldás:**

Pótolt validátorok:
- Auth: ForgotPassword, ResendVerification, LoginWithTotp, VerifyTotp, ResetPassword
- Attachment: PresignedUrlRequest, ConfirmUpload
- Task: AssignTaskToBoard, AssignTaskToSprint

Javított validátorok:
- Hiányzó hibaüzenetek pótolva minden validátorban
- RowVersion validáció hozzáadva: UpdateBoard, UpdateColumn, ColumnOrder, MoveTask, UpdateTask, UpdateSprint
- UpdateProjectDtoValidator: Description When feltétel elírás javítva (Name helyett Description)
- TaskPriority validátor: "normal" érték eltávolítva (nem létező prioritás)
- Email MaxLength: 255 -> 254 (RFC 5321 szabvány szerint)

Konstans fejlesztések:
- ProjectRole konstans osztály létrehozva (Owner, Admin, Member, Viewer)
- ValidStates lista hozzáadva SprintState-hez
- ValidPriorities lista hozzáadva TaskPriority-hoz
- ValidRoles lista hozzáadva ProjectRole-hoz
- Validátorok frissítve hogy a listákat a konstans osztályokból használják

### Magic string-ek kiváltása konstansokkal

**Probléma:**
A policy nevek és szerepkörök string literálként voltak megadva az összes controllerben 
és a Program.cs-ben, ami hibalehetőséget és nehézkes karbantartást okoz.

**Megoldás:**

PolicyNames konstans osztály létrehozva:
- ProjectViewer, ProjectMember, ProjectAdmin, ProjectOwner

ProjectRole konstans osztály létrehozva:
- Owner, Admin, Member, Viewer + ValidRoles lista

Érintett helyek:
- Program.cs: policy definíciók frissítve
- Összes controller: [Authorize(Policy = "...")] -> [Authorize(Policy = PolicyNames.xxx)]
- ProjectRoleRequirement: role string-ek -> ProjectRole konstansok
- UpdateMemberRoleDtoValidator: ValidRoles lista -> ProjectRole.ValidRoles

### ProjectCounter Race Condition Fix

**Probléma:**
Több backend replika esetén két instance egyszerre olvashatta ugyanazt a counter értéket,
ami duplikált TaskKey-t eredményezett (unique constraint violation).

**Megoldás:**
CounterService létrehozva dedikált counter kezeléssel:
- Serializable tranzakció garantálja hogy egyszerre csak egy instance módosíthatja a countert
- Exponenciális backoff retry logika (3 kísérlet, 50ms/100ms/150ms várakozással)
- PostgresException 40001 (serialization failure) kezelés
- GetNextTaskNumberAsync: egy szám lefoglalása
- GetNextTaskNumbersAsync: több szám egyszerre (tömeges betöltéshez előkészítve)
- CreateTaskAsync-ból kiszervezve a counter logika

**Előnyök:**
- Nincs duplikált TaskKey több replika esetén
- Tömeges task létrehozáshoz felkészített (egy tranzakcióban foglal le N számot)
- Egységes helyen kezelt counter logika
- Retry logika minimális felhasználói várakozással (max ~300ms)

### Logolás (Serilog + Seq)

**Probléma:**
Nem volt strukturált logolás, hibák csak a konzolon jelentek meg és nem voltak visszakereshetők.

**Megoldás:**
Serilog + Seq alapú strukturált logolás:
- Serilog: .NET legelterjedtebb logging library
- Seq: dedikált log aggregátor, UI, több replika esetén is egy helyre ír
- Seq csak belső hálózaton érhető el (SSH tunnel-en keresztül)
- Production-ban jelszóval védett

**Architektúra:**

Backend instance 1 -> Serilog -> Seq (pm-seq:5341)
Backend instance 2 -> Serilog -> Seq (pm-seq:5341)

**Logolási szintek:**
- ERROR: kezeletlen kivételek (Global Exception Handler)
- WARNING: rate limit, sikertelen auth, érvénytelen tokenek, fájl validáció
- INFO: sikeres bejelentkezés, regisztráció, fájl műveletek, token megújítás

**Global Exception Handler:**
Minden kezeletlen kivételt megfog és logolja:
- HTTP Method és Path
- Exception típusa és üzenete
- 500 Internal Server Error visszaküldés

**Explicit logolás:**

AuthService:
- Sikeres/sikertelen bejelentkezés (normál + TOTP)
- Rate limit elérése (login, register, forgot password)
- Token műveletek (refresh, revoked, expired)
- Jelszó változtatás és visszaállítás
- TOTP aktiválás/kikapcsolás

AttachmentService:
- Fájl validáció sikertelen (méret, típus)
- Presigned URL generálás
- Lejárt URL confirm kísérlet
- Sikeres fájl feltöltés és törlés

**GDPR megjegyzés:**
A logok email címeket tartalmaznak biztonsági célból.
Production-ban a GDPR megfelelőség érdekében hash-eléssel
vagy UserId alapú logolással kellene kiváltani,
illetve megőrzési időt és törlési mechanizmust kellene bevezetni.

**Implementációs sorrend (elvégzett):**
1. Serilog.AspNetCore, Serilog.Sinks.Console, Serilog.Sinks.Seq telepítés
2. Program.cs konfiguráció (try/catch/finally wrap)
3. Global Exception Handler middleware
4. Seq service hozzáadása docker-compose.yml és docker-compose.prod.yml-be
5. AuthService logolás
6. AttachmentService logolás

### Program.cs átszervezés és Options pattern

**Probléma:**
A Program.cs nehezen olvasható volt, env var kinyerések szétszórva,
service regisztrációk és middleware konfiguráció egy helyen.

**Megoldás:**

Options pattern bevezetése:
- JwtOptions, DatabaseOptions, EmailOptions, MinioOptions, RedisOptions, EncryptionOptions, AttachmentOptions, CleanupOptions, ApiOptions
- Service-ek IOptions<T>-n keresztül kapják a konfigurációt
- Összes Environment.GetEnvironmentVariable hívás egy helyen (Program.cs env vars szekció)

Érintett service-ek:
- AuthService -> JwtOptions
- MinIOFileStorageService -> MinioOptions
- ResendEmailService -> EmailOptions
- EncryptionService -> EncryptionOptions
- AttachmentService -> AttachmentOptions
- OrphanCleanupJob -> CleanupOptions
- IntegrationService -> ApiOptions
- TeamService -> EmailOptions (FrontendUrl)

Program.cs szétszedése extension metódusokba:
- ServiceCollectionExtensions: AddDatabase, AddJwtAuthentication, AddRedisAndSignalR, AddSwagger, AddEmailService, AddRbac, AddApplicationServices
- ApplicationBuilderExtensions: UseProjectManagerMiddleware, RunMigrationsAsync, MigrateWebhookSecretsAsync

Program.cs struktúra:
1. Serilog konfiguráció
2. .env betöltés (development)
3. Env vars kinyerése (egy helyen!)
4. Options regisztrálás
5. Service Registration (extension metódusok)
6. Build
7. Middleware Pipeline (extension metódus)
8. Start

### Biztonsági mentés

**Backup stratégia: 2-1-1 (közelítő 3-2-1)**

A 3-2-1 backup szabály szerint ideálisan:
- 3 másolat az adatból
- 2 különböző tárolási médián
- 1 offsite helyszínen

**Miért nem teljes 3-2-1?**
Ez egy szakdolgozati projekt, nem éles production rendszer:
- Nincs valódi felhasználói adat amit mindenképp meg kell őrizni
- Harmadik backup helyszín extra költséget és komplexitást jelentene feleslegesen
- Ezért a projektnél a 2-1-1 megoldás elegendő a célra

Valódi production környezetben a harmadik másolathoz egy második 
cloud provider (pl. AWS S3 vagy Wasabi) használata lenne ajánlott!
Esetleg egy másik telephelyi szerver is megoldhatná a problémát.

**Jelenlegi 2-1-1 megoldás:**
másolat -> Hetzner szerver (élő adat)
másolat -> Backblaze B2 (offsite, automatikus napi backup)

**Mit mentünk?**

PostgreSQL adatbázis:
-> Dokploy beépített backup funkció
-> pg_dump alapú mentés
-> Napi 1x (hajnali 2:00)
-> 7 nap megőrzés
-> Destination: Backblaze B2

MinIO fájlok:
-> Dokploy Volume Backup funkció
-> minio_data named volume mentése
-> Napi 1x (hajnali 3:00)
-> 7 nap megőrzés
-> Destination: Backblaze B2

**Miért Backblaze B2?**
- S3-kompatibilis API -> Dokploy natívan támogatja
- 10GB ingyenes tárhely -> elegendő a projektnél
- Egyáltalán nem kell bankkártya az ingyenes szinthez
- Más platform mint a szerver -> offsite backup-nak minősíthető
- Automatikus retention kezelés

**Beállítási lépések:**
- Backblaze B2 fiók létrehozása
- B2 bucket létrehozása (pl. pma-backups)
- Application Key generálása (read/write jogosultság)
- Dokploy Settings -> S3 Destinations -> Add:
  - Endpoint: s3.us-west-004.backblazeb2.com
  - Access Key: B2 Application Key ID
  - Secret Key: B2 Application Key
- PostgreSQL service -> Backups tab -> Add Backup:
  - Schedule: 0 2 * * *
  - Prefix: pma-postgres
  - Retention: 7
- MinIO Volume -> Volume Backups -> Add Backup:
  - Schedule: 0 2 * * *
  - Prefix: pma-minio
  - Retention: 7

**Backup konzisztencia és korlátok:**
PostgreSQL backup (pg_dump):
- MVCC alapú, tranzakció-konzisztens snapshot
- Az adatbázis közben teljesen működőképes marad, kezeli ha a mentés indítása óta bekerült adatokat nem teszi be a mentésbe
- Nem zárol semmit, biztonságos éles rendszeren is

MinIO Volume Backup:
- Docker volume szintű backup (rsync/tar alapú)
- NEM tranzakció-tudatos!
- Ha épp feltöltés folyik a backup készítésekor:
   - Félbevágott fájl kerülhet a backupba
   - Vagy a fájl egyáltalán nem kerül bele
- Inkonzisztens állapot keletkezhet DB és MinIO között

**Miért elfogadható mégis a projektnél?**
- Hajnali 2:00-kor minimális az aktív feltöltés valószínűsége
- Ha inkonzisztencia mégis keletkezik -> orphan fájl vagy hiányzó attachment
- Nem kritikus adatvesztés
- Ennek a problémának a kezeléséhez fejlettebb infrastruktúra lenne szükséges.

**Production-ban a helyes megoldás:**
- MinIO saját snapshot API használata
- Vagy maintenance window a backup idejére
- Vagy S3 object versioning bekapcsolása MinIO-n
- Vagy alkalmazás szintű backup koordináció

**Visszaállítás:**
PostgreSQL:
-> Dokploy dashboard -> PostgreSQL -> Backups -> Restore
MinIO:
-> Dokploy dashboard -> Volume Backups -> Restore

**Lehetséges megoldás (elméleti, nem lesz implementálva):**
Maintenance window koordináció SignalR-rel:
1. 01:55 -> Backend SignalR broadcast: "MaintenanceStarting"
   -> Frontend banner: "Fájl feltöltés 5 perc múlva szünetel"
2. 02:00 -> Backend middleware letiltja a feltöltési endpointokat
   -> MinIO Volume Backup indul
3. Fix idő elteltével (pl. 15 perc) -> Backend újra engedélyezi
   -> SignalR broadcast: "MaintenanceEnded"
   -> Frontend banner eltűnik

Korlátok:
- Dokploy nem küld webhookot backup befejezésekor
- Fix időablak szükséges ami nem garantálja a backup befejezését
- Implementációs komplexitás nem arányos a haszonnal portfolio projektnél

Production-ban ideális megoldás:
- Dedikált backup orchestrator (pl. Velero)
- MinIO saját snapshot API + webhook
- Vagy managed backup szolgáltatás

**Konzisztencia probléma megoldása:**
A Dokploy Volume Backup "Turn Off Container During Backup" opció
a MinIO konténer ideiglenesen leáll a backup készítésekor:
- Hajnali 2:00-kor minimálisan valószínű a forgalom, de amennyiben mégis használva lenne akkor abban az időben hibát dob a kapcsolódó feltöltés / letöltés funkció
- Konzisztens mentés garantált, nem történhet meg a fél file mentés feltöltés közben
- Az elméleti maintenance window megoldás így nem szükséges!

**Lokális backup korlátai és ideális megoldás:**

Jelenlegi megoldás:
- Backblaze B2 offsite backup a projektnél
- Lokális backup ugyanazon a szerveren nem ad valódi redundanciát
  (ha a szerver meghal - lokális backup is elvész, ezért ki lett hagyva, későbbre lett áttéve)

Ideális production megoldás (3-2-1 szabály szerint):
1. Élő adat - Hetzner szerver
2. Lokális backup - második Hetzner szerver vagy külön volume
   (dedikált backup MinIO példány külön szerveren)
3. Offsite backup - Backblaze B2 (vagy más cloud provider)

Lokális backup implementálása ha később szükséges:
- Külön backup MinIO példány ugyanazon a szerveren
- Dokploy S3 Destination-ként regisztrálva
- Napi mentés Postgres és MinIO volume-ról
- Ennek csak főleg csak a lokalitás szintjén lenne előnye: gyorsabb visszatöltés / mentés.
- Ha véletlenűl a remote backup provider oldalán lenne a baj akkor lenne itt is egy mentés.
- Csak akkor lenne baj ha mindkettő rendszer egyszerre hibásodik meg

### Biztonsági és stabilitási javítások

**CounterService - ChangeTracker.Clear() retry logikában**
Probléma: Retry esetén a C# DbContext nem volt tisztítva, a counter objektum
a memóriában a régi értéket tartotta ezért duplikált TaskKey keletkezhetett.
Megoldás: ChangeTracker.Clear() hozzáadva a 40001 catch blokkhoz.

**RateLimitService - Atomikus Redis INCR+EXPIRE**
Probléma: INCR és EXPIRE két külön Redis parancs, ha köztük megszakad a folyamat
a kulcs TTL nélkül marad, memory leak + végleges rate limit az adott email/IP-re.
Megoldás: Lua script ami atomikusan futtatja az INCR+EXPIRE-t Redis szerveren.

**OrphanCleanupJob - Konkurens cleanup kezelése**
Probléma: Két replika egyszerre futtathatja a cleanup job-ot, DbUpdateConcurrencyException (bár nem omolna össze az alkalmazás ennyitől)
ha mindkettő ugyanazt az orphan-t próbálja törölni -> BackgroundService leállhat.
Megoldás: DbUpdateConcurrencyException elkapva és logolva, ChangeTracker.Clear()
hozzáadva, SaveChangesAsync egyenként a cikluson belül.

**RefreshTokenAsync - Race condition javítás**
Probléma: Két párhuzamos refresh kérés egyszerre olvashatta a még nem visszavont tokent
ezért mindkettő érvényes új tokent kapott, refresh token reuse detection nem működött.
Megoldás: Feltételes UPDATE (WHERE is_revoked = false), csak az első kérés kap
rowsAffected = 1, a második rowsAffected = 0 -> hibát kap.

**Frontend - Single-flight token refresh védelem**
Probléma: Párhuzamos 401 válaszok esetén minden kérés külön refresh hívást indított,
tokenRefreshService és interceptor egymástól függetlenül is indíthatott refresh-t.
Megoldás: Közös refreshTokenOnce() helper shared Promise-cache mintával:
fizikailag nem mehet ki egyszerre két refresh hívás (A 2.+ kérésnek ha már fut akkor a Promise-t adjuk vissza).

**SameSite=Strict cookie beállítás**
Probléma: SameSite=None volt beállítva holott app.trunkpeter.com és api.trunkpeter.com
ugyanaz a site (trunkpeter.com), Strict is működik, biztonságosabb.
Megoldás: refreshToken cookie és signalr_affinity cookie SameSite=Strict-re állítva.
Phase 2 (same-origin Traefik routing) ezzel feleslegessé vált.

### CompleteSprintAsync javítások

**1. Rollback committált tranzakción**
Probléma: A TaskMoved SignalR broadcast-ok a try/catch-en belül voltak a commit után,
így ha egy broadcast hibázott akkor rollback kísérlet egy már committált tranzakción.
Megoldás: unfinishedTasks és completedTasks listák deklarálása a try/catch elött,
broadcast-ok áthelyezése a try/catch utánra.

**2. targetSprintId validáció hiánya**
Probléma: Nem volt ellenőrzés hogy a cél-sprint ugyanahhoz a projekthez tartozik-e
és megfelelő állapotban van-e.
Megoldás: Validáció hozzáadva a tranzakció előtt:
- Cél-sprint projekthez tartozásának ellenőrzése
- Cél-sprint nem Completed állapotának ellenőrzése

**3. Lexorank pozíció-ütközés carry-over taskoknál**
Probléma: Több befejezetlen task carry-over esetén mindegyik ugyanazt a lastTask-ot
látta (nincs köztes SaveChanges) ezért azonos pozíciót kaptak (nem feltétlen hiba, hiszen nem kell egyedi pozíciónak lennie, de így szebbnek mondható).
Megoldás: lastPosition követés a cikluson belül:
- Első körnél DB-ből olvassa az utolsó pozíciót
- Minden következő körnél az előző task pozícióját használja az új pozíció számítására

### SignalR broadcast hibakezelés
**Probléma:**
A SignalR broadcast hívások nem voltak hibakezelve — ha egy broadcast kivételt dobott
(hálózati hiba, timeout, szerializációs hiba) a metódus futása megszakadt.
Az ActivityCreated broadcast-oknál üres catch blokk volt -> hibák elnyelve, nem logolva.

**Megoldás:**
- Minden SignalR broadcast try/catch-be foglalva
- Hiba esetén LogError loggol Event névvel és ProjectId-val
- ActivityCreated broadcast-oknál üres catch -> LogError-re cserélve
- AttachmentService ConfirmUploadAsync: UploadedBy betöltése SaveChangesAsync elé helyezve

### Frontend validáció egységesítése

**Probléma:**
Hiányzó és inkonzisztens frontend validáció, API hívások előtt nem volt ellenőrzés vagy csak részbeli ellenőrzés történt,
hibakezelés nem volt egységes.

**Megoldás:**

Validációs réteg átszervezése:
- validationHelpers.ts létrehozva általános helper function-ökkel (required, maxLength, minLength, emailFormat, passwordStrength, dateNotPast, dateOrder)
- validators.ts áthelyezve utils/ mappába, átírva helper function-ökkel
- Minden (Ahova kellett, Get-ek esetében nem kell stb) API fájlba validáció bekötve hívás előtt
- Aggregált hibák (minden mező egyszerre validálva)
- Meglévő validációk egységesítése, nem meglévők pótlása

### Egységes error handling és toast notification rendszer

**Probléma:**
Nem egységes hibakezelés, sikeres műveleteknél nincs visszajelzés,
console.error() hívások production kódban.

**Megoldás:**

Toast notification rendszer:
- notificationStore.ts létrehozva (success/error/warning/info típusok)
- Auto-dismiss: success (5mp), info (8mp), error/warning manuális bezárás
- NotificationContainer.svelte komponens (slide-in animáció)
- Desktop: jobb alsó sarok, mobil: felső közép
- Max 2 toast mobilon, 4 desktopon

Egységes error handling pattern:
- Minden catch blokkban: e.response?.data ?? e.message ?? fallback
- Sikeres műveleteknél notify.success()
- Form validációs hibák maradnak inline
- console.error() -> notify.error() mindenhol

### Backend és frontend validációs konzisztencia javítása

**Probléma:**
Inkonzisztenciák a frontend validáció, backend FluentValidation validátorok,
AppDbContext konfiguráció és modell osztályok között.

**Megoldás:**

DB/modell javítások (migration):
- Task Priority default: "normal" -> "none" (TaskPriority.None konstans hozzáadva)
- Task Position default: 0.0 eltávolítva (LexoRank kezeli)
- EstimateInMinutes default: 0 eltávolítva (null szemantikailag helyes)
- Nullable navigation property-k: Actor?, Board?, ColumnDefinition?, Sprint?

Backend validátor javítások:
- CreateIntegrationDtoValidator: RepoFullName maxLength(200) hozzáadva

Szándékos döntések dokumentálva:
- WipLimit: csak megjelenítési adat, kikényszerítés tervezett fejlesztés
- Sprint.Goal minLength(3): szándékos UX döntés (backend nem követeli)
- MoveTaskAsync ColumnId.HasValue: nem okoz hibát, kihagyva
- Board.Description: string.Empty megközelítés helyes

### SignalR konzisztencia javítások

**Probléma:**
Attachment feltöltés/törlés, komment duplikáció és assignee hozzárendelés
UI szinkronizációs problémák.

**Megoldás:**

Backend:
- AttachmentUploaded SignalR broadcast hozzáadva ConfirmUploadAsync-ban
- AttachmentDeleted SignalR broadcast hozzáadva DeleteAttachmentAsync-ban

Frontend:
- handleAttachmentUploaded és handleAttachmentDeleted hozzáadva taskStore-ba
- AttachmentUploaded/Deleted események regisztrálva signalRClientService-ben
- ProjectResources: task attachment törlés UI frissítés javítva
- CommentSection: dupla komment megjelenés javítva (commentId alapú deduplikáció)
- TaskDetailModal: assignee hozzáadás/eltávolítás setActiveTask mintára javítva

### Bejelentkezve maradok funkció

**Probléma:**
Nem volt lehetőség bejelentkezve maradni böngésző újraindítás után,
minden session cookie volt ami bezáráskor törlődött.

**Megoldás:**

Backend:
- RefreshToken modell: RememberMe mező hozzáadva (bool, default false)
- Migration: AddRememberMeToRefreshToken
- LoginDto és LoginWithTotpDto: RememberMe mező hozzáadva
- AuthResponseDto: RememberMe mező hozzáadva
- SetRefreshTokenCookie: RememberMe alapján persistent (30 nap) vagy session cookie
- RefreshTokenAsync: új token örökli az előző RememberMe értékét
- LoginWithTotpAsync: ExpiresAt hardcoded 30 nap -> jwtOptions használata

Frontend:
- Login oldal: "Bejelentkezve maradok" checkbox hozzáadva
- authApi.ts: LoginRequest és LoginWithTotpRequest RememberMe mezővel bővítve
- apiClient: withCredentials: true bekapcsolva (ki volt kommentelve!)
- AppLayout: loadCurrentUser await-elve loadProjects előtt (felesleges 401 errorok csökkentése)

**Biztonsági megfontolások:**
- RememberMe értéke szerver oldalon tárolódik (DB) nem kliens oldalon
- Kliens nem befolyásolhatja a cookie élettartamát
- Token rotation során az új token örökli a RememberMe értéket
- Meglévő tokenek migration után default false értéket kapnak

### Különböző UI és UX javítások

**Priority megjelenítés egységesítése:**
- TaskPriority.None konstans hozzáadva ("none" érték)
- TaskCard: csak high/critical prioritás jelenik meg board nézetben
- BacklogTaskCard: none/normal prioritás elrejtve
- TaskDetailModal: none/normal esetén "Nincs" szöveg stílus nélkül
- BoardView prioritás szűrő: marad ahogy van (összes lefedi a none-t)

**Statistics view javítások:**
- Completed sprintek betöltése az oldal megnyitásakor
- Completed sprint kiválasztásakor helyes üzenet megjelenítése
- sprintStore subscription eltávolítva (lokális lekérés helyette)

**SignalR kapcsolat visszajelzések:**
- onreconnecting -> notify.warning()
- onreconnected -> notify.success()
- onclose -> notify.error()
- Kapcsolódási hiba -> notify.error()

### ActivityFeed projekt váltás javítás

**Probléma:**
Overview nézetben projekt váltáskor az ActivityFeed nem töltötte újra az aktivitásokat,
mert csak onMount-ban volt az adatlekérés.

**Megoldás:**
- onMount eltávolítva
- Reaktív $: if (projectId) blokk hozzáadva
- Projekt váltáskor automatikusan újratölti az aktivitásokat
- Első renderkor is lefut -> onMount felesleges lett

### Login rate limiting javítás

**Probléma:**
Email alapú rate limiting lehetővé tette hogy egy támadó
szándékosan kizárjon más felhasználókat (DOS támadás).

**Megoldás:**
- Rate limit kulcs: login:{email} -> login:{ip}:{email}
- Csak az adott IP-ről blokkolódik a felhasználó
- IHttpContextAccessor injektálva AuthService-be
- LoginWithTotp esetén is javítva

### Fájl verziókezelés duplikált fájlneveknél

**Probléma:**
Azonos nevű fájlok feltöltésekor ütközés keletkezett, nem volt kezelve a duplikáció.

**Megoldás:**
- Version mező hozzáadva az Attachment modellhez (int, default 0, not nullable)
- Unique constraint: ProjectId + FileName + Version együtt egyedi
- Version 1, 2, 3... = további feltöltések azonos névvel
- Race condition védelem: retry logika DbUpdateException esetén

### SignalR attachment reaktivitás javítás

**Probléma:**
Task feltöltés/törlés nem frissült valós időben a TaskDetailModal-ban,
duplikált attachment elemek jelentek meg feltöltés után.

**Megoldás:**
- handleAttachmentUploaded és handleAttachmentDeleted: activeTask frissítése tasks[] mellett
- Deduplikáció: attachmentId alapú ellenőrzés mindkét helyen
- SignalR broadcast kiegészítve teljes attachment adatokkal
- TeamResources: SignalR figyelése külön

### TaskStore reaktivitás javítás - Label és Assignee

**Probléma:**
Label és assignee hozzáadás/eltávolítás csak a tasks[] tömböt frissítette,
az activeTask nem frissült -> TaskDetailModal nem mutatott helyes állapotot.

**Megoldás:**
- handleTaskAssigneeAdded/Removed: activeTask frissítése tasks[] mellett
- handleTaskLabelAdded/Removed: activeTask frissítése tasks[] mellett
- Deduplikáció hozzáadva *Added függvényeknél (label / member stb...)

### Fájl keresés TeamResources-ben

**Probléma:**
Sok fájl esetén nehéz lehet megtalálni a keresett dokumentumot.

**Megoldás:**
- Fájlnév alapú kereső hozzáadva
- Szűrés projekt és task szintű fájlokra egyaránt érvényes

### Member és Label kereső TaskDetailModal-ban

**Probléma:**
Sok member/label esetén nehéz lehet megtalálni a keresett elemet.

**Megoldás:**
- Kereső mező hozzáadva (member: név + email, label: név)
- Alapból max X elem látható...
- "Mutass többet" gomb ha több van

### Projekt törlés megerősítés erősítése

**Probléma:**
A projekt törléshez csak egy egyszerű ConfirmModal volt,
ami könnyen véletlenül megnyomható.

**Megoldás:**
- Törlés gomb -> névbegépelős mező jelenik meg
- User begépeli a projekt nevét -> csak akkor aktív a törlés gomb
- Törlés gomb -> ConfirmModal megerősítés
- Kétszeres megerősítés: névbegépelés + ConfirmModal
- Törlés gomb Mégsem-re vált amíg a névbegépelő nyitva van
- Egy fokkal erősebb, de talán még egy Login-os megerősítés is kéne hogy ellenőrizve legyen hogy tényleg a jogosult személy ül a gépnél.

### Column reorder completedAt frissítés

**Probléma:**
Oszlopok átrendezésekor a taskok CompletedAt mezője nem frissült,
így az új utolsó oszlopban lévő taskok nem lettek befejezettnek jelölve.

**Megoldás:**
- Új utolsó oszlop taskjain: completedAt beállítás
- Többi oszlop taskjain: completedAt törlése
- TaskMoved SignalR broadcast csak az érintett taskokra
- Activity log nem szükséges (rendszer művelet)

### WIP limit frissítés javítás

**Probléma:**
WIP limit törlése (null-ra állítása) nem működött,
mert a service csak nem-null értéket frissített.

**Megoldás:**
- WipLimit mindig frissítve függetlenül a null értéktől
- null = nincs WIP limit (szándékos törlés)

### Commit/PR task hozzárendelés UI javítás

**Probléma:**
Commit és PR hozzárendelésnél nem volt keresési lehetőség,
csak görgetéssel lehetett taskot találni a select-tag-ben ami nagy projektnél nagyon macerás lenne.

**Megoldás:**
- TaskPickerModal komponens létrehozva
- Taskok és sprintek lazy load (modal megnyitásakor töltjük be a taskokat)
- Keresés: task cím és task key alapján
- Szűrés: sprint alapján (completed sprintek is elérhetőek)
- A kiválasztottat fogjuk hozzárendelni

### Cache-elés (kihagyott, tervezett)

**Miért lett kihagyva:**
- A Svelte store-ok már implicit cache-ként funkcionálnak
  (labels, members, boards betöltés után store-ban maradnak, lényeges frissítéseket megkapja a websocket-en keresztül)
- SignalR WebSocket kapcsolat miatt frequent cache invalidáció szükséges
  - komplex implementáció, magas karbantartási költség
- Redis már az infrastruktúrában van (SignalR backplane)
  - backend cache technikailag gyorsan megvalósítható lenne

**Mikor lenne érdemes bevezetni:**
- Nagy felhasználószámos terheléstesztek alapján
- Ha mérhetően magas DB terhelés mutatkozik
- Ha a SignalR invalidáció komplexitása kezelhető marad

**Lehetséges megközelítés ha szükségessé válik:**
- IDistributedCache + Redis (már meglévő infrastruktúra)
- Replika-safe (szemben az IMemoryCache-sel)
- TTL alapú invalidáció + SignalR esemény alapú invalidáció
- Cache-elhető adatok: Labels, Members, Boards, Project adatok
- Nem cache-elhető: Tasks, Activities, Comments, Statistics

### Teljes stack biztonsági audit

**Miért készült:**
A projekt addig több biztonsági kört is futott (AES-256 webhook secret titkosítás, TOTP 2FA,
HttpOnly cookie refresh token, Redis rate limiting, CSP + security headerek, MDN Observatory A+),
de ezek mind **feature-vezéreltek** voltak: egy-egy fejezet egy-egy konkrét fenyegetést célzott.
Rendszerszintű, keresztmetsző átvizsgálás nem történt, és a rétegek **között** maradt hézagokat
semmi nem fogta el (nincs CI, a tesztlefedettség 745 sor).

**Módszer:**
Statikus kódolvasás és adatfolyam-követés két irányból:
- Támadási felület felől: 14 controller végpontjai, a publikus webhook endpoint,
  a SignalR hub metódusai, a MinIO presigned URL felület
- Adat felől: JWT, refresh token, TOTP secret, webhook secret, ENCRYPTION_KEY, feltöltött fájlok
  életútja (hol keletkeznek, hol tárolódnak, hol logolódnak, hol kerülnek ki)

Éles rendszer ellen nem futott támadás, minden állítás kódútvonalból levezetve.

**Eredmény:** 30 találat (2 kritikus, 3 magas, 13 közepes, 12 alacsony), találatonként
hely, támadási forgatókönyv, enyhítő tényezők és javaslat. A javítások leírása etaponként
ebben a fejezetben szerepel.

**Kivitelezés 9 etapban:**
A javítás nem egy PR-ben ment, hanem etaponként: minden etap önállóan lefordul, egy témát fed le,
és külön commit. Indok: a 39 helyszínes IDOR javítás és a 92 blokkos hibakezelés-refactor
egy diffben nézhetetlen lett volna, a lényeg elveszne a zajban.

### Cross-project IDOR - a jogosultsági réteg vakfoltja

**Probléma:**
Ez volt a legsúlyosabb találat, és szerkezeti hiba, nem elgépelés.
A `ProjectRoleHandler` azt igazolja, hogy a hívó tagja az **URL-ben szereplő** projektnek.
A service-ek viszont a művelet célpontját **kizárólag a saját azonosítója alapján** töltötték be,
projekt-szűrés nélkül. A két réteg között nem volt semmi, ami összekötötte volna őket.

Következmény: bármely regisztrált felhasználó a rendszer **bármely** projektjének taskjait,
sprintjeit, boardjait, oszlopait, kommentjeit és címkéit módosíthatta és törölhette.
Kihasználásához nem kellett GUID-találgatás: a támadó saját projektet hoz létre (automatikusan
Owner), és azon az útvonalon adja ki a hívást egy idegen entitás azonosítójával.
A `DeleteTaskAsync` és az `UpdateTaskAsync` a `projectId`-t **paraméterként sem kapta meg**.

**Megoldás:**
- `ITaskService`: `DeleteTaskAsync` és `UpdateTaskAsync` szignatúrája kiegészítve `projectId`-vel
- 5 service, 39+ lekérdezés kiegészítve `t.ProjectId == projectId` szűréssel:
  TaskService (14), SprintService (9), ColumnService (9), CommentService (4), LabelService (4), BoardService (2)
- `ColumnDefinition`-nek nincs `ProjectId` mezője, ott navigációs property-n keresztül: `cd.Board.ProjectId == projectId`
- A komment a taskhoz kötve (`c.TaskId == taskId`), az oszlop a boardhoz (`c.BoardId == boardId`)

**Menet közben talált, az auditban nem szereplő hibák:**
- `AddLabelToTaskAsync` a `labelId`-t **egyáltalán nem ellenőrizte** - nem hiányos szűrés volt,
  hanem teljesen hiányzó lekérdezés. Idegen projekt címkéje rákerülhetett a taskra, és mivel a
  task-lekérdezés join-olja a `Labels` táblát, a neve és színe meg is jelent a felületen.
- `AddAssigneeAsync` nem ellenőrizte a tagságot: bármely létező felhasználó azonosítója
  beküldhető volt, és a válasz visszaadta a nevét (felhasználó-megerősítés idegen fiókokra).
- LexoRank szomszéd-keresés: a `.Where(t => t.ColumnId == dto.ColumnId)` `null` ColumnId esetén
  **minden projekt** oszlop nélküli taskjára illeszkedett, így idegen task pozíciója
  folyhatott be a számításba. Mind a hat helyre bekerült a projekt-szűrés.

**Záró ellenőrzés:**
A teljes `Services/` mappa minden `X.Id == xId` alakú betöltése végignézve. A maradék mind
`p.Id == projectId` (ezt hitelesíti a handler) vagy `u.Id == userId` (globális entitás).
Egyetlen szűretlen maradt, `IntegrationService.VerifyIntegrationAsync` - ezt csak a
`WebhookController` hívja HMAC-kel már hitelesített integráció azonosítójával, nem felhasználói bemenet.

### SignalR hub: hiányzó tagsági ellenőrzés

**Probléma:**
A `ProjectHub.JoinProject(projectId)` semmilyen ellenőrzést nem végzett. Bármely bejelentkezett
felhasználó felcsatlakozhatott tetszőleges projekt csoportjára, és onnantól megkapta az összes
valós idejű broadcastot: task címek és leírások, kommentek teljes szövege, csatolmány-metaadatok,
a csapat összetétele és szerepkörei, a teljes activity feed, commit üzenetek és PR címek.

Fontos következmény: ez a hiba **szolgáltatta az IDOR-hoz szükséges azonosítókat**.
A broadcast payloadok `taskId`, `commentId`, `attachmentId` értékeket hordoznak, tehát a két hiba
láncba fűzve teljes cross-tenant írási hozzáférést adott egyetlen ismert projekt-GUID-ból.

**Megoldás:**
- `ProjectHub` konstruktorban megkapja az `AppDbContext`-et (a hub példány hívásonként jön létre saját scope-pal)
- `JoinProject`: `ProjectMembers.AnyAsync` tagsági ellenőrzés, bukás esetén `HubException`
- Mindkét metódus `Guid.TryParse`-szal validálja a bemenetet
- A csoportnév a normalizált GUID-ból épül - ez mellékesen egy néma hibát is megszüntetett:
  eddig a nyers kliens-string ment a csoportnévbe, a backend broadcast viszont `Guid`-ból,
  így eltérő betűméret esetén a kliens csendben nem kapott eseményt
- A frontend `AppLayout` már eddig is `.catch`-elte a hívást, így a hub üzenete toastban jelenik meg

### Stored XSS az ActivityFeed-ben

**Probléma:**
A `highlightDescription` az aktor nevét `<span>`-be csomagolta, és a kimenet `{@html}`-lel
renderelődött, escape nélkül. Ez volt az egyetlen `{@html}` a kódbázisban (`innerHTML` sehol),
de több felhasználói adat is befolyt ide: megjelenítendő név, fájlnév, projektnév, és a git
webhookon keresztül **commit üzenet és PR cím** is.

A megjelenítendő név volt a legkényelmesebb vektor: 120 karakter, tetszőleges tartalom, bármikor
módosítható a profil végponton. Enyhítő tényező, hogy a production CSP `script-src 'self'`
`unsafe-inline` nélkül, tehát a klasszikus token-lopó payload nem fut le - de a markup-injektálás
(hitelesnek látszó "jelentkezz be újra" link) és a CSS-injektálás (`style-src 'unsafe-inline'`
engedélyezett) ezzel nincs lefedve. Fejlesztői környezetben nincs CSP, ott a teljes
script-végrehajtás működik.

**Megoldás:**
- `highlightDescription` helyére `splitDescription`, ami a leírást `{ text, isActor }` részekre
  bontja az aktornév első előfordulásánál (a régi `.replace()` szemantikáját tartva)
- A sablonban `{#each}` + `{#if}`, szöveg-interpolációval - a Svelte itt automatikusan escape-el
- A kódbázisban ezzel nem maradt `{@html}` és `innerHTML`
- Mélységi védelem: `RegisterDtoValidator` és `UpdateProfileDtoValidator`
  `Matches(@"^[^<>&""'`]*$")` szabállyal kizárja a markup-karaktereket a megjelenítendő névből,
  és ugyanez bekerült a kliensoldali `validateDisplayName`-be is

### Munkamenet-érvénytelenítés jelszó- és 2FA-változáskor

**Probléma:**
Két külön hiba, közös következménnyel: a felhasználó azt hitte, elhárította az incidenst,
miközben nem történt semmi.

- `ChangePasswordAsync` és `ResetPasswordAsync` kizárólag a `PasswordHash` mezőt írta felül.
  A `RefreshTokens` táblában lévő élő tokenek érintetlenek maradtak, tehát a támadó
  `POST /api/auth/refresh` hívással korlátlanul fenntartotta a hozzáférést.
- `DisableTotpAsync` se jelszót, se TOTP kódot nem kért: egy ellopott access token elég volt
  a második faktor leszedéséhez. A `SetupTotpAsync` pedig **aktív 2FA mellett is felülírta
  a titkot** (`IsTotpEnabled` maradt `true`), amivel a támadó kizárhatta a jogos tulajdonost
  a saját fiókjából, miközben ő maga bent maradt.

**Megoldás:**
- Új privát `RevokeAllRefreshTokensAsync(userId)` az `AuthService`-ben (`ExecuteUpdateAsync`,
  egyetlen UPDATE), a visszavont tokenek száma bekerül a logba
- Hívja: `ChangePasswordAsync`, `ResetPasswordAsync`, `VerifyAndEnableTotpAsync`, `DisableTotpAsync`
- `DisableTotpAsync` új `DisableTotpDto`-t kap, `BCrypt.Verify` a jelszóra, hiba esetén 403
- `SetupTotpAsync` elutasítja a hívást, ha `IsTotpEnabled` már `true`
- `AuthController`: új `DeleteRefreshTokenCookie()` a válaszban, hogy a böngészőben ne maradjon
  egy már visszavont tokent hordozó süti
- Frontend: `UserSettingsModal` a ConfirmModal helyett jelszót kérő űrlapot mutat a 2FA panelen,
  és `sessionInvalidated` eseményt küld; az `AppLayout` erre lefuttatja a meglévő `handleLogout()`-ot
  (SignalR bontás + refresh timer leállítás + navigáció)

**Tudatos UX-döntés:**
A 2FA **bekapcsolása** után is kiléptet a rendszer. Ez extra kattintás, de van haszna:
az újra-bejelentkezés azonnal leteszteli, hogy az authenticator valóban működik.

### Auth felület: rate limiting, időzítési oracle, fiók-letiltás

**a) Regisztrációs rate limit megkerülése enumerációhoz**
Probléma: a "foglalt-e az email" ellenőrzés a rate limit **előtt** futott, tehát létező cím esetén
a metódus a számláló növelése előtt dobott. Korlátlan email-enumeráció.
Megoldás: a rate limit ellenőrzés a metódus legelejére került, minden ág elé.

**b) Időzítési oracle a bejelentkezésnél**
Probléma: `user == null || !BCrypt.Verify(...)` - a rövidzár miatt nem létező email esetén a
BCrypt el sem indult, létező email esetén viszont lefutott (~100 ms). A válaszidő-különbség
megbízhatóan elárulta, létezik-e a fiók.
Megoldás: statikus `DummyPasswordHash` (induláskor egyszer kiszámolva), a `Verify` a nem létező
ágon is lefut ellene. Érinti a `LoginAsync`-et és a `LoginWithTotpAsync`-et is.
Megjegyzés: a régi, alacsonyabb work factorral mentett jelszavak `Verify`-ja gyorsabb a 12-es
faktorú dummynál, tehát a különbség a régi fiókoknál nem tűnik el teljesen - jelszóváltáskor rendeződik.

**c) Jelszó-visszaállítás kizárásra használható**
Probléma: a kulcs `forgot_password:{email}` volt, csak email alapján. Bárki három kéréssel
egy órára kizárhatott bárkit a jelszó-visszaállításból. Ugyanaz a hiba, amit a loginnál már
javítottunk `login:{ip}:{email}`-re - itt elmaradt.
Megoldás: `forgot_password:{ip}:{email}`, mellé egy tágabb `forgot_password_ip:{ip}` limit
(15/óra) a sok címre szórt támadás ellen.

**d) Verifikációs email újraküldése korlátlan**
Probléma: nem volt rate limit. Egyszerre email-bombázás az áldozat felé és a Resend havi
3000-es keret kimerítése - ami után a jelszó-visszaállító levelek sem mennének ki.
Megoldás: `resend_verification:{ip}:{email}`, 3 kísérlet/óra, a controller 429-et ad rá.

**e) IsActive mező nem volt kikényszerítve**
Probléma: a `User.IsActive` mező létezett és konfigurálva volt, de a teljes kódbázisban
**sehol nem volt olvasva**. Ha egy üzemeltető letiltott egy fiókot az adatbázisban - ami a mező
létezéséből következően az elvárt művelet -, a felhasználó ettől függetlenül be tudott jelentkezni.
A letiltás csendben hatástalan volt.
Megoldás: ellenőrzés a `LoginAsync`, `LoginWithTotpAsync` és `RefreshTokenAsync` metódusokban.
A hibaüzenet szándékosan azonos a hibás jelszóéval, hogy a letiltás ténye ne szivárogjon ki.
Üzemeltetési tudnivaló: a letiltás csak az új bejelentkezést és a token-megújítást zárja ki,
a már kiadott access token a lejáratáig érvényes - letiltáskor a `RefreshTokens` sorokat is
érdemes visszavonni.

### Token-generálás, jelszó-hashelés, konfiguráció-validáció

**Biztonsági tokenek Guid.NewGuid()-ból**
Probléma: refresh token, email-verifikációs token, jelszó-visszaállító token és meghívó token
mind `Guid.NewGuid()`-ból származott. A .NET modern futtatókörnyezetében ez a gyakorlatban
CSPRNG-ből jön és 122 bit entrópiát ad, tehát nem törhető - a kifogás elvi: a dokumentáció
nem **garantálja** a kriptográfiai minőséget.
Megoldás: új `Common/Security/SecureTokenGenerator.cs` (`RandomNumberGenerator.GetBytes(32)`,
URL-biztos Base64, 256 bit). Használatba véve mind a hat `AuthService`-beli helyen és a
`TeamService` meghívó tokenjénél. A régi tokenek a lejáratukig érvényesek, nincs migráció.

**BCrypt work factor rögzítése**
Probléma: a `HashPassword(password)` a könyvtár alapértelmezettjét használta, ami nem látszik
a kódból és egy csomagfrissítéssel csendben megváltozhat.
Megoldás: `BcryptWorkFactor = 12` konstans mind a három hívásnál. A `Verify` a hash-ből olvassa
ki a faktort, ezért a meglévő jelszavak érvényben maradnak, és a felhasználók fokozatosan
kerülnek át jelszóváltáskor.

**JWT_SECRET fail-fast**
Probléma: csak a **létezés** volt ellenőrizve. Az `ENCRYPTION_KEY`-nél ez példásan meg volt oldva
(pontosan 32 bájt, különben az app el sem indul), a JWT titoknál hiányzott - egy rövid titok
esetén a hiba csak az első bejelentkezéskor, futásidőben derült volna ki.
Megoldás: ugyanaz a minta a `Program.cs`-ben, `UTF8.GetByteCount(jwtSecret) < 32` esetén
`InvalidOperationException` induláskor.

### Naplózás: személyes adatok kivezetése

**Probléma:**
Az email címek strukturált mezőként kerültek a Seq-be sikeres és sikertelen bejelentkezésnél,
regisztrációnál, rate limit eseménynél és jelszó-visszaállításnál. GDPR-szempontból ez
problémás, és a `SCHEDULE.md` korábban maga is jelezte.
(Pozitívum, amit az audit külön rögzített: jelszó, token vagy secret **sehol** nem került logba.)

**Megoldás:**
- Ahol van azonosított felhasználó, ott `UserId` szerepel az email helyett
- Ahol nincs (sikertelen bejelentkezés, foglalt email, nem létező címre indított visszaállítás),
  ott új `EmailRef` helper: a JWT titokkal kulcsolt HMAC-SHA256 első 12 hex karaktere
- Ez determinisztikus, tehát a bejegyzések továbbra is összefűzhetők egy fiókra, de a cím
  a napló birtokában sem állítható vissza
- Az `AuthService` egyetlen naplóbejegyzése sem tartalmaz nyers email címet

Hátravan a GDPR-teljességhez: a Seq megőrzési idejének beállítása és a törlési mechanizmus.
Ez üzemeltetési feladat, nem kódváltozás.

### Git webhook megerősítése

**Fail-open aláírás-ellenőrzés**
Probléma: a provider-elágazásnak (`GitHub` / `GitLab`) nem volt `else` ága, tehát ismeretlen
provider esetén **egyetlen ellenőrzés sem futott le**, és a feldolgozás simán továbbment.
A validátor ma csak a két értéket engedi, tehát nem volt kihasználható - de a szerkezet
fail-open volt, és egy új provider hozzáadásakor azonnal védtelen végponttá vált volna.
Megoldás: explicit `else` ág `401 Unauthorized` válasszal és `LogWarning`-gal.

**Hiányzó bemenet-ellenőrzés és korlátozás**
Probléma: a `JsonDocument.Parse` a `try` blokkon kívül volt (hibás JSON = 500), nem volt
méretkorlát a payloadon (a teljes body memóriába olvasódik, majd az `EnableBuffering` miatt
még egyszer pufferelődik), és nem volt rate limit. Az integráció-lekérdezés az aláírás-ellenőrzés
**előtt** fut, tehát a DB hitelesítés nélkül terhelhető volt.
Megoldás: a parse saját `try`-ba került (`JsonException` -> 400), `[RequestSizeLimit(1_000_000)]`
a végpontra, és `webhook:{webhookToken}` kulcsú rate limit (60/perc) **az integráció-lekérdezés előtt**,
429 + `Retry-After` válasszal.

> **Utólagos pontosítás (2026-11-28).** A méretkorlát **5 MB**-ra emelve. Az 1 MB kevés volt:
> a GitHub legfeljebb 2048 commitot küld egy push payloadban, commitonként 400-700 bájttal,
> tehát a valós csúcs 1-3 MB - a korlát így olyan pushokat zárt ki, amelyeket a szolgáltató
> kézbesített. A méret túllépése ráadásul az **egész** pusht elveszi, nyilvántartási sor nélkül,
> mert a payload nem is kerül értelmezésre. A korlát megtartása viszont indokolt: a törzs a
> hitelesítés ELŐTT olvasódik be, és a rate limit a kérésben kapott tokenre kulcsol (más
> tokennel új vödör), tehát ez az egyetlen határ az azonosítás előtti memóriafoglalásra.

**Regex felhasználói adatból**
Probléma: a task-kulcs mintába a `ProjKey` escape nélkül interpolálódott. Jelenleg nem
kihasználható, mert a validátor `^[A-Z0-9]+$`-ra korlátozza - de a konstrukció törékeny,
a validátor egyetlen lazítása regex-injektálást és ReDoS-t nyitna egy webhook payloadon futó
mintaillesztésben.
Megoldás: `Regex.Escape(project.ProjKey)` és 100 ms-os timeout a `Regex.Matches` hívásra.

### Központi hibakezelés és tipizált kivételek

**Probléma:**
A `catch (Exception ex) -> BadRequest(ex.Message)` minta **mind a 16 controlleren** végigfutott,
92 helyen. Három külön baj egyszerre:
- Információszivárgás: az `ex.Message` bármilyen belső kivétel szövege lehetett - EF Core / Npgsql
  hibaüzenet (táblanevek, oszlopnevek, constraint-nevek), MinIO SDK hiba (bucket név, endpoint),
  null reference részletek
- Felhasználó-enumeráció: az auth végpontokon a service pontos üzenetei mentek ki nyersen
  ("Ez az email már foglalt!", "Felhasználó nem található!" vs. "Az email cím már van megerősítve!"),
  ami ellentmondott a forgot-password végponton tudatosan bevezetett általános válasznak
- Hibás státuszkódok: a "nem található" és a "nincs jogosultság" is 400-ként ment ki, ami a
  kliensoldali hibakezelést pontatlanná tette és a monitorozásban elrejtette a valódi mintázatokat

Emellett a `GlobalExceptionHandlerMiddleware` nem vizsgálta a `Response.HasStarted` állapotot:
a streamelt fájlletöltés közben keletkező hiba másodlagos kivételt okozott, ami elfedte az eredetit.

**Megoldás - kivétel-hierarchia:**
- Új `Common/Exceptions/AppException.cs` absztrakt ős, saját `StatusCode` tulajdonsággal
- Leszármazottai: `NotFoundException` (404), `ValidationException` (400), `ForbiddenException` (403),
  `ConflictException` (409, optimistic concurrency és duplikátumok), és a meglévő
  `RateLimitException` (429), amely szintén erre az ősre került
- A szerződés egy mondat: **csak az `AppException`-ből származó kivételek üzenete hagyhatja el a szervert**

**Megoldás - middleware:**
- `AppException` -> saját státuszkód + saját üzenet, `LogWarning`
- Minden más -> 500 + "Belső szerverhiba történt!", `LogError`, a részletek kizárólag a naplóba
- Új `WriteErrorAsync` helper `Response.HasStarted` ellenőrzéssel: ha a válasz már elindult,
  `context.Abort()` a másodlagos kivétel helyett; egyébként `Response.Clear()`, hogy a korábban
  kirakott `Content-Disposition` ne ragadjon a hibaválaszon

**Megoldás - rétegek átállítása:**
- 92 `catch` blokk törölve 16 controllerből, a `try` kerettel együtt
- 177 `throw new Exception` tipizált kivételre cserélve 14 service-ben
- Besorolás: "nem található" -> 404; "időközben módosult" és duplikátumok -> 409;
  jogosultsági szabály (saját komment, tulajdonos védelme) -> 403; minden más üzleti szabály -> 400
- A refactor összesen -855 / +323 sor: nagyobb részt **töröl**, mint amennyit hozzáad

**Utólagos tisztítás - a visszamaradt naplózók:**
A `catch` blokkok törlésével a controllerek `ILogger<T>`-je **használaton kívül maradt**: a
hibanaplózás a middleware dolga lett, a controllerek pedig semmi mást nem naplóztak. A
konstruktorokban mégis ott maradt, mert fordítási hibát nem okozott, és a C# a használaton
kívüli, csak hozzárendelt mezőre nem ad figyelmeztetést. Mérve: **15 controllerben nulla**
`_logger.Log*` hívás volt.

Mind a 15 helyen törölve a mező, a konstruktor-paraméter és a hozzárendelés (-73 / +14 sor).
Ahol ezzel egyetlen függőség maradt, a konstruktor egy sorba került. Két dolog **nem** változott:
a `WebhookController` naplózója marad, mert ott 8 valódi hívás van (a webhook-elutasítások
okának megkülönböztetése), és a szolgáltatások naplózói is maradnak - ott ellenőrizve
mindegyik használt.

Ez azért érdemel megjegyzést, mert a halott függőség nem semleges: azt sugallja a következő
olvasónak, hogy a controllernek **dolga van** a naplózással, és a következő hibakezelés
kísértést ad arra, hogy megint a controllerbe kerüljön, ne a middleware-be.

**Két szándékosan megtartott try/catch:**
a `WebhookController` `JsonException` ága, és az `AuthController.ResendVerification`, ami
elnyeli a `NotFoundException`/`ValidationException`-t és egységes 200-at ad
("Ha az email cím megerősítésre vár, elküldtük...") - ugyanaz a minta, mint a forgot-password-nél.

**Egy döntés, ami nem magától értetődő:**
Üzleti hibára sehol nem adunk 401-et. A frontend axios interceptere a 401-re token-frissítést és
újraküldést indít, tehát egy hibás jelszó felesleges kört futna. A megerősítést igénylő műveletek
(2FA kikapcsolása) ezért 403-at adnak, a bejelentkezési hiba 400-at.

**Frontend illesztés:**
A hibaválasz `{"error": "..."}` alakú JSON lett. A 90 hívási helyet nem írtuk át - a `client.ts`
interceptorában egy helyen csomagoljuk ki, így az `e.response?.data` továbbra is szöveg marad.

**A regisztráció szándékosan megtartja az "Ez az email már foglalt!" üzenetet:**
enélkül a felhasználó nem tudná, miért nem jött létre a fiókja. A javított rate limit sorrend
miatt ezt a végpontot most már ténylegesen fogja a limit (5/óra/IP), ami az enumerációt
használhatatlanná teszi.

### Fájlfeltöltés megerősítése

**Content-type whitelist nem érvényesült**
Probléma: a `GeneratePresignedPutUrlAsync` megkapta a `contentType` paramétert, de **sehol nem
használta** - nem épült be az aláírásba. A `ConfirmUploadAsync` ezen nem javított: csak a méretet
ellenőrizte, az adatbázisba pedig a kliens által **bejelentett** típus került. A `ValidateFile`
whitelistje így a presigned úton csak formalitás volt: a felhasználó bejelentett `image/png`-t,
és bármit feltölthetett.
Megoldás: `.WithHeaders(["Content-Type"] = contentType)` a presigned argumentumokba, második
rétegként pedig a confirm összeveti a `StatObject` által visszaadott típust a bejelentettel.
**Ez a megoldás felében téves volt** - a `WithHeaders` nem teszi a fejlécet az aláírásba, tehát
a tároló nem utasítja el az eltérő típussal érkező PUT-ot. A tényleges javítás az aláírt POST
policy; lásd *Az aláírt feltöltés kikényszerítése: PUT helyett POST policy*.
(Enyhítő tényező volt, amit az audit külön kiemelt: a letöltés `Content-Disposition: attachment`
+ `nosniff` fejlécekkel megy, tehát stored XSS ezen az úton nem volt - ez helyes tervezési döntés.)

**Tárhely-kimerítés**
Probléma: a presigned PUT-nak nincs szerveroldali méretkorlátja, a tényleges kikényszerítés csak
a confirm lépésben történik - akkor viszont a fájl már fent van. Aki nem hívja meg a confirmot,
annak az objektuma az `OrphanCleanupJob` következő futásáig marad, ami `PeriodicTimer`-rel
**az első tickig végigvárja a teljes intervallumot** (24 óra), és minden újraindítás után elölről kezdi.
Megoldás: `presigned_upload:{userId}` rate limit (60 kérés / 10 perc), és a cleanup mostantól
**induláskor is lefut**, nem csak az első intervallum után.
Nyitva maradt: MinIO bucket lifecycle szabály és tárhelykvóta - üzemeltetési/termékdöntés.

**Feltöltés-megerősítés hiányzó kötései**
Probléma: a `ConfirmUploadAsync` nem ellenőrizte, hogy a hívó azonos-e a presigned URL kérőjével,
tehát a 2 perces ablakon belül a projekt bármely tagja megerősíthette más függőben lévő
feltöltését, és a fájl az ő nevén jelent meg. Emellett a route-ból érkező `taskId` felülírta a
naplózottat, és sehol nem volt ellenőrizve, hogy az a task a projekthez tartozik-e.
Megoldás: `log.CreatedById == _currentUserService.UserId` ellenőrzés (403 + `LogWarning`),
és a `taskId` kötése `ProjectTasks.AnyAsync(t => t.Id == ... && t.ProjectId == projectId)` feltétellel.

### Jogosultsági réteg és üzleti szabályok

**Admin megkerülhette az Owner-only archiválást**
Probléma: az archiválás dedikált végpontja Owner jogosultságot követel, az általános frissítő
végpont viszont csak Admint - és az `UpdateProjectDto` tartalmazta az `IsArchived` mezőt, amit
a service alkalmazott is. Egy Admin `PUT /api/projects/{id}` kéréssel archiválhatta a projektet.
Visszafelé nem működött: az archivált projekten a `ProjectNotArchivedFilter` blokkolja az írást,
tehát az Admin nem tudta visszavonni - a gyakorlatban tartós szolgáltatásmegtagadás a projekt felett.
Megoldás: az `IsArchived` mező **törölve** a DTO-ból, és a service sem állítja többé.
Állapotváltás kizárólag a két dedikált végponton. A DTO-ban kommentben rögzítve, miért nincs
ott a mező, hogy egy későbbi "hiányzik egy property" reflex ne tegye vissza.

**ProjectRoleHandler: 500-as hibák és hardcode-olt szerepkörök**
Probléma: `Guid.Parse` (nem `TryParse`) a claimen és a route értéken, tehát hibás formátumú
`projectId` az URL-ben kezeletlen `FormatException`-t dobott a jogosultsági rétegben -> 500.
Emellett a szerepkör-hierarchia hardcode-olt string lista volt, holott a `ProjectRoles` osztály
létezik: ha bárhol elgépelődik egy szerepkör neve, az `IndexOf` -1-et ad, és a `-1 >= -1`
összehasonlítás **igaz** - egy ismeretlen szerepkörű tag ismeretlen követelmény esetén átment volna.
Megoldás: `Guid.TryParse` mindkét helyen (sikertelenség -> `return`, ami elutasítás);
a hierarchia átkerült a `ProjectRoles.Hierarchy` konstansba új `RankOf()` helperrel;
és ha akár a szerepkör, akár a követelmény ismeretlen, a handler `LogWarning`-gal elutasít - fail-closed.

**Örökre élő meghívó linkek**
Probléma: ha a felhasználó nem töltötte ki a lejárat mezőt, `DateTime.MaxValue` került az
`ExpiresAt`-ba - soha le nem járó, korlátlanul felhasználható meghívó. Egy ilyen link
(chat-előzmény, e-mail, képernyőkép) évekkel később is beengedte volna a birtokosát.
Megoldás: `DefaultInviteExpiryDays = 7`. A validátor korábban is 30 napban maximálta a
megadható értéket, tehát a felső korlát megvolt - csak az alapértelmezés hiányzott.

### Titkosítási migráció és háttérfeladat-stabilitás

**Webhook secret migráció rossz kulccsal adatvesztést okozhatott**
Probléma: a "plain text-e még?" detektálás azon alapult, hogy a `Decrypt` dob-e kivételt.
Csakhogy a `Decrypt` több okból is dobhat: rossz `ENCRYPTION_KEY`, sérült adat, base64 hiba.
Ha az `ENCRYPTION_KEY` bármikor lecserélődik (kulcsrotáció, hibás deploy, helyreállítás másik
környezetből), a metódus **minden helyesen titkosított secretet** plain textnek minősített volna,
és újratitkosította volna az új kulccsal a régi ciphertext fölé. Az eredeti secret ezzel
visszafejthetetlenül elvész, minden Git integráció működésképtelenné válik - és mindez
hibaüzenet nélkül, mert a művelet "sikeresen" lefut.
Megoldás:
- Az `EncryptionService.Encrypt` mostantól `enc:v1:` prefixszel jelöli a kimenetét, a `Decrypt`
  a prefixes és a régi, prefix nélküli értéket egyaránt kezeli - nincs adatmigrációs kényszer
- A migráció formátum alapján dönt: a már megjelölt sorokat a lekérdezés ki sem hozza
  (kulcscsere nem tud kárt tenni bennük); a nyilvánvalóan plain text (nem base64 vagy 28 bájtnál
  rövidebb) titkosításra kerül; a ciphertextnek látszó, de vissza nem fejthető sorokat
  **változatlanul hagyjuk** `LogError` mellett - ez rossz kulcsra utal, és épp az újratitkosítás
  semmisítené meg az eredetit
- A metódus azonnal kilép, ha nincs feldolgozandó sor, és a `SaveChangesAsync` a `foreach`-en
  belülre került, hogy egy hibás sor ne vigye magával a többit

**OrphanCleanupJob leállíthatta a teljes API-t**
Probléma: a `while` cikluson belüli `CleanupOrphansAsync()` hívás körül nem volt `try/catch`.
A metódus per-elem szinten szépen kezelte a hibákat, de az azt megelőző lekérdezés nem.
A .NET 6 óta a `BackgroundServiceExceptionBehavior` alapértelmezése `StopHost`: egy átmeneti
PostgreSQL-hiba a cleanup pillanatában **az egész API-replikát leállította volna**.
Megoldás: a ciklus törzse `RunCleanupSafelyAsync` wrapperbe került, ami `try/catch`-eli a teljes
hívást és `LogError`-ral naplóz.

### Infrastruktúra megerősítése

**Redis hitelesítés nélkül futott**
Probléma: nem volt `requirepass` és a `REDIS_CONNECTION` sem tartalmazott jelszót. A Redis nincs
kitéve az internetre (nincs `ports:` mapping, ez helyes), de a `pma-internal` bridge hálózaton
bármelyik konténer korlátlanul elérte. Ez a rate limit kulcsok `DEL`-lel való törlését
(korlátlan brute force), és a SignalR backplane olvasását/manipulálását tette lehetővé.
Megoldás: `command: redis-server --requirepass ${REDIS_PASSWORD}` és hitelesített healthcheck.
Új környezeti változó: `REDIS_PASSWORD`, és a `REDIS_CONNECTION` kiegészítve a jelszóval.

**Hiányzó biztonsági fejlécek**
Probléma: az API routerre egyetlen middleware volt kötve, és az sem biztonsági célú (`api-ws`,
ami az `X-Forwarded-Proto`-t állítja). Az `api.trunkpeter.com` válaszai semmilyen biztonsági
fejlécet nem kaptak. A `frontend-security` middleware-ből pedig hiányzott a HSTS és a `contentTypeNosniff`.
Megoldás: új `api-security` headers middleware (`contentTypeNosniff`, `frameDeny`, `referrerPolicy`,
HSTS), rákötve az API routerre a meglévő mellé; a `frontend-security` kiegészítve HSTS-sel és nosniff-fel.
Tudatos döntés: a `stsSeconds` egyelőre **300 másodperc**, `includeSubdomains` és `preload` nélkül.
Indok: amit a böngésző eltárolt, azt a szerver nem tudja visszavonni, csak lejáratni - egy 1 éves
érték egy elrontott aldomain esetén hosszú időre elvágná a felhasználót. A rövid érték hibás
beállítás esetén 5 perc alatt elévül. Ha egy hét után minden rendben, felvihető 31536000-re.

**A konténerek root felhasználóként futottak**
Probléma: egyik Dockerfile sem tartalmazott `USER` direktívát. Egy kódfuttatási hiba esetén a
támadó azonnal root a konténer névterében, ami megkönnyíti a kitörési kísérleteket és az
oldalirányú mozgást a belső hálózaton.
Megoldás: `USER app` a backend runtime stage-ében (az 5178-as port 1024 fölött van, tehát
nem-rootként is köthető); a frontend runtime image `nginx:alpine` helyett
`nginxinc/nginx-unprivileged:alpine` `EXPOSE 8080`-nal. Ehhez az `nginx.conf` `listen` direktívája
és a Traefik `loadbalancer.server.port` is 8080-ra változott.

**Nginx verzió szivárgás**
Probléma: nem volt `server_tokens off;`, így a `Server` fejléc kiadta a pontos nginx verziót.
Megoldás: `server_tokens off;` a `server` blokkba.

**Refresh token cookie egységesítése**
Probléma: a `logout` `Cookies.Delete` hívása csak `Path`-t adott meg, `Domain`-t nem - a sütit
viszont `Domain=.trunkpeter.com`-mal állítottuk be, tehát a böngésző nem azonosította, és a süti
production-ben **bent maradt**. Emellett a domain hardcode-olva volt a controllerben.
Megoldás: új `Common/Options/CookieOptions.cs`, a `Program.cs` a `COOKIE_DOMAIN` környezeti
változóból tölti, és a beállító/törlő fejléc egyetlen `BuildCookieOptions()` helperből épül -
így a két oldal nem tud eltérni. Új környezeti változó: `COOKIE_DOMAIN`.

**Két nem biztonsági hiba, ami itt derült ki:**
- `npm install` -> `npm ci`: a `package-lock.json` mostantól kötelező érvényű, a build reprodukálható
- `ENV VITE_SIGNALR_KEEPALIVE_ENABLED=$VITE_SIGNALR_KEEPALIVE_SECONDS` copy-paste hiba (lásd lent)
- `VITE_JWT_ACCESS_TOKEN_LIFETIME` build arg: a compose átadta, de a Dockerfile-ban nem volt
  `ARG` deklaráció, így csendben elveszett

### CI pipeline bevezetése

**Probléma:**
A `.github/workflows/` üres volt. Biztonsági vagy funkcionális regressziót semmi nem fogott el,
a 745 soros tesztlefedettség csak akkor futott, ha valaki kézzel elindította.

**Megoldás:**
- Új `.github/workflows/ci.yml`, push és pull request eseményre
- Backend job: `dotnet restore` / `build` / `test` a `ProjectManager.slnx`-re, .NET 10
- Frontend job: `npm ci` + `npm run build`, Node 20, npm cache a lockfile alapján
- A `npm ci` ugyanaz, mint a Dockerfile-ban - a CI és a production build ugyanazt a
  függőségi fát használja
- Típusellenőrzés jelenleg nincs benne, mert a `build` script csak `vite build`;
  ha később bekerül a `svelte-check`, külön lépésként jöhet

### SignalR keepalive - a deploy után előjött hiba

**Probléma:**
A biztonsági javítások deployja után a WebSocket kapcsolat kb. 30 másodpercenként megszakadt,
majd automatikusan helyreállt, és újra megszakadt. Kliensoldali hibaüzenet:
`Server returned an error on close: Connection closed with an error.`

**Ok:**
A hibát az infrastruktúra-etapban javított `ENV` elgépelés hozta elő:

```dockerfile
ENV VITE_SIGNALR_KEEPALIVE_ENABLED=$VITE_SIGNALR_KEEPALIVE_SECONDS   # régi, hibás
```

A kliens `import.meta.env.VITE_SIGNALR_KEEPALIVE_ENABLED === 'true'` alapján dönt. Az elgépelés
miatt ez a változó a **másodpercek** értékét kapta (`"50"`), és `"50" === 'true'` hamis - tehát a
`withKeepAliveInterval(...)` hívás **soha nem futott le**. Végig a SignalR beépített 15 másodperces
alapértéke tartotta életben a kapcsolatot.

Az elgépelés javítása után a beállítás **először aktiválódott**: a kliens 50 másodpercenként
pingelt, miközben a szerver `ClientTimeoutInterval` alapértéke 30 másodperc. A szerver minden
alkalommal bontotta a kapcsolatot, mielőtt a kliens megszólalt volna.

**Megoldás:**
- `AddSignalR` explicit időzítést kapott: `KeepAliveInterval = 15s`, `ClientTimeoutInterval = 60s`
- A kliensoldali érték 5 és 30 másodperc közé szorítva, eltérés esetén `console.warn`
- `VITE_SIGNALR_KEEPALIVE_SECONDS` 50-ről 15-re állítva (ez a dokumentált és a könyvtár alapértéke)
- A kettő együtt garantálja a SignalR alapszabályát: a szerver timeoutja legalább kétszerese
  a kliens ping-periódusának

**Tanulság a dokumentációhoz:**
A korábbi "SignalR WebSocket keepalive" fejezet szerint a funkció elkészült és production-ben
tesztelve lett, a "Cloudflare timeout nem következik be" ellenőrzés pedig zöld lett.
Mindkettő igaz volt a **végeredményt** tekintve, de nem attól, amitől hittük: a beállított 50
másodperc soha nem érvényesült, a 15 másodperces alapértelmezés dolgozott helyette.
Ilyet nagyon nehéz észrevenni, mert a rendszer működik - csak nem a feltételezett okból.

### Tudatosan nyitva hagyott tételek

Ezek a javítások szándékosan maradtak ki, mert üzemeltetési vagy termékdöntést igényelnek:

- **MinIO service account**: az alkalmazás a `MINIO_ROOT_USER` credentiallel dolgozik.
  Korlátozott jogú service account létrehozása MinIO-oldali művelet (`mc admin user add` +
  bucket policy), nem compose-változás.
- **MinIO bucket lifecycle és tárhelykvóta**: a presigned feltöltés rate limitje és a
  gyakoribb cleanup enyhíti a kockázatot, de a lifecycle szabály akkor is véd, ha a job nem fut.
- **Seq megőrzési idő és törlési mechanizmus**: a naplókból kikerült a nyers email cím,
  de a GDPR-teljességhez retention policy is kell.
- **HSTS felemelése 1 évre**, majd külön mérlegelés után `includeSubdomains`.
  A `preload` tudatos, nehezen visszafordítható döntés - ne audit-javítás mellékhatásaként kerüljön be.
- **GitHub IP-allowlist a webhook végponton**: külső listát (`https://api.github.com/meta`)
  és periodikus frissítést igényel.
- **Access token a SignalR query stringjében**: ez a WebSocket kapcsolat szabványos megoldása,
  nem hiba (a böngésző WebSocket API-ja nem enged egyedi fejlécet). Következménye, hogy a JWT
  megjelenik a Traefik és a Cloudflare hozzáférési naplóiban - a válasz erre a Traefik access log
  konfigurálása és az alacsony `JWT_EXPIRY_MINUTES`, nem kódváltozás.
- **Jogosultsági regressziós tesztek**: a CI most már fut, de az IDOR javításokra még nincs
  automatizált teszt (idegen projekt entitás-ID -> 404). Ez a legfontosabb következő lépés.

### Függőség-audit és az npm supply chain kockázat

**Miért készült:**
A biztonsági audit tudatosan kihagyta a dependency/CVE ellenőrzést ("nincs dependency audit" -
a lefedettség korlátai között rögzítve). Ezt utólag pótoltuk, egy konkrét incidens kapcsán:
2026. március 31-én egy axios karbantartói fiók feltörése után rosszindulatú verziók kerültek fel
az npm-re (1.14.1 és 0.30.4), amelyek egy `plain-crypto-js` nevű álfüggőségen keresztül
juttattak be távoli hozzáférést biztosító kódot.

**Amit az npm registryben ellenőriztünk:**
A pontos mechanizmust külső forrás nélkül nem tudtuk igazolni, a verziótörténet viszont
egyértelmű nyomot hagyott:

```
1.14.0    2026-03-27
   ???                <- 1.14.1 HIÁNYZIK a registryből
1.15.0    2026-04-08

0.30.3    létezik
   ???                <- 0.30.4 HIÁNYZIK a registryből
```

Az npm nem tartalmaz lyukas verziósorozatot: egy hiányzó verzió két meglévő között azt jelenti,
hogy kiadták, majd visszavonták (unpublish, 72 órán belül lehetséges). Pontosan az a két verzió
hiányzik, amit a beszámoló megnevez, két külön kiadási ágon - ez nem egy elrontott build utólagos
takarítására vall, hanem koordinált visszavonásra. A dátum is illeszkedik: március 31. beleesik
az 1.14.0 és az 1.15.0 közötti résbe.

**A projekt nem volt érintett:**
A lockfile az `axios@1.13.6`-ot rögzítette integrity hash-sel, ami 2026-02-27-én jelent meg -
egy hónappal a kompromittált kiadás előtt. A `plain-crypto-js` sehol nem szerepelt a fában.
A 2025 szeptemberi npm-hullám érintett csomagjai (`chalk`, `debug`, `ansi-styles`, `strip-ansi`,
`color-convert`) szintén tiszták voltak: a fában vagy nem szerepeltek, vagy a régebbi,
nem érintett kiadási ágon álltak.

**Az eredmény:**
- **Backend (NuGet): tiszta.** `dotnet list package --vulnerable --include-transitive` mindkét
  projektre "no vulnerable packages". 12 csomag elavult (a legnagyobb elmaradás: `Resend`
  0.8.0 -> 0.16.0, `Swashbuckle` 9 -> 10), de egyik sem hordoz ismert sebezhetőséget.
- **Frontend (npm): 12 találat** - 8 magas, 3 közepes, 1 alacsony.

**A 12 találat valós kitettsége:**
Az `npm audit` nem tudja, milyen környezetben fut a kód, ezért a nyers számnál fontosabb volt
végignézni, mi érinti ténylegesen ezt az alkalmazást:

| Csomag | Találat jellege | Érinti? |
|---|---|---|
| axios (11 advisory) | Zöme Node.js adapter: NO_PROXY bypass, SSRF, proxy-auth szivárgás, maxBodyLength | Nem - a böngésző-build XHR/fetch adaptert használ |
| axios (prototype pollution) | Config merge, validateStatus, parseReviver gadgetek | Elvben igen, de kihasználásához már futó támadó-JS kell |
| svelte (4 advisory) | 3 db SSR XSS, 1 db DOM clobbering | Az SSR-esek nem (ez SPA), a DOM clobbering elvben igen |
| vite (4 advisory) | Mind a dev szerverre: path traversal, fs.deny bypass, WebSocket fájlolvasás | Productionben nem, csak fejlesztői gépen |
| esbuild, nanoid, postcss, picomatch | Build-lánc, vite tranzitív | Dev-only, production bundle-be nem kerül |
| ws | Memory exhaustion DoS (signalr tranzitív) | Nem - a signalr futásidejű platform-ellenőrzéssel dönt, a ws nincs a böngésző bundle-ben |
| follow-redirects, form-data | axios tranzitív | Node-only adapter |

Egyik találat sem adott azonnal kihasználható támadási felületet ebben az alkalmazásban.
A frissítés indoka nem a súlyosság volt, hanem hogy a lemaradás ne nőjön akkorára, ahol
egy jövőbeli valódi incidens már nagy ugrást igényel.

### Csomagfrissítés a 30 napos szabállyal

**Probléma a naiv megközelítéssel:**
Az első javaslat a legfrissebb elérhető verziókra frissített volna. Ez rossz reflex: **a legfrissebb
kiadás az, amelyiknél a legkevesebb idő volt egy esetleges kompromittálás észlelésére.**
A márciusi axios-esetet órák alatt elkapták, a 2025 szeptemberi hullámot napok alatt - de ez
nem garantált, és a lemaradás nélkül futó projekt pontosan a felfedezés előtti ablakba lép be.

**A szabály:**
Ne a legfrissebb verziót vegyük, hanem a legfrissebb olyat, ami **legalább 30 napja kint van**
és már lezárja az összes nyitott advisoryt. Egy hónap alatt a csomagot sok ezer projekt lehúzta,
a biztonsági cégek elemezték - ha van benne valami, addigra kiderül.

Ez formalizálja azt a szokást, ami a márciusi incidenskor megvédte a projektet: a csomagok
nem frissülnek reflexből minden alkalommal.

**Megoldás - a frissített csomagok:**

| Csomag | Erről | Erre | A verzió kora | Elérhető legújabb |
|---|---|---|---|---|
| `axios` | 1.13.6 | 1.19.0 | 40 nap | 1.20.0 (11 napos - kihagyva) |
| `svelte` | 5.53.9 | 5.56.8 | 43 nap | 5.57.0 (8 napos - kihagyva) |
| `vite` | 7.3.1 | 7.3.6 | 74 nap | 7.3.6 |
| `echarts` | 6.0.0 | 6.1.0 | 111 nap | 6.1.0 |
| `@microsoft/signalr` | 10.0.0 | 10.0.11 | 34 nap | 10.0.11 |
| `ws` (tranzitív) | 7.5.10 | 7.5.13 | 51 nap | 7.5.13 |

**Megoldás - overrides a build-láncra:**
Az öt közvetlen csomag frissítése után öt tranzitív találat maradt, mert az `npm install` nem nyúl
olyan csomagokhoz, amelyeket nem kérünk. Négyüknél a szülő verziótartománya engedte a javítást,
de a legfrissebb elérhető verzió túl friss volt (a `postcss` 8.5.28 például 3 napos), ezért
`overrides`-szal rögzítettük a szabálynak megfelelőt:

```json
"overrides": {
  "postcss": "8.5.26",   "nanoid": "3.3.18",
  "picomatch": "4.0.5",  "esbuild": "0.28.1"
}
```

Mind a négy kizárólag a build-lánc része, a production bundle-be nem kerül.
Ezek az `overrides` bejegyzések **ideiglenesek**: amikor a vite egy későbbi verziója magától
behúzza a javított verziókat, törölhetők.
A `ws`-hez nem kellett override: a signalr `^7.5.10` tartománya engedi a javított 7.5.13-at.

**Eredmény: 12 találatból 0.**

### A lockfile diff mint kötelező review-lépés

**Probléma:**
A márciusi támadás nem egy meglévő csomag verziószámának emelésével működött, hanem egy
**új álfüggőség** (`plain-crypto-js`) beillesztésével. Egy frissítés átnézésénél tehát nem elég
a verziószámokat végigfutni - az újonnan **megjelenő csomagneveket** kell keresni.

**Megoldás:**
A frissítés után a lockfile diffet erre a szempontra néztük át. Négy új csomag került a fába,
mind az axios új `https-proxy-agent` függősége miatt:

```
+ https-proxy-agent  5.0.1   (2022-04-14, 1606 napja)
+ agent-base         6.0.2   (2020-10-23, 2144 napja)
+ ms                 2.1.3   (2020-12-08, 2098 napja)
+ debug              4.4.3   (2025-09-13,  358 napja)
```

Csomag nem tűnt el, ismeretlen név nem jelent meg.

**A `debug` esete jól mutatja, miért érdemes ezt megnézni.** Ez az a csomag, amelyik a 2025
szeptemberi npm-hullám egyik fő áldozata volt, és a verziótörténete elmondja a történetet:

```
4.4.1   2025-05-13
4.4.2   2025-09-08   <- a kompromittált kiadás
4.4.3   2025-09-13   <- 5 nappal később: a tiszta javítás
```

A fába a 4.4.3 került, ami 358 napja kint van. Rendben van - de csak azért tudjuk ezt,
mert megnéztük.

**Ellenőrzés:**
- `npm audit` -> 0 sebezhetőség
- `npm run build` -> sikeres, 4599 modul, csak a korábbi figyelmeztetések (chunk méret,
  signalr `/*#__PURE__*/` komment)
- A production bundle átvizsgálva: a `https-proxy-agent`, `agent-base`, `proxy-from-env` és
  `follow-redirects` **egyike sem szerepel benne** - ez visszaigazolja, hogy az axios
  proxy/SSRF advisory-k valóban nem érintették ezt az alkalmazást

### Amiért ez a kontroll egyáltalán működik

Érdemes összekötni két, egymástól függetlenül született döntést.

Az infrastruktúra-etapban a frontend Dockerfile `npm install`-ról **`npm ci`**-re váltott
(eredetileg reprodukálható build indokkal), és a CI is ezt használja. Ez a váltás az, ami a
verziókontrollt egyáltalán lehetővé teszi:

| | `npm install` (korábban) | `npm ci` (mostantól) |
|---|---|---|
| Mit telepít | A tartománynak megfelelő legfrissebbet | Pontosan azt, ami a lockfile-ban van |
| Kompromittált patch verzió | Bekerülhet egy sima újra-build során, fájlmódosítás nélkül | Csak explicit lockfile-commit útján, ami látszik a review-ban |

Korábban egy Dokploy redeploy - anélkül, hogy bárki bármit módosított volna - behúzhatott volna
egy frissen kompromittált patch verziót. Mostantól a lockfile a belépési kapu.

**A teljes védelmi lánc:**

| Réteg | Állapot |
|---|---|
| A lockfile a belépési kapu (`npm ci`) | kész |
| Minimum kiadási életkor (30 nap) | kész, szabályként rögzítve |
| Lockfile diff: új csomagnevek keresése | kész, review-szokásként |
| Rendszeres advisory-ellenőrzés | hátravan |

**Hátravan:**
- **`npm audit` a CI-be**, külön ütemezett jobként (pl. heti futás), ne a build részeként -
  egy új advisory ne állítsa meg a fejlesztést olyankor sem, amikor nem érint minket
- **4 major verzióugrás**: TypeScript 5 -> 7, Vite 7 -> 8, svelte-spa-router 4 -> 5,
  `@sveltejs/vite-plugin-svelte` 6 -> 7. Egyik sem hordoz nyitott sebezhetőséget, mindegyik
  saját tesztelést igényel.
- **Backend NuGet frissítés**: 12 elavult csomag, sebezhetőség nélkül. A `Resend` 0.8 -> 0.16
  a legnagyobb ugrás, azt külön érdemes nézni.
- **Az `overrides` bejegyzések eltávolítása**, amint a vite magától behúzza a javított verziókat.
- **Frissítési ritmus**: negyedévente `npm audit`, és ami sebezhető, azt 30 napnál régebbi
  verzióra. Soron kívül csak akkor, ha egy advisory ténylegesen érinti a futó rendszert.

### SignalR újracsatlakozás: csoport-visszalépés és állapot-újraszinkronizálás

**A kiinduló probléma:**
Mi történjen azokkal az eseményekkel, amelyek a SignalR kapcsolat szakadása alatt keletkeznek?
A kód átolvasása közben viszont kiderült, hogy az ujracsatlakozási logika csak látszólag volt helyes, valóságban nem a megfelelő csoporthoz kapcsolódott (Egy teljesen másik csoporthoz ujracsatlakozáskor => Régi csoportból nem kap üzeneteket).

**Probléma:**
A SignalR csoport-tagság a `connectionId`-hoz kötődik
(`ProjectHub.JoinProject`: `Groups.AddToGroupAsync(Context.ConnectionId, $"project-{pid}")`).
Automatikus újracsatlakozáskor a SignalR új connectionId-t ad, és a régi csoport-tagság
megszűnik.

A kliensen viszont a `joinProject` kizárólag a `projectStore.subscribe` handlerből hívódott,
és ott is csak akkor, ha az aktív projekt ténylegesen változott. Az `onreconnected` mindössze
egy toastot írt ki.

Ebből az következett, hogy **minden újracsatlakozás után a kliens kimaradt a projekt
csoportjából, és onnantól egyetlen valós idejű eseményt sem kapott**, amíg a felhasználó át nem
váltott egy másik projektre és vissza. A "Kapcsolat helyreállt!" üzenet ilyenkor félrevezető
volt: a kapcsolat valóban helyreállt, de a feliratkozás nem.

Ez nem elméleti hiba volt: a keepalive elgépelés miatt a kliens 30 másodpercenként
újracsatlakozott, tehát a felület gyakorlatilag folyamatosan némán állt.

**Miért teljes újratöltés, és nem delta vagy replay:**
A teljes újratöltés első ránézésre pazarlónak tűnik, de rossz viszonyítási ponthoz mérve.
A projektváltás **ma is** ugyanezt a hat párhuzamos kérést futtatja, és a felhasználó ezt naponta
sokszor kiváltja. Egy újracsatlakozás - a keepalive javítás óta - ennél lényegesen ritkább.

A két takarékosabb alternatíva, áruk aránytalan:

- **Delta sync (`?since=`)**: `UpdatedAt` kellene minden entitásra **és** törlés-nyilvántartás
  (soft delete vagy tombstone tábla), mert a "mi változott X óta" lekérdezés nem tudja
  visszaadni azt, ami eltűnt. Migráció a legtöbb táblán, plusz entitásonkénti merge-logika.
- **Event log / replay**: új `ProjectEvent` tábla sorszámmal, a ~37 eseménytípus mind a ~40
  broadcast hívási helyének duplikálása, retention job, kliensoldali replay. Ezen felül két,
  örökre szinkronban tartandó kódút: amit broadcastolunk, és amit naplózunk.

Mindkettő önálló projekt. Ha valaha szükségessé válik, a replay a jobb irány lehet, és a sorszámhoz
újrahasznosítható a `CounterService` mintája (`ProjectCounter` + Serializable izoláció +
exponenciális backoff), de erre már nincs elegendő idő.

**Megoldás - signalRService.ts:**
- Két életciklus hook: `onReconnected(cb)` és `onClosed(cb)`. A `HubConnection`
  `onreconnected` / `onclose` eseménye ezeket hívja meg, ha van regisztrált callback,
  különben marad a korábbi toast.
- `isConnected()` getter a banner megjelenítéséhez.
- `intentionalDisconnect` flag: kijelentkezéskor és kézi újracsatlakozáskor a `stop()` is
  kiváltja az `onclose`-t, de ilyenkor nem szabad kapcsolatvesztést jelezni. Ez mellékesen
  megszüntette azt a régi apró hibát is, hogy kijelentkezéskor felvillant a
  "A kapcsolat megszakadt!" üzenet.

**Megoldás - AppLayout.svelte:**
- A `projectStore.subscribe`-ban lévő hat kérésből álló initial load kikerült egy
  `loadProjectData(projectId)` függvénybe. Viselkedésbeli változás nincs, csak egy helyre került,
  hogy a resync is ugyanazt futtathassa.
- Új `resyncAfterReconnectAsync()`: visszalépés a csoportba -> `loadProjects()` ->
  `loadProjectData()`. A `loadProjects()` azért kell, mert az initial load nem tartalmazza:
  ha a szakadás alatt törölték a projektet vagy kikerült belőle a felhasználó, csak ez deríti ki.
  Ilyenkor a resync `setActiveProject(null)`-lal old fel a helyzetet, hogy a felhasználó ne
  ragadjon egy nem létező projekten.
- `isResyncing` flag az átfedés ellen: kapcsolat-flapping esetén egy futó resync alatt érkező
  újabb `onreconnected` nem indít második teljes újratöltést.
- A "Kapcsolat helyreállt" üzenet a resync befejezése után jön ki, nem előtte.
- `establishRealtimeAsync(token)`: a `connect()` + `registerSignalREvents()` + hook-bekötés
  lépéssor egy helyen, így a kezdeti csatlakozás és a kézi újracsatlakozás nem térhet el egymástól.

**Végleges kapcsolatvesztés - kézi újracsatlakozás:**
Ha a négy automatikus próbálkozás is elfogy, a kapcsolat véglegesen zárul. A `notificationStore`
csak szöveget kezel, gombot nem, ezért a meglévő `totp-banner` / `email-banner` mintájára egy
`connection-banner` került be "Újracsatlakozás" gombbal. A gomb a teljes lépéssort újrafuttatja:
`disconnect()` -> `establishRealtimeAsync()` -> `resyncAfterReconnectAsync()`.

Ugyanez a banner jelenik meg akkor is, ha a **kezdeti** csatlakozás nem sikerül (pl. a backend
éppen nem elérhető) - korábban erre csak egy toast figyelmeztetett, újrapróbálkozási lehetőség
nélkül.

**Fontos részlet a handlerekről:**
A `connection.on(...)` handlerek a `HubConnection` példányon élnek. Automatikus
újracsatlakozásnál a példány megmarad, tehát nem kell újraregisztrálni őket. Kézi
újracsatlakozásnál viszont új példány épül, ezért ott a `registerSignalREvents()` is újra fut -
ezt kezeli az `establishRealtimeAsync`.

**Amit nem érintett:**
Backend nem változott, migráció nincs, új csomag nincs. A javítás két frontend fájlt érint.

**Hátravan:**
- A `registerSignalREvents()` / `unregisterSignalREvents()` eseménylistája ma kézzel duplikált
  (37-37 sor). Elgépelésre hajlamos, de független ettől a feladattól.

### Hibaüzenetek: a technikai szöveg kivezetése a felületről

**Probléma:**
A kapcsolatvesztés tesztelése közben derült ki, hogy elérhetetlen szerver esetén a felhasználó
a könyvtárak nyers technikai szövegét kapta:

- `Failed to complete negotiation with the server: TypeError: Failed to fetch`
  (a SignalR `start()` hibája, amikor a backend nem él)
- `Network Error` (az axios üzenete, amikor a kérés el sem jutott a szerverig)

Mindkettő az adott hívó `e.message` fallbackjén keresztül került a toastba. A hívók egységesen
az `e.response?.data ?? e.message ?? 'fallback'` mintát használják, tehát ha nincs válasz,
az axios belső szövege jelenik meg.

**Megoldás - client.ts:**
A response interceptorba került egy `friendlyMessageFor(error)`, amely egy helyen fordítja le
a technikai eseteket, így az összes hívó egyszerre javult:

- nincs válasz (a kérés el sem jutott a szerverig) -> "Nem sikerült elérni a szervert!..."
- `ECONNABORTED` / `ETIMEDOUT` -> "A szerver nem válaszolt időben..."
- 502 / 503 / 504 -> "A szerver éppen nem elérhető..."
- `ERR_CANCELED` -> nincs üzenet, a megszakított kérés nem hiba

Ezen felül: ha a válasz törzse HTML-lel kezdődik, akkor nem a mi API-nktól jött (jellemzően a
reverse proxy hibaoldala), ezért ez sem kerülhet nyersen a felületre.

A technikai részlet minden esetben megmarad a konzolban (`console.error`), csak a felhasználó
felé cserélődik.

**Megoldás - signalRService.ts:**
A `connect()` catch ága a könyvtár üzenete helyett saját szöveget ad, az eredeti kivétel pedig
a konzolba kerül. Ez a kézi újracsatlakozás gombnál a leggyakoribb eset: ha a szerver még nem
él, a felhasználó most már értelmezhető visszajelzést kap.

### Tesztlefedettség 1. etap: middleware, biztonsági segédosztályok, validátorok

**Probléma:**
A `backend/tests/ProjectManager.Tests` projektben 68 teszt volt 4 fájlban, és az utolsó
tesztcommit 257 committal ezelőtt született. Azóta 187 backend fájl változott: a teljes
biztonsági refaktor - az IDOR project-scoping, a tipizált kivételek, a jogosultsági réteg
fail-closed javítása - **nulla teszttel** ment ki.

Ennél rosszabb volt, hogy a meglévő fedettség egy része már nem azt mérte, amit állított:
a `CreateSprintDtoValidator` időközben `State` szabályt kapott, a `Name` felső határa pedig
120-ról 80-ra csökkent. A teszt 121 karakterrel próbálkozott, tehát zöld volt anélkül, hogy
a valódi határt megnézte volna, és a `State` szabályra egyáltalán nem volt teszt.

**Megoldás:**
Az etap szándékosan nem igényel infrastruktúrát: nincs benne Docker, adatbázis és hálózat,
így a CI-ban minden pusholásnál lefut. A készlet 68-ról **554 tesztre** nőtt, a futásidő ~0,2 mp.

- `GlobalExceptionHandlerMiddleware` - a hibaüzenet-szivárgás utolsó védvonala. Az `AppException`
  leszármazottak a saját státuszkódjukkal és üzenetükkel mennek ki, minden más 500-at és
  általános szöveget kap. Külön állítás arra, hogy az eredeti `ex.Message` és a stack trace
  **nem jelenik meg** a válasz törzsében. Lefedve a `Response.HasStarted` -> `Abort()` ág is,
  saját `IHttpResponseFeature`-rel (a `DefaultHttpContext` beépített feature-je mindig hamisat ad).
- `ProjectRoles` - a jogosultsági réteg alapja. `RankOf(null)` és ismeretlen szerepkör -1-et ad,
  az írásmód számít, és az ismeretlen rang a legalacsonyabb ismert szerepkör alatt marad.
  Ez zárja a `-1 >= -1` típusú lyukat. Plusz: az `Owner` nincs a kiosztható szerepkörök között.
- `Common/Exceptions` - a státuszkód-szerződés (400/403/404/409/429) rögzítése. Egy reflexiós
  teszt elbukik, ha új `AppException` leszármazott kerül be státuszkód-teszt nélkül.
- `EncryptionService` - AES-GCM oda-vissza, `enc:v1:` prefix, prefix nélküli (legacy) érték
  visszafejtése, 500 titkosítás egyike sem ismétlődik (nonce), hamisított nonce/ciphertext/tag
  és rossz kulcs elutasítása, hibás kulcshossz a konstruktorban.
- `SecureTokenGenerator` - URL-biztos ábécé 200 futáson át, dekódolt bájthossz, egyediség.
- Mind a **33 validátor**, határértékekkel (a korábbi 3 helyett). A `CreateSprintDtoValidator`
  elavult tesztjei javítva: 80/81 határeset, `MinimumLength(3)`, és a hiányzó `State` szabály.
- `ValidatorCoverageTests` - névkonvenció alapján ellenőrzi, hogy minden validátorhoz tartozik
  tesztosztály. Egy újonnan felvett validátor így nem maradhat észrevétlenül lefedetlen.

**Amit a tesztek írása kimért:**

A `MoveTaskDtoValidator.ColumnId` mezője `Guid?` típusú, és `NotEmpty()` szabály van rajta.
A FluentValidation a `default(TProperty)`-hoz hasonlít, ami `Guid?` esetén **null**, nem
`Guid.Empty` - a csupa nullás azonosító tehát átmegy a validáción. (A `ColumnOrderDto.Id` nem
nullozható `Guid`, ott ugyanez a szabály helyesen fog.) A gyakorlati következmény kicsi: az
ilyen kérés nem 400-zal, hanem a szolgáltatás 404-esével áll meg. A teszt a **tényleges**
viselkedést rögzíti, magyarázó megjegyzéssel - a javítás éles kódot érintene, ezért külön döntés.

**Csomaghigiénia:**
A `FluentValidation` eddig csak tranzitívan, az API projekten át érkezett, pedig a tesztek
közvetlenül használják - most explicit. A middleware-teszt `HttpContext`-et épít, ezért a
projekt `FrameworkReference`-ként deklarálja a `Microsoft.AspNetCore.App`-ot ahelyett, hogy a
web-projekten átfolyó hivatkozásra támaszkodna.

A `Microsoft.EntityFrameworkCore.Relational` "felesleges" hivatkozásnak indult, de a törlése
MSB3277 verzióütközést hozott elő, ezért indoklással a helyén maradt: az API projekt a
Relational 10.0.3-at az `EntityFrameworkCore.Design`-on át kapja, ami `PrivateAssets="all"`,
tehát a teszt-projektbe nem folyik át - ott a Npgsql 10.0.0-s Relationalja jönne, a
`ProjectManager.API.dll` viszont 10.0.3-ra hivatkozik.

### Tesztlefedettség 2. etap: PostgreSQL integrációs teszt-projekt

**Probléma:**
Az 1. etap 579 tesztje mind függőségmentes: tiszta logika, validátorok, middleware. A
szolgáltatások viselkedését - és ezen belül a projekt-scoping (IDOR) helyességét - viszont
csak valódi adatbázis ellen lehet megmérni.

Az EF Core InMemory provider **nem járható út**, és ez nem ízlés kérdése. Az `AppDbContext`
PostgreSQL-specifikus elemekre épül, amiket az InMemory vagy nem tud, vagy - és ez a rosszabb -
**némán elfogad**: az `xmin` konkurenciavezérlés `xid` rendszeroszlopra képződik, az
`AuthService` `ExecuteUpdateAsync`-et hív, a `CounterService` Serializable tranzakciót nyit és
`PostgresException` 40001-re épít, a séma pedig ~12 egyedi indexet tartalmaz, amiket az
InMemory nem tartat be. Egy hamis zöld teszt rosszabb, mint a teszt hiánya.

**Megoldás:**
Új `ProjectManager.IntegrationTests` projekt Testcontainers-szel: a tesztkód maga indít egy
valódi `postgres:17` konténert, lefuttatja rá a 38 migrációt, és a végén eldobja.

**Miért külön projekt és nem mappa a meglévőben:** így a "Docker nélkül fut" a másik assembly
**fordítási idejű tulajdonsága**, nem fegyelem kérdése. Egy közös projektnél a
kategória-szűrő is betöltené a Testcontainerst, és egy elgépelt szűrő Docker nélküli gépen
image-letöltésen állna meg.

Az `Infrastructure/` tartalma:

- **`PostgresFixture`** - a konténer **futásonként egyszer** indul (`ICollectionFixture`), nem
  tesztenként. A konténer belső portját a Testcontainers szabad hosztportra képezi le, ezért
  nem ütközik a fejlesztői PostgreSQL-lel. Szándékosan `MigrateAsync` és nem `EnsureCreated`:
  a szűrt egyedi index és az `xmin` leképzés pont az, amit valódi DDL ellen kell futtatni
- **`Respawn`** - `TRUNCATE ... CASCADE` minden teszt **ELŐTT**, nem utána. Így egy elszállt
  teszt állapota megvizsgálható marad, a következő teszt mégis tisztán indul. Ez
  ezredmásodperc, szemben a konténer-újraindítás másodperceivel
- **`RecordingHubContext`** - lásd lentebb
- `PostgresCollection`, `DatabaseTestBase`, `FakeCurrentUserService`, `ServiceFactory`, `TestData`

**Mock könyvtár nem kell.** Az eredeti terv NSubstitute-ot javasolt; a felhasználó jogos
észrevétele nyomán kimaradt. A `ServiceFactory` szándékosan **valódi** implementációt ad
mindenre, ami számít: `AppDbContext`, `LexorankService`, `CounterService` (ugyanazzal a
contexttel, mert Serializable tranzakciót nyit azon a kapcsolaton), és `ActivityService` -
utóbbi azért valódi, mert így az állítás nem az, hogy "meghívták", hanem hogy a sor **tényleg
bekerült** az `Activities` táblába.

Egyedül az `IHubContext` kap duplát, mert valódi implementációhoz futó SignalR szerver
kellene. A kézi `RecordingHubContext` listába gyűjti a hívásokat, tehát az állítás egy
hétköznapi LINQ kifejezés. Mellékhaszon: a SignalR `SendAsync` valójában **extension metódus**
az `IClientProxy`-n, amit mockolni nem is lehet - csak az alatta lévő `SendCoreAsync`-et.
Itt ez a különbség nem okoz meglepetést.

**Füstteszt, hat esettel:** a migrációk lefutottak és nincs függőben lévő; a felseedelt gráf
**másik contextből** is olvasható (a change tracker ne hazudhassa, hogy megvan a sor); a
`CreatedAt`/`UpdatedAt` bélyegzés működik; az `xmin` feltöltődik és **változik módosításkor**;
és a Respawn tényleg üres adatbázist hagy minden teszt előtt.

A hatodik `Skip`-elt: az `AppDbContext` **csak** az aszinkron `SaveChangesAsync`-et írja felül,
tehát szinkron mentésnél mind a 24 entitáson kimarad az időbélyegzés. Ez minden entitást
érintő viselkedésváltozás lenne, ezért nem javítjuk egy teszt-etapban - a `Skip` teszi
láthatóvá, hogy a döntés a felhasználóé maradjon.

**Kimenekülő út Docker nélkül:** a fixture először a `PMA_TEST_POSTGRES` környezeti változót
nézi. Ha be van állítva, azt a meglévő adatbázist használja. **Ide soha ne a fejlesztői
adatbázis kerüljön** - a Respawn minden táblát ürít.

**Egy sebezhetőség, ami menet közben előkerült:**
A Testcontainers tranzitívan behúzza az `SSH.NET 2025.1.0`-t, amiben **CVE-2026-48798**
(magas súlyosság) van: path traversal a `ScpClient.Download()`-ban, amit egy rosszindulatú SCP
szerver használhat ki rekurzív könyvtár-letöltéskor. Minket a gyakorlatban nem érint - a
Testcontainers csak távoli, SSH-n keresztüli Docker hosthoz használja, mi pedig helyi
daemonnal dolgozunk -, de a build figyelmeztetése valós.

Megoldás: explicit felülírás a javított `2026.0.0`-ra. Megjelenés 2026-08-09, tehát a
**30 napos szabálynak megfelel**. A build így 0 warninggal fordul.

**CI:** a `Test` lépés kettévált. Előbb a gyors, Docker nélküli kör fut - ha az bukik, a hiba a
kódban van, nem a környezetben. Utána egy külön `docker pull postgres:17` lépés, hogy az
image-letöltés ne a tesztek idejébe számítson, végül az integrációs kör.

### Tesztlefedettség 3. etap: projekt-hatókör (IDOR) és a jogosultsági réteg

**Probléma:**
A teljes biztonsági refaktor - az IDOR project-scoping, a tipizált kivételek, a jogosultsági
réteg fail-closed javítása - **nulla teszttel** ment ki, 257 committal az utolsó tesztcommit
után. Ha valaki egy refaktor közben kivesz egy `&& t.ProjectId == projectId` feltételt, ma
semmi nem szól: a kód fordul, a felület működik, és csendben elérhetővé válik idegen projekt
adata.

**Megoldás:**
29 teszt a mag 6 szolgáltatás **28 projekt-hatókörű metódusára**, plusz 21 teszt a
`ProjectRoleHandler`-re.

A minta mindenhol ugyanaz: az **A projekt azonosítójával** nyúlunk a **B projekt entitásához**.
A helyes válasz `NotFoundException` - nem `ForbiddenException`, mert a hívónak azt sem kell
megtudnia, hogy az entitás egyáltalán létezik.

Két részlet, ami nélkül a teszt önmagát csapná be:

- **Külön context a seedeléshez és a művelethez.** Közös context mellett a change trackerbe
  már betöltött entitások elfedhetnék a hiányzó szűrést. Külön contexttel a szolgáltatás friss
  állapotból indul - pont mint élesben, ahol minden kérés saját `DbContext`-et kap.
- **A kivétel önmagában nem elég.** Minden mutáló metódusnál FRISS contexttel ellenőrizzük,
  hogy a sor tényleg megvan még, illetve hogy a mező értéke nem változott. Egy szolgáltatás
  dobhatna kivételt AZUTÁN is, hogy már törölt vagy módosított valamit.

A címkéknél **két irányban** is mérünk: saját címke idegen taskra, és idegen címke saját
taskra - egy hiányos szűrés bármelyik oldalon elég a bajhoz. Az oszlopoknál hasonlóan: a board
a projekthez, az oszlop a boardhoz scope-ol, és mindkét lépcső külön tesztet kap.

**A jogosultsági réteg.** A `ProjectRoleHandler` szándékosan valódi adatbázissal fut, mert a
döntés egy `ProjectMembers` lekérdezésen múlik. A lefedett esetek: hiányzó és hibás formátumú
claim (`TryParse` nélkül ez `FormatException`, azaz 500 lenne a jogosultsági rétegből),
hiányzó és hibás route érték, nem tag, a teljes szerepkör-hierarchia 10 kombinációban, és a
kis/nagybetűs eltérés.

A legfontosabb a **fail-closed** hármas: ismeretlen szerepkör az adatbázisban, ismeretlen
követelmény, és - a lényeg - **mindkettő ismeretlen egyszerre**. Ez zárja a `-1 >= -1` lyukat:
a rangsor ismeretlen szerepkörre -1-et ad, tehát egy puszta `userRank >= requiredRank`
összehasonlítás két ismeretlen érték esetén IGAZ lenne, és átengedné a kérést.

**A tesztek valódi próbája.** Ideiglenesen kivettem a `&& t.ProjectId == projectId` feltételt
a `TaskService.DeleteTaskAsync`-ből, és a készlet **pontosan egy teszttel** bukott el - a
`DeleteTaskAsync_ForeignTask_ThrowsNotFound`-dal. Visszaállítás után a forrásfájl bájtazonos
maradt. Egy teszt, ami sosem bukott el, nem bizonyít semmit.

**Lefedettségi háló.** A `CrossProjectCoverageTests` reflexióval végigmegy a 6 interfészen, és
kigyűjti azokat a metódusokat, ahol a projekt-hatókör értelmezhető: az első paraméter a
`projectId`, és van legalább még egy **nem nullozható** `Guid`. A nullozható Guid paraméterek
(pl. a `GetTasksAsync` `boardId` szűrője) szándékosan kimaradnak - azok szűrők, nem kikeresett
entitások, idegen érték esetén üres eredményt adnak.

Egy újonnan hozzáadott metódus így nem maradhat teszt nélkül. A darabszám-állítás (28) és a
lefedettségi állítás **egymást is védi**: ha a metóduskeresés valaha üresen térne vissza, a
lefedettségi teszt vakon átmenne - de a darabszám bukna.

**Tudatosan kimarad:** a maradék 6 szolgáltatás 16 metódusa (Attachment, Integration, Team,
Git, GitWebhook, Statistics). A mátrix additív, ezek később olcsón bővíthetők - a git rész
pedig úgyis változik a következő munkában.

### Tesztlefedettség 4. etap: típusellenőrzés a CI-ban és a store handler tesztek

**Probléma:**
Két, egymástól független hiányosság a frontenden.

A `svelte-check` telepítve volt, de **nem futott sehol**: se npm script, se CI lépés. A
`ci.yml`-ben még egy komment is állt róla, hogy "ha később bekerül, ide jöhet". A `vite build`
nem típusellenőriz, csak fordít - egy típushiba így csak futásidőben derült volna ki.

A másik: a **23 SignalR store handler** (`taskStore` 13, `boardStore` 7, `sprintStore` 3)
teszteletlen volt. Ezeknél **nincs backend háló**: ha egy handler rossz sorra ír vagy nem
törli az elemet a listából, a szerver adata helyes marad, a felhasználó mégis hibás felületet
lát valós időben. Egy ilyen hibát csak az vesz észre, aki éppen nézi a képernyőt.

**Megoldás:**
`vitest`, `vitest.config.ts` és három scriptek (`check`, `test`, `test:watch`), plusz két új
CI lépés a frontend jobban. 52 teszt fedi le mind a 23 handlert.

**Külön `vitest.config.ts`**, nem a `vite.config.js` bővítése: így a `vite build` viselkedése
bizonyíthatóan érintetlen marad - a build konfigurációjához egyetlen sort sem nyúltunk. A
`mergeConfig` mégis garantálja, hogy a tesztek ugyanazt a plugin- és feloldási beállítást
lássák, tehát egy import nem viselkedhet másképp a két helyen.

**jsdom nem kell.** Ellenőrizve, hogy sem a három store, sem a `projectStore` (amit a
`taskStore` importál) nem nyúl `window`-hoz, `document`-hez vagy `localStorage`-hoz, az
`api/*` importjaik pedig kizárólag `import type` alakúak - amiket a fordító töröl, tehát az
axios sem kerül be a futtatásba. A `node` környezet elég.

**A tesztfájlok a vizsgált kód mellett élnek** (`lib/stores/taskStore.test.ts`). Ennek van egy
mellékhaszna: a `tsconfig` `src/**/*.ts` include-ja miatt a `npm run check` **őket is
típusellenőrzi** - a vizsgált fájlszám 3970-ről 4019-re nőtt. Egy elgépelt payload mező így
nem a teszt futásakor derül ki, hanem fordításkor.

**Amit a tesztek rögzítenek**, a triviális eseteken túl:

- **Idempotencia.** Ugyanaz az esemény kétszer is megérkezhet (újracsatlakozás, két replika),
  ezért a felelős- és címke-hozzáadás nem duplikálhat. A SignalR reconnect munka után ez nem
  elméleti kérdés
- **A megnyitott task külön hivatkozáson ül.** Az `activeTask` nem ugyanaz az objektum, mint a
  listabeli - ha nem frissül, a részletnézetben a régi felelősök maradnának, miközben a
  kártyán már az újak látszanak
- **A board törlése az oszlopait is viszi**, és nullázza az aktív hivatkozást
- **Az oszlop-átrendezés nem csak frissít, hanem rendez is** - enélkül a régi sorrend maradna
  a képernyőn az új pozíciók ellenére
- **A származtatott aktív sprint** a `state` mezőből következik, nem külön eseményből
- Két szándékos viselkedés szerződésként rögzítve: a `handleTaskMoved` null `columnId` esetén
  **megtartja** a korábbi oszlopot, a `handleAttachmentUploaded` pedig `taskId` nélkül némán
  kilép (projekt szintű feltöltés)

**A tesztek valódi próbája.** Kivettem a `handleBoardDeleted`-ből az oszlop-szűrést, és
**pontosan egy teszt** bukott el - a helyes. Visszaállítás után a fájl bájtazonos.

**Kivétel a 30 napos szabály alól - a felhasználó döntése:**
A terv a `vitest 4.1.10`-et jelölte ki (66 napos). Telepítés után az `npm audit` kimutatta a
**CVE-2026-84373**-at: path traversal az `@vitest/mocker` redirect mock funkciójában, ami a
4.1.10-zel bezárólag minden verziót érint. A javítás a **4.1.11**, ami viszont csak **23
napos** - hét nappal a szabály alatt.

A kitettség gyakorlatilag nulla lett volna: a sebezhetőség dev-szerver működésű, a támadónak
el kell érnie a dev szerver WebSocketjét (alapértelmezésben csak localhost), mi pedig egyszeri
`vitest run`-t futtatunk, browser mode és `vi.mock()` nélkül.

A felhasználó ennek ellenére a **frissítést** választotta: egy álló `npm audit`
figyelmeztetés rosszabb, mint egy dokumentált, hét napos kivétel. Az `npm audit` most
**0 sebezhetőséget** jelent. A verzió caret nélkül, pontosan rögzítve - a `^4.1.11` mellett egy
`npm i` felcsúszhatna egy frissebb kiadásra, és csendben megsértené a szabályt.

### Jogi megfelelés 1. etap: adatkezelési tájékoztató és felhasználási feltételek

**Probléma:**
Egy külső szempár szóvá tette, hogy hiányoznak a felhasználási feltételek. A felderítés ennél
többet talált: a jogilag **kötelező** dokumentum nem az ÁSZF, hanem az **adatkezelési
tájékoztató** (GDPR 13. cikk) - és egyik sem volt meg, a `frontend/src`-ben nem volt semmilyen
jogi oldal. Az ÁSZF a szolgáltatót védi (szerződéses), a tájékoztató hiánya viszont önmagában
jogsértés egy nyilvánosan elérhető, regisztrációt kínáló szolgáltatásnál.

**Megoldás:**
Két új, bejelentkezés nélkül elérhető oldal (`/privacy`, `/terms`), egy közös
`LegalDocument.svelte` elrendezésre építve. A közös komponens adja a fejlécet, a
verzió-kijelzést és a dokumentumok tipográfiáját; a tartalom sloton át érkezik, ezért a
tipográfiai szabályok `:global()` alakúak, a `.legal-content` osztályra szűkítve.

A verziót és a hatálybalépés napját egyetlen hely tárolja (`lib/legal.ts`), mert a következő
etap backend `TermsVersion` táblája ugyanerre az értékre hivatkozik. Ha a két hely elcsúszik,
a felhasználók elfogadása egy olyan szövegre mutatna, amit már senki nem lát.

A tartalom nem sablonból készült, hanem a kód tényleges adatköreiből:

- **Adatkörök táblázata** jogalapokkal: fiókadat, munkamenet-adatok és projekttartalom
  szerződés teljesítése (6(1)b); tevékenységnapló, git integráció és technikai naplózás
  jogos érdek (6(1)f).
- **IP cím**: a felderítés kimutatta, hogy az `AuthService` a kérésszám-korlátozáshoz és a
  figyelmeztető naplóbejegyzésekhez ténylegesen kezel IP címet - ez bekerült a tájékoztatóba.
- **Git integráció külön fejezetben**, a GDPR 14. cikke alapján. A commit szerzők nem
  felhasználók, ezért a jogalap nem hozzájárulás, hanem jogos érdek: a szerzőség feltüntetése
  a verziókövetés rendeltetése, az adat a szerző saját közreműködése folytán már a
  repositoryban van. Az egyedi értesítés aránytalan erőfeszítés (14. cikk (5) b), ezért a
  nyilvános tájékoztató szolgál értesítésként.
- **Adatfeldolgozók**: csak a valóban külső szolgáltatók szerepelnek. A `docker-compose.prod.yml`
  alapján a **MinIO és a Seq saját üzemeltetésű** ugyanazon a gépen, tehát nem adatfeldolgozók -
  marad a német tárhelyszolgáltató, a Resend (Írország) és a Backblaze B2 (EU). Mindegyik EGT-n
  belül, tehát harmadik országbeli adattovábbítás nincs.
- **Sütik**: kimondottan rögzítve, hogy nincs analitikai vagy követő süti, ezért nem kérünk
  süti-hozzájárulást. Csak a `HttpOnly` refresh token süti és a funkcionális `localStorage`
  (téma, bezárt sávok, függőben lévő meghívó) van. Ezt jobb kimondani, mint később megvédeni.
- **Adatbiztonság** (32. cikk): bcrypt, AES-GCM, TOTP, rate limiting, HTTPS, a hibaüzenetekből
  kivezetett technikai részletek, projektszintű jogosultságkezelés. Ez már mind megvolt, csak
  le kellett írni.

Az ÁSZF rövid, mert a szolgáltatás ingyenes: nincs elállási jog, panaszkezelési rend vagy
díjvisszatérítés. Kimondja, hogy a szolgáltatás **szakdolgozati, oktatási célból** készült és
"ahogy van" állapotban, garancia nélkül érhető el - ez jelentősen erősíti a
felelősségkorlátozást. A felhasználó tartalma a felhasználóé; a szolgáltató csak a működéshez
szükséges technikai engedélyt kapja. Külön pont rögzíti, hogy a mentés az üzemeltetést
szolgálja, nem a felhasználó adatmentését helyettesíti.

**Kitöltendő helyek:** az adatkezelő neve, címe, kapcsolattartási e-mail címe és a
tárhelyszolgáltató neve helyőrzőként szerepel, feltűnő sárga kiemeléssel (`.todo` osztály),
hogy éles indulás előtt ne maradjon bent.

**Egy CSS hiba javítva közben:** a `LegalDocument` eredetileg `width: 100vw`-t kapott a
meglévő `.auth-container` mintájára. Az auth oldalak nem görgethetők, ezek viszont igen - a
`100vw` a függőleges görgetősávot is beleszámítja, amitől fölösleges vízszintes csúszka jelent
volna meg. `width: 100%`-ra cserélve.

### Jogi megfelelés 2. etap: a feltételek elfogadásának rögzítése

**Probléma:**
A dokumentumok elkészültek, de senki nem fogadta el őket. A GDPR 7. cikk (1) bekezdése
elszámoltathatóságot ír elő: **bizonyítani** kell tudni, hogy a felhasználó elfogadta a
feltételeket. Ez a tény **visszamenőleg nem állítható elő** - a korábban regisztráltakról soha
nem lesz bizonyíték, ezért volt ez a legsürgősebb etap.

Fontos fogalmi elhatárolás: az ÁSZF elfogadása **nem GDPR-hozzájárulás**, hanem szerződéskötés
(6. cikk (1) b), a tájékoztató pedig tájékoztatás, nem consent. Amit rögzítünk, az ez:
*"a felhasználó T időpontban elfogadta az X verziót."*

**Megoldás - séma:**
Két új entitás. A `TermsVersion` egy közzétett dokumentumváltozat (`Version`, `EffectiveFrom`),
a `UserTermsAcceptance` pedig egy konkrét elfogadás (`UserId`, `TermsVersionId`, `AcceptedAt`).

Külön tábla és nem két oszlop a `User`-en, mert egy felhasználó idővel több verziót is
elfogadhat, és az elszámoltathatósághoz a **történetre** van szükség, nem csak az utolsó
állapotra. Így a későbbi újraelfogadtató folyamat séma-változtatás nélkül ráépül.

Két döntés, ami eltér az eredeti tervtől:

- **Nincs `DocumentType` oszlop.** A tájékoztató és az ÁSZF közös verziót kap, mert a felületen
  egyetlen jelölőnégyzet vonatkozik mindkettőre - a külön verziózás olyan függetlenséget
  sugallna, ami a felhasználói élményben nem létezik.
- **Nincs "aktív" jelző.** A hatályos verzió mindig a legkésőbbi olyan sor, amelynek az
  `EffectiveFrom` értéke már elmúlt. Egy flag elavulhatna; így az invariáns nem romolhat el, és
  egy jövőbeli verzió előre felvehető.

A `TermsVersion` törlését a `UserTermsAcceptance` felől `Restrict` tiltja: az elfogadás
értelmetlen lenne a hivatkozott szöveg nélkül.

**Megoldás - a kliens visszaküldi a verziót:**
A `RegisterDto` nem csak egy `AcceptedTerms` boolt kapott, hanem az `AcceptedTermsVersion`
mezőt is: a felület visszaküldi azt a verziót, amit **ténylegesen megjelenített**. A szerver
csak akkor fogadja el, ha az a hatályos - különben "töltsd újra az oldalt" üzenettel utasítja
el. Enélkül egy régóta nyitva hagyott, gyorsítótárazott felület olyan szövegre hivatkozó
elfogadást rögzíthetne, amit a felhasználó nem is látott, és pont az a bizonyíték romlana el,
amiért az egész funkció készült.

**Megoldás - egy tranzakció:**
Az elfogadás a `User` navigációs gyűjteményén át kerül felvételre, tehát egyetlen
`SaveChangesAsync` hívásban, egy tranzakcióban keletkezik a felhasználóval. Elfogadás nélküli
fiók még részleges hiba esetén sem jöhet létre.

**Megoldás - seed:**
A `SeedTermsVersionAsync` a `MigrateWebhookSecretsAsync` mintájára indításkor fut, és felveszi
a kódban rögzített hatályos verziót, ha még nincs. Szándékosan nem migrációs `InsertData`: a
verzió a kódhoz tartozik, így egy visszaállított vagy kézzel ürített adatbázisban is helyreáll.
Több replika párhuzamos indulását a `Version` egyedi indexe rendezi - a vesztes ág nem hiba.

Ha nincs hatályos verzió az adatbázisban, a regisztráció **elutasít**, nem pedig elfogadás
nélküli fiókot hoz létre.

**Verzió két helyen:**
A `LegalDocuments.CurrentVersion` (backend) és a `LEGAL_VERSION` (`frontend/src/lib/legal.ts`)
értékének meg kell egyeznie. Mindkét helyen kereszthivatkozó megjegyzés áll; a kliens által
visszaküldött verzió ellenőrzése pedig azonnal kibuktatja, ha elcsúsznak.

**Felület:**
A regisztrációs űrlapon **alapból kipipálatlan** jelölőnégyzet, két linkkel a dokumentumokra
(új fülre nyílnak, hogy a kitöltött űrlap ne vesszen el). A gomb letiltva pipa nélkül - de ez
kényelmi jelzés, nem védelem: a kikényszerítés a szerveren történik, mert az API közvetlenül
is hívható.

**Tesztek:** a `RegisterDtoValidatorTests` hat új esettel bővült, köztük a hiányzó mező
(a bool alapértéke `false`) elutasításával. A készlet 554-ről 560 tesztre nőtt.

### Jogi megfelelés 3. etap: a git integráció harmadik felekre vonatkozó adatkezelése

**Probléma:**
Két, egymáshoz tartozó hiány. Egyrészt a `CommitCard.svelte` kiírta a commit szerzőjének
e-mail címét, pedig semmi nem épült rá - harmadik személy személyes adata jelent meg a
felületen cél nélkül, ami az adattakarékosság elvébe (GDPR 5. cikk (1) c) ütközik. Másrészt a
repository csatlakoztatásakor semmi nem jelezte, hogy a rendszer ettől kezdve eltárolja a
beérkező commitok szerzőinek nevét és e-mail címét.

A két tétel eredetileg külön etap volt, de ugyanannak a történetnek a két fele - mit teszünk a
commit szerzők adataival, és milyen nyilatkozat mellett gyűjtjük őket egyáltalán -, ezért
összevonva készült el.

**Megoldás - a szerző e-mail címének kivezetése a felületről:**
Az **adatbázis-oszlop marad**: a cél a commit-task attribúció, és az e-mail a git világában a
szerző kanonikus azonosítója, amivel a tervezett felhasználó-összekapcsolás elvégezhető. Amíg
az a funkció nincs kész, a böngészőbe kiküldeni fölösleges. A célt a `CommitLink.AuthorEmail`
XML-kommentje rögzíti, hogy a döntés a kód mellett maradjon.

A felderítés egy pontatlanságot javított a terven: **nem egy, hanem három** helyen képződik le
a DTO-ra - `GitService.cs`, `TaskService.cs` és `SprintService.cs`. Csak az elsőt javítva a
task- és sprint-részletek válaszaiban bent maradt volna.

A SignalR események **nem voltak érintettek**: a `PrLinked` és az `ActivityCreated` payload
csak `authorName`-et hordoz. Ez ellenőrzött tény, nem feltételezés.

**Megoldás - jogosultsági nyilatkozat:**
A `CreateIntegrationModal` űrlapjára alapból kipipálatlan jelölőnégyzet került, amely kimondja,
hogy a felvevő jogosult a csatlakoztatásra, és tudomásul veszi a szerzői adatok tárolását.
A `CreateIntegrationDto.AuthorityConfirmed` mezőt a validátor `.Equal(true)` szabálya
kényszeríti ki - a gomb letiltása csak kényelmi jelzés, mert az API közvetlenül is hívható.

Az `Integration.AuthorityConfirmedAt` a nyilatkozat **időpontját** tárolja, nem egy elhajított
boolt. Nullozható, mert a mező bevezetése előtt felvett integrációkra visszamenőleg nem
állítható elő nyilatkozat.

**Ez nem hozzájárulás.** A repository kezelője nem nyilatkozhat a commit szerzők nevében - a
jogalap változatlanul a jogos érdek (6. cikk (1) f): a szerzőség feltüntetése a verziókövetés
rendeltetése, és az adat a szerző saját közreműködése folytán már a repositoryban van. A
jelölőnégyzet szavatosság és átláthatóság. Egy "hozzájárulás" címke rosszabb lenne a
hiányánál, mert olyan jogalapot állítana, amit az érintett nem tud visszavonni.

Az adatkezelési tájékoztató 3. pontja már erre a szövegre épült, és arra is, hogy integrációt
csak tulajdonos vagy adminisztrátor vehet fel: ezt az `IntegrationController`
`PolicyNames.ProjectAdmin` házirendje ténylegesen kikényszeríti, tehát a tájékoztató állítása
ellenőrzötten pontos.

**Tesztek:** a `CreateIntegrationDtoValidatorTests` négy új esettel bővült. A készlet 560-ról
564 tesztre nőtt. A meglévő esetek nem törtek el, mert tulajdonságra szűkített állításokat
használnak.

### Jogi megfelelés 4. etap: lejárt tokenek és elévült naplósorok takarítása

**Probléma:**
A `CleanupOptions` egyetlen dolgot takarított: az árva (meg nem erősített) feltöltéseket. Minden
más örökre bent maradt - a lejárt és visszavont frissítő tokenek, a felhasznált
jelszó-visszaállító tokenek, és a megerősített feltöltés-naplósorok. Az első kettő **titok**
(a `Token` mező önmagában hitelesítő adat), a harmadik pedig fájlneveket köt felhasználókhoz.

A GDPR nem ad konkrét határidőt, de a korlátlan megőrzés nem védhető álláspont - és az 1. etapban
közzétett adatkezelési tájékoztató konkrét megőrzési időket **vállal**. Enélkül olyat állítanánk,
ami nem igaz.

**Megoldás:**
Új `TokenCleanupJob` az `OrphanCleanupJob` mintájára: `PeriodicTimer`, induláskori azonnali
futás (a `PeriodicTimer` az első tickig végigvárná a teljes intervallumot), ciklusonkénti
scope, és `RunCleanupSafelyAsync` try/catch. Ez utóbbi azért kell, mert a
`BackgroundServiceExceptionBehavior` alapértelmezése `StopHost`: egy átmeneti PostgreSQL-hiba
különben a teljes API-replikát leállítaná.

| Adat | Szabály | Miért |
|---|---|---|
| `RefreshToken` | lejárat után 30 nappal, a visszavontak is | Visszaélés-vizsgálathoz még hasznos; a visszavonás ténye is adat, amíg a token elvileg élhetne |
| `PasswordResetToken` | felhasznált vagy lejárt → haladék nélkül | Nincs másodlagos értéke, a `Token` viszont titok |
| `PresignedUrlLog` (megerősített) | 90 nap | A meg nem erősítetteket az `OrphanCleanupJob` viszi a MinIO-fájllal együtt |

A törlések `ExecuteDeleteAsync`-kel, halmazműveletként futnak: nincs értelme betölteni a
sorokat, hogy aztán egyesével töröljük. A megerősített naplósorok törlése biztonságos -
ellenőrizve, hogy az `Attachment` nem hivatkozik rájuk idegen kulccsal, és a
`ConfirmUploadAsync` után egyetlen kód sem olvas megerősített naplósort.

Négy új környezeti változó, mind alapértékkel (a meglévő `ORPHAN_CLEANUP_INTERVAL_HOURS`
mintájára ezek sincsenek a `.env.example`-ben): `TOKEN_CLEANUP_INTERVAL_HOURS` (6),
`REFRESH_TOKEN_RETENTION_DAYS` (30), `CONFIRMED_UPLOAD_LOG_RETENTION_DAYS` (90).

**Eltérés a tervtől - az e-mail megerősítő token:**
A terv negyedik sora az lett volna, hogy a `User.EmailVerificationToken` lejárt vagy már
megerősített fióknál nullázódjon. Ez **így nem valósítható meg**, két okból:

- a `VerifyEmailAsync` (`AuthService.cs:598`) **már ma nullázza** a tokent a megerősítéskor,
  tehát megerősített fióknál nincs mit takarítani;
- a mezőnek **nincs lejárata** - a `User`-en egyetlen sztring, semmi több. A "lejárt" eset
  tehát nem eldönthető.

A megmaradó valós eset egy soha meg nem erősített fiók, amelynél a token örökre él. Ez egy
álló hitelesítő adat, de a nullázása **némán elrontaná** a felhasználó kiküldött
megerősítő linkjét, anélkül hogy bármi jelezné neki. A helyes megoldás egy lejárati mező és
egy "kérek új linket" folyamat - az viszont funkció, nem takarítás, ezért külön döntés.

### Jogi megfelelés 5. etap: fióktörlés anonimizálással

**Probléma:**
A GDPR 17. cikke szerinti törlési jogot nem lehetett gyakorolni: a `DeleteAccount` keresés
nulla találatot adott, egy törlési kérést csak kézi SQL-lel lehetett volna teljesíteni, 30 napos
határidővel. Az 1. etapban közzétett tájékoztató ráadásul **konkrétan leírja**, mi történik
törléskor - enélkül olyat állítottunk volna, ami nem működik.

**Megoldás - anonimizálás, nem sortörlés:**
A `UserId` sok táblában idegen kulcs, és más felhasználók projekt-előzményeit nem írhatjuk át:
azok a projekt többi tagjának munkájához is hozzátartoznak. A GDPR (26) preambulumbekezdése
szerint az anonim adat kikerül a rendelet hatálya alól, feltéve hogy az anonimizálás
**visszafordíthatatlan**.

| Mező | Új érték |
|---|---|
| `Email` | `deleted-{Id}@invalid.local` - az `.invalid` fenntartott TLD (RFC 2606), sosem kézbesíthető; az `Id` őrzi az egyedi indexet, hogy a második törlés se ütközzön |
| `DisplayName` | `<Törölt felhasználó>` |
| `PasswordHash` | friss véletlen BCrypt hash |
| `TotpSecret`, `EmailVerificationToken` | `null` |
| `IsTotpEnabled`, `IsEmailVerified`, `IsActive` | `false` |
| új `DeletedAt` | időbélyeg |

A szögletes zárójel a névben szándékos: a `DisplayName` validátor tiltja a `<` és `>`
karaktereket (XSS elleni mélységi védelem), ezért ezt a nevet **élő felhasználó nem tudja
felvenni** - senki nem adhatja ki magát törölt fióknak. Ellenőrizve, hogy a projektben
**nincs `{@html}` használat**, tehát a név mindenhol escape-elve jelenik meg.

**Valódi törlés:** a `RefreshToken` és a `PasswordResetToken` sorok - ezeknek nincs értelmük
anonim fiók mellett. A `UserTermsAcceptance` viszont **marad**: az elfogadás jogi tény, és
anonimizált felhasználóra mutatva már nem személyes adat.

**Megoldás - a tulajdonolt projektek:**
Nincs tulajdonos-átadás, és minden projektnek pontosan egy Ownere van (a szerep csak
létrehozáskor kerül kiosztásra, a `ProjectRoles.ValidRoles` nem tartalmazza). Ha a felhasználó
bármelyik projekt tulajdonosa, a törlés gazdátlan projekteket hagyna maga után, amikhez a többi
tag hozzáférése bizonytalanná válna. Ezért `409 Conflict`, az érintett projektek nevével -
a felhasználónak előbb a meglévő projekt-törléssel kell rendeznie őket (az a MinIO-fájlokat is
elviszi). Ez egyben egy hasznos gondolkodási szünet.

**Megoldás - az activity-leírások:**
Ez a kellemetlen rész. A `DisplayName` 40 helyen, 10 szolgáltatásban be van égetve a
`Description` szabad szövegébe. Az `ActorName` rendben van, mert join-nal képződik és magától
követi az anonimizálást - **csak a `Description` a probléma**.

Az `ActorId` szerinti szűkítés **nem elég**: a név olyan sorokban is szerepel, ahol a
felhasználó nem a cselekvő, hanem az elszenvedő ("X eltávolította Y-t a projektből"). Ezért a
hatókör azok a projektek, ahol a felhasználó tag volt, és a csere `ExecuteUpdateAsync`-kel,
egyetlen `UPDATE`-ben fut.

**Vállalt korlát:** ez szubsztring-csere, tehát egy rövid név más szöveg belsejébe is
beleeshet. A `DisplayName` legalább 3 karakter, és a minta `{név} ige` alakú, ezért a
gyakorlatban működik - a végleges megoldás a leírások sablonosítása lenne, ami külön feladat.

**Megoldás - hitelesítés és tranzakció:**
A végpont a jelenlegi jelszót kéri, és ha a fiókon él a második faktor, a TOTP kódot is - egy
ellopott access token önmagában ne tudjon fiókot törölni. Ez a `totp/disable` mintáját követi.
Az anonimizálás, a token-törlés és az activity-csere **egy tranzakcióban** fut: félbeszakadva
nem maradhat félig anonimizált fiók.

A művelet strukturált `UserErasure` naplóbejegyzést ír. Ez a 6. etap visszaállítási eljárásának
alapja: egy régebbi mentésből visszatérne a törölt felhasználó adata, ezért visszatöltés után
az itt rögzített törléseket újra kell alkalmazni - és ezért kell a napló megőrzési idejének
meghaladnia a mentésekét.

**Eltérés a tervtől - `POST` és nem `DELETE`:**
A terv `DELETE /api/auth/me`-t írt, de a végpont `POST /api/auth/me/delete` lett. Két ok: a
kódbázis már így oldja meg az ismételt hitelesítést igénylő műveleteket (`totp/disable`,
`changepassword`), és a `DELETE` metódus törzsét egyes köztes rétegek eldobják - ami itt némán
elrontaná a jelszó-ellenőrzést.

**Felület:** külön nézet a felhasználói beállításokban, piros figyelmeztető dobozzal, ami
kimondja, hogy a művelet végleges. A megerősítéshez a jelszó és a TOTP kód mellett be kell
gépelni a **TÖRLÉS** szót: a jelszó begyakorlott mozdulat lehet, egy kiírandó szó nem. Siker
után a meglévő `sessionInvalidated` eseményen keresztül zárul a munkamenet.

**Tesztek:** új `DeleteAccountDtoValidatorTests`, és a `ValidatorCoverageTests` várt
validátorszáma 33-ról 34-re nőtt - a lefedettségi háló pontosan úgy működött, ahogy kellett:
az új validátor teszt nélkül elbuktatta volna a készletet. Összesen 576 teszt.

**Utólag kiderült korlát:** a szubsztring-csere csak az UTOLSÓ nevet ismeri, a `DisplayName`
viszont bármikor módosítható. Aki átnevezte magát, annál a korábbi néven keletkezett sorok
érintetlenek maradnak.

### Jogi megfelelés 6. etap: mentés, visszaállítás és incidenskezelés

**Probléma:**
Az adatkezelési tájékoztató konkrét üzemeltetési ígéreteket tesz - 7 napos mentési megőrzés,
titkosított mentések, a törlés érvényesülése a mentésekben -, de ezeknek sem eljárása, sem
dokumentációja nem volt. Ráadásul a fióktörlés anonimizálás: ha egy KORÁBBI mentésből
állítunk vissza, a törölt felhasználó adata **visszatér**, mert a mentés még a törlés előtti
állapotot őrzi. Erre nem volt semmilyen ellenintézkedés.

**Megoldás:**
Új `OPERATIONS.md` a repó gyökerében, a `TESTING.md` mintájára. Nem fejlesztői dokumentáció:
akkor kell elővenni, amikor visszaállítás, incidens vagy törlési kérés történik.

Tartalma négy fejezet: a mentési politika és indoklása; a visszaállítási eljárás a törlések
újraalkalmazásával; az adatvédelmi incidens 72 órás menete; és egy éles indulás előtti
ellenőrzőlista.

**A dokumentum lényege a visszaállítási ellenőrzőlista.** Az 5. etap `UserErasure`
naplóbejegyzése erre való: visszatöltés után a Seq-ből lekérdezhető, kiket töröltek a mentés
időbélyege óta, és az anonimizálást újra kell alkalmazni rájuk. Enélkül egy visszaállítás
**némán feltámasztana** egy törölt fiókot.

Ebből következik egy kritikus csatolás, amit külön kiemel a dokumentum: **a Seq megőrzési
idejének meg kell haladnia a mentésekét**. Ha a napló hamarabb évül el, elveszítjük a
nyilvántartást arról, kit kell újra anonimizálni. A `docker-compose.prod.yml` ma nem
konfigurál Seq-retenciót, tehát az alapértelmezés él - ezt ellenőrizni és rögzíteni kell.

Tisztázás, ami a tervezés során is egy félreértés volt: **nem igaz**, hogy a mentés nem
tartalmazhat személyes adatot. A 32. cikk (1) c) kifejezetten elvárja a helyreállíthatóságot.
A valódi kérdés a törlés és a mentés viszonya - és mivel a 7 napos rotáció jóval a 30 napos
teljesítési határidőn belül van, a törölt adat magától eltűnik a mentésekből is. Az
archívumokat nem kell sebészileg átírni.

**A titkosítás pontosítása - és egy javított állítás a tájékoztatóban:**
A tervezéskor abból indultam ki, hogy a mentés a feltöltés ELŐTT titkosítódik, és ennek
megfelelően került a tájékoztatóba, hogy "a tárhelyszolgáltató nem fér hozzá" a tartalomhoz.
A tényleges beállítás utólag tisztázódott: a `PMA-Backups` bucketen a Backblaze webes
felületén bekapcsolt titkosítás **SSE-B2**, ahol a kulcsokat **a Backblaze kezeli**. Az SSE-C
(saját kulcs) bucket-szinten nem is állítható be, csak fájlonként feltöltéskor - amit a
Dokploy beépített backup funkciója nem tesz meg.

Ez a GDPR 32. cikk "titkosítás nyugalmi állapotban" elvárására **elegendő**, tehát a beállítás
jó. De a "nem fér hozzá" állítás **valótlan volt**, ezért a tájékoztató szövege javítva:
a mentés "titkosítva tárolódik, a tárhelyszolgáltató által kezelt kulcsokkal". A maradék
kockázatot (amerikai anyavállalat) a szolgáltatóval kötött adatfeldolgozói szerződés rendezi,
ami felkerült az indulási ellenőrzőlistára.

Tanulság a szakdolgozathoz: egy jogi dokumentumba került technikai állítást **ellenőrizni kell
a tényleges konfiguráción**, nem a tervezéskori feltételezésen. Itt a feltételezés és a
valóság között pont az a különbség volt, ami a mondat igazságtartalmát eldöntötte.

**Az indulási ellenőrzőlista** azért került bele, mert a jogi dokumentumok olyan állításokat
tartalmaznak, amelyeknek az indulás pillanatában igaznak kell lenniük. A lista ezeket egy
helyre gyűjti a kitöltendő helyőrzőkkel együtt - köztük az **activity-leírások
sablonosítását** (7. etap) és a **Backblaze DPA** elfogadását.

**Amit nem tudtunk kitölteni:** a mentés nem a repóból fut, hanem a Dokploy beépített backup
funkciója végzi. A pontos ütemezés és a rotáció beállításának helye helyőrzőként szerepel -
ezeket az üzemeltetőnek kell rögzítenie, hogy egy visszaállítás ne találgatásból álljon.

### Jogi megfelelés 7. etap: az activity-leírások sablonosítása

**Probléma:**
Az 5. etap (fióktörlés) után derült ki, hogy a `DisplayName` **bármikor átírható**, az
activity-leírások viszont az akkori nevet fagyasztották be. Ebből két baj következett:

1. **A törlés hiányos volt.** A szubsztring-csere csak az utolsó nevet ismeri, tehát aki
   korábban átnevezte magát, annál a régi néven keletkezett sorok érintetlenek maradtak -
   miközben a tájékoztató 5. pontja teljes cserét ígér.
2. **Egy ma is látható hiba.** Az `ActivityFeed.svelte` a join-ból jövő AKTUÁLIS `actorName`-et
   kereste a befagyasztott szövegben, hogy kiemelje:
   `const index = actorName ? description.indexOf(actorName) : -1;`
   Átnevezés után ez `-1`, tehát a kiemelés némán megszűnt, és a feed a **régi nevet** mutatta a
   szövegben, miközben ugyanannak a sornak a fejléce már az újat.

A második pont a lényeg: ez **nem csak megfelelési kérdés volt**, hanem egy hétköznapi
felhasználói hiba. Ez döntötte el, hogy javítjuk, nem pedig elfogadjuk.

**Megoldás:**
A `Description` mostantól **sablont** tárol, a személyneveket a `{actor}` és `{target}`
jelölők képviselik, amiket az `ActivityService` olvasáskor cserél ki a hivatkozott
felhasználók aktuális nevére - pontosan úgy, ahogy az `ActorName` már korábban is működött.

- Új `Activity.TargetUserId` (nullable) + `TargetUser` navigáció, migrációval. `Restrict`
  törléssel: a célszemély sora nem viheti magával a projekt előzményeit
- 39 hívási hely mechanikusan átírva 10 szolgáltatásban, 5 pedig kézzel: négy kapott
  `{target}` jelölőt és `targetUserId` paramétert (tag eltávolítása, szerepkör módosítása,
  task hozzárendelés és leszedés), egy pedig - a "csatlakozott a projekthez" - `{actor}`-t,
  mert ott a csatlakozó maga a cselekvő
- Az `IActivityService` szerződése kimondja: **ne interpolálj DisplayName-t a leírásba**

**Csak a személynevek kaptak jelölőt.** A board- és tasknevek beégetve maradnak: azok nem
személyes adatok, és egy naplóban helyes rögzíteni, minek hívták a dolgot az esemény idején.

**Az örökölt sorok:** a sablonok bevezetése előtt keletkezett sorok kész szöveget
tartalmaznak. Azokban nincs mit cserélni, ezért változatlanul jelennek meg - a `Replace`
egyszerűen nem talál jelölőt. Az 5. etap szubsztring-cseréje **megmarad** rájuk biztonsági
hálóként, a metódus dokumentációja pedig már ennek megfelelően fogalmaz.

**Amit ez megold:**

| | Előtte | Utána |
|---|---|---|
| Átnevezés után a feed | a régi nevet mutatta, kiemelés nélkül | az aktuális nevet mutatja, kiemeléssel |
| Fióktörlés | csak az utolsó nevet takarította | minden sorra automatikusan érvényesül |
| Karbantartás | szubsztring-csere törékenységével kellett élni | új sorokra nincs rá szükség |

A `ActivityFeed` kiemelése azért működik újra, mert a név ugyanabból a join-ból származik,
mint a szöveg - a kettő nem tud elcsúszni egymástól.

**A célszemély neve is kiemelve.** Mivel a leírásból magától nem derül ki, melyik rész
személynév, a felület nem tudta kiemelni a másodikat sem. Ezért az `ActivityResponseDto`
kapott egy `TargetName` mezőt, a `splitDescription` pedig **több névre** általánosodott: a
szöveget a nevek előfordulásai mentén vágja szét, ciklusban.

Két apró, de fontos részlet a megvalósításban: a nevek **hosszabb-először** sorrendben
keresődnek, hogy ha az egyik név a másik része ("Anna" és "Anna Kiss"), a rövidebb ne hasítsa
ketté a hosszabbat; és a kiemelés továbbra is **`{@html}` nélkül** működik, szövegdarabokra
bontással - a Svelte interpolációja escape-el, ami a `<Törölt felhasználó>` név miatt sem
mindegy.

### Jogi megfelelés 8. etap: megerősítő token lejárata és egy validátor-lyuk

Két apró, korábbi etapokban felderített hiányosság lezárása.

**Probléma 1 - a megerősítő token sosem járt le.**
A 4. etap (token-takarítás) során derült ki, hogy a `User.EmailVerificationToken` egy sima
sztring a felhasználó során, lejárat nélkül. A `VerifyEmailAsync` nullázza megerősítéskor,
tehát megerősített fióknál nincs mit takarítani - de egy **soha meg nem erősített** fióknál a
token örökre él. Ez egy álló hitelesítő adat az adatbázisban, amit a takarító job sem tudott
kezelni, mert nem volt mihez mérnie.

**Megoldás:** új `User.EmailVerificationTokenExpiresAt` mező migrációval, **1 órás**
élettartammal - ugyanannyi, mint a jelszó-visszaállító tokené, tehát a két hitelesítési út
következetes. A `RegisterAsync` és a `ResendVerificationEmailAsync` tölti ki, a
`VerifyEmailAsync` ellenőrzi, a `TokenCleanupJob` pedig a lejárt tokeneket nullázza.

A nullázás senkit nem zár ki: az "új link kérése" út már korábban is megvolt
(`ResendVerificationEmailAsync`), csak eddig nem volt mihez képest újat kérni.

Két döntés, ami nem magától értetődő:

- **A null lejárat NEM számít lejártnak.** A mező bevezetése előtt kiküldött linkek így nem
  törnek el, és a takarítás sem nyúl hozzájuk. A C# nullozható összehasonlítása amúgy is
  hamisat ad ilyenkor, de ezt szándékként rögzíteni kell, különben mulasztásnak látszik.
- **A lejárt esetet megkülönböztetjük az érvénytelentől.** A token nagy entrópiájú titok: aki
  birtokolja, az a levélből kapta, tehát nincs mit kiszivárogtatni. Cserébe a felhasználó
  használható üzenetet kap ("A megerősítő link lejárt. Jelentkezz be, és kérj új linket!")
  a "valami nem jó" helyett.

**Probléma 2 - a `MoveTaskDtoValidator.ColumnId`.**
Az 1. etapban egy teszt kimutatta, hogy a `NotEmpty` a `default(TProperty)`-hoz hasonlít, ami
`Guid?` esetén **null**, nem `Guid.Empty`. A csupa nullás azonosító tehát átment a validáción,
és csak a szolgáltatás 404-ese állította meg - 400 helyett. Akkor a teszt a tényleges
viselkedést rögzítette, mert éles kódot nem akartunk tesztcommitban módosítani.

**Megoldás:** egy `.NotEqual(Guid.Empty)` szabály a `NotEmpty` mellé, és a teszt visszaírása
"elutasítja" állításra. Ellenőrizve, hogy a kódbázisban ez volt az **egyetlen** nullozható
`Guid`-on lévő `NotEmpty` - a `ColumnOrderDto.Id` nem nullozható, ott a szabály önmagában is
helyesen fog.

### Az adatkezelő adatai környezeti változóba, a verzió viszont marad a kódban

**Probléma:**
A jogi dokumentumok az adatkezelő nevét, címét és e-mail címét jelenítik meg. Ezek beégetve
azt jelentenék, hogy a repóba - és visszamenőleg a git történetbe - bekerül egy magánszemély
neve és lakcíme. Egy szakdolgozathoz tartozó repó könnyen nyilvánossá válik, a történetből
pedig utólag nem törölhető.

**Megoldás:**
Négy `VITE_LEGAL_*` környezeti változó, a `.env.example`-ben dokumentálva. A helyőrző maradt a
**tartalék értéknek**: ha egy változó üres, a dokumentumban továbbra is a feltűnő
`[KITÖLTENDŐ: ...]` látszik. Egy láthatóan hiányos dokumentum jobb, mint egy csendben üres mező.

Fontos rögzíteni, hogy ezek **nem titkok**: a `VITE_*` változók build időben beépülnek a
bundle-be, és az adatkezelő azonosíthatósága jogszabályi követelmény (13. cikk) - a közzétett
oldalon látszaniuk KELL. A cél kizárólag a repó tisztán tartása.

**Ami NEM került környezeti változóba - és miért:**
Felmerült, hogy akkor a dokumentumverzió (`LEGAL_VERSION`, illetve a backend oldali
`LegalDocuments.CurrentVersion`) is mehetne env-be, a két konstans duplikációját megszüntetve.
Ez **elvi hiba** lenne, mert a két adat kategóriája különbözik:

- az azonosító adatok **telepítés-specifikusak** (ki üzemelteti ezt a példányt), ezért helyes,
  hogy példányonként eltérnek;
- a verzió **tartalom-specifikus**: azt mondja meg, melyik SZÖVEGET fogadta el a felhasználó -
  a szöveg pedig a repóban van.

Három következmény szólt ellene. A veszélyes irány nem a verzióemelés (azt a startup seed
kezelné), hanem a fordítottja: **a szöveg átírása a verzió emelése nélkül** - ekkor a változás
láthatatlan marad, és senkit nem kérdezünk újra. Ma a verzió a dokumentumok mellett él, tehát
a szerkesztő szeme elé kerül. Emellett a környezetek elcsúszhatnának (ugyanaz a kód, más
verzió), és elveszne a git-alapú audit nyom, ami miatt a `TermsVersion` tábla egyáltalán készült.

**A valódi aggodalomra viszont volt teendő.** A backend és a frontend verziója eddig kézi
egyeztetésen múlt, és az elcsúszás következménye csúnya: a kliens a saját verzióját küldi, a
szerver csak a hatályosat fogadja el, tehát **minden regisztráció elbukna**. Egysoros
figyelmetlenségből teljes regisztrációs leállás.

Ezért új `LegalVersionTests`: a teszt beolvassa a frontend `legal.ts`-ét (a fájl útvonalát
`[CallerFilePath]` adja, ami fordításkor oldódik fel, tehát a CI checkout-jában is helyes), és
összeveti a backend konstansával. Emellett ellenőrzi, hogy a dátum alapú verzió és a
`CurrentVersionEffectiveFrom` ugyanazt a napot jelenti, és hogy az utóbbi UTC.

A háló ki lett próbálva: a két értéket szándékosan elcsúsztatva **két teszt bukik el**.
Így az eltérés fordításkor derül ki, nem élesben.

### A használaton kívüli globális szerepkör-táblák eltávolítása

**Probléma:** a `Roles` és a `UserRoles` tábla a tervezési fázisból maradt itt - a szándék egy
rendszerszintű `Admin` / `User` szerepkör volt, admin panellel. Az viszont sosem készült el, és
a jogosultság-ellenőrzés teljesen máshol valósult meg: a `ProjectMembers.Role` oszlopban,
projekt-hatókörűen, a `PolicyNames` házirendekkel.

Mérve: a két tábla **kizárólag** a DbContext konfigurációjában és az induló migrációban
szerepelt - nulla szolgáltatás, controller vagy lekérdezés használta -, és **mindkettő üres
volt**, még seedelve sem.

Ez önmagában is adósság, de az ER-diagramok elkészültével felszínre is került: egy
szakdolgozathoz tartozó diagramon minden tábla kérdést hív, és a „mire van?" kérdésre a
„semmire" a lehető legrosszabb válasz. Ráadásul elmosja azt, ami valódi tervezési döntés: hogy
a szerepkör **szándékosan** projekt-hatókörű, tehát ugyanaz a felhasználó lehet `Owner` az
egyik projektben és `Viewer` a másikban.

**Megoldás:** teljes eltávolítás - a két modellosztály, a `User.UserRoles` navigáció, a két
`DbSet`, a két konfigurációs blokk, és egy migráció, amely eldobja a táblákat. Adatvesztés
nincs, mert üresek. Ugyanaz a logika, mint a git `AccessToken`-nél: egy tárolt, de sosem
használt dolog **törlése jobb, mint a megtartása** - a kockázat így nem csökken, hanem megszűnik.

**Amit a döntés közben mérni kellett.** Felmerült egy köztes megoldás: hagyjuk meg a
modellosztályokat emlékeztetőnek, és csak a `DbSet`-eket vegyük ki, így a tábla nem jelenik meg
az adatbázisban. **Ez nem működik**, és a generált migráció meg is mutatta, miért:

```csharp
migrationBuilder.RenameTable(name: "UserRoles", newName: "UserRole");
migrationBuilder.RenameTable(name: "Roles",     newName: "Role");
```

Két mechanizmus dolgozik egyszerre. Egyrészt az EF Core a **navigációs tulajdonságokon
keresztül** is felveszi az entitásokat a modellbe: a `User.UserRoles` miatt a `UserRole` (és
rajta keresztül a `Role`) `DbSet` nélkül is bent marad. Másrészt a tábla **neve** a `DbSet`
property nevéből származott - nélküle az EF az osztálynévre esik vissza, tehát egyes számra.

Vagyis a köztes megoldás eredménye az lett volna, hogy a táblák **megmaradnak, átnevezve**, és
a séma elcsúszik a többi, többes számú táblától. A modellosztályok megtartásához három
`Ignore` hívás is kellett volna a DbContextben - halott osztályok plusz utasítás arról, hogy
felejtsük el őket.

Az emlékeztető ezért **prózába** került, ahol nincs ára: a `README.md` tervezett fejlesztések
listájába egy sor a globális szerepkörökről.

### Az `xmin` konkurencia-token felülvizsgálata: megvizsgált és megtartott döntés

**Kiváltó ok:** egy külső felvetés, hogy az `xmin` rendszeroszlop konkurencia-tokenként nem
teljesen megbízható. Ez igaz, és **a PostgreSQL kézikönyve is kimondja az alapját**:

> „It is unwise, however, to depend on the uniqueness of transaction IDs over the long term
> (more than one billion transactions)." (*ddl-system-columns*)

Konkrétan pedig Andres Freund, a PostgreSQL egyik core committere írta le 2020-ban a
`pgsql-bugs` és `pgsql-hackers` listán, épp az EF Core-os használatra válaszolva, hogy ez
„not really a safe use of xmin" - mert körbefordulhat, és mert nem kezeli jól a tranzakción
belüli több utasítást. A megjegyzéséhez ő maga tette hozzá: „Perhaps those are low enough
risk for you."

**A két mechanizmus megmérve**, a projekt adatbázisán, nem hivatkozás alapján:

| Művelet | Megváltozik az `xmin`? |
|---|---|
| `VACUUM FREEZE` | **Nem** - `pageinspect`-tel igazolva, hogy a sor fagyott, az érték mégis a nyers |
| `VACUUM FULL`, `CLUSTER` | Nem |
| `ALTER TABLE ... ALTER COLUMN ... TYPE` | **Igen**, minden soron - egy táblát újraíró migráció érvényteleníti a kinti tokeneket |
| Két írás egy tranzakción belül | **Nem** - az `xmin` tranzakciós bélyeg, nem írásszámláló |
| `UPDATE ... RETURNING xmin`, majd commit | A visszaadott érték a commit után is érvényes |

Az első mérés egy **saját tévedést javított**: a feltevés az volt, hogy a fagyasztás után az
érték `2`-re (`FrozenTransactionId`) változik. Nem változik - és ez nem megnyugtató, hanem épp
a körbefordulás *előfeltétele*: egy régen nem bolygatott sor `xmin`-je illeszthető marad.
Mérés nélkül ez fordított előjellel került volna a dokumentációba.

**Az alternatíva megvizsgálva.** Egy alkalmazás által karbantartott verzió-számláló, amit a
`SaveChangesAsync` tölt ki (a `CreatedAt` / `UpdatedAt` mintájára), **mindkét** kifogást
megszüntetné. A költsége mérve: 46 gépies leképezés, 4 entitás-property, 4 konfigurációs sor,
~6 sor a `SaveChangesAsync`-ben, 1 migráció - és **nulla frontend-változás**, ha a típus `uint`
marad. Egy fókuszált félnap.

**Mégsem készült el, és ez a döntés indoka.** A számláló egy valószínűségi lyukat
**determinisztikusra** cserélne: amit nem a `SaveChangesAsync` ír, az nem növeli a verziót -
`ExecuteUpdateAsync`, nyers SQL, és ami nem fogható le hálóval, a **kézi adatbázis-javítás**.
Ott a régi token 100%-os valószínűséggel illeszkedne, nem 1/2³²-vel. Az `xmin` erénye pont ez:
**az adatbázis tartja karban, így semmilyen írási út nem kerülheti meg** - ugyanaz az érvelés,
amiért a kézi verzióoszlopot az elején is elvetettük, csak most számokkal.

Az `xmin` tehát **ismert korláttal** marad, nem fenntartás nélkül. A részletes elemzés - a négy
Npgsql-korlát és a kódbázis nulla kitettsége mindegyikre - a szakdolgozat adatmodell-fejezetének
munkaanyagában van.

### Projekt-hatókör a kérés törzséből, és egy néma adatbázis-kényszer

**Kiváltó ok:** a szakdolgozat adatmodell-fejezetéhez gyűjtött anyag összevetése a kóddal.
Négy hiba derült ki, és egyik sem a funkció hiányából, hanem abból, hogy **egy védelem
meglétéből nem következik a működése**.

#### 1. A hatókör a törzsből jött, a jogosultság az útvonalról

Három létrehozó metódus a kérés **törzséből** vett projekt-, illetve board-azonosító alá írt,
miközben a jogosultságot a `ProjectRoleHandler` az **útvonal** `projectId`-jére ellenőrzi:

| Hely | Mit írt | Ellenőrizte? |
|---|---|---|
| `SprintService.CreateSprintAsync` | `ProjectId = dto.ProjectId` | nem |
| `BoardService.CreateBoardAsync` | `ProjectId = dto.ProjectId` | nem |
| `ColumnService.CreateColumnAsync` | `BoardId = dto.BoardId` | **a route `boardId`-t igen - majd eldobta** |
| `TaskService` (`dto.BoardId`, `dto.SprintId`) | - | **igen**, a projekthez méri (ez a helyes minta) |

Következmény: az "A" projekt adminja a `POST /api/projects/A/sprints` végpontra
`{"projectId": "B"}`-t küldve **a B projektbe írt**. Nem jogosultsági hiba a végponton
(a sprintek kezelése az adminé), hanem a jogosultsági kapu **megkerülése**: a kapu az
útvonalra szólt, az írás máshová ment. A `ColumnService` a legtanulságosabb - lekérdezte,
hogy a route `boardId` a route projekthez tartozik-e, aztán a validált érték helyett a
törzsből jövőt használta.

**Megoldás:** mindhárom hely a paraméterként kapott értéket használja, **és a három DTO-mező
törlésre került**. Ez a különbség lényegi: egy ellenőrzés elfelejthető, egy nem létező mezőt
viszont nem lehet megadni. A törlés után a fordító mutatta meg a négy érintett tesztet -
pontosan ezt adja a szerkezeti javítás az ellenőrzés helyett. A frontend oldalán a három
kérés-típusból is kiesett a mező; a felület eddig is ugyanazt az értéket küldte, mint az
útvonal, tehát ez nem viselkedésváltozás.

#### 2. Amiért a cross-project tesztmátrix ezt átengedte

A háló azokat a metódusokat követelte meg tesztelni, amelyeknek az első paramétere
`Guid projectId` **és van még legalább egy nem-nullozható `Guid` paraméterük**. A
`CreateSprintAsync(Guid, CreateSprintDto)` második paramétere DTO, nem `Guid` - kiesett a
hálóból. A `CreateColumnAsync`-ra **volt** teszt, és **zöld volt**, mert a route-ellenőrzés
tényleg helyes; a hiba a DTO mezőjében volt, amit a teszt nem feszített.

Vagyis a háló csak a **paramétereket** nézte, a **törzset** nem.

**Megoldás:** új állítás a mátrixban, a hibaalakra szabva - *egy DTO nem ismételheti meg azt
az azonosítót, amit a metódus már paraméterként megkap.* Ilyenkor ugyanaz az érték kétszer
érkezik: egyszer az útvonalról (amire a jogosultság szól), egyszer a törzsből (amire semmi).

A szabály pontosságát egy korábbi, tompább változat mutatta meg: az minden `BoardId` mezőt
jelzett, köztük a `CreateTaskDto.BoardId`-t is - ott viszont a board a művelet **célja**, nem
a hatóköre, az útvonal nem hordozza, és a `TaskService` ellenőrzi. A paraméter-egyezéshez
kötött szabály ezt helyesen átengedi. Mutációval igazolva: a mező visszatétele a tesztet
elbuktatja, és megnevezi a metódust és a mezőt.

#### 3. A szűrt egyedi index hónapokig néma volt

Az adatbázisban ez állt:

    WHERE (("State")::text = 'active'::text)

Az index `'active'`-ra szűrt **kisbetűvel**, az alkalmazás viszont `SprintStates.Active`-ot
ír, ami `"Active"`. A szűrő tehát **egyetlen valódi sorra sem illeszkedett**: a
"projektenként egy aktív sprint" adatbázis szintű garancia nem létezett. A hiba a
`20260301150700_AddConstraintsAndIndexes` migrációval, 2026 márciusában került be.

Mérve, kísérlettel (tranzakcióban, visszaállítva): két `'Active'` sprint **beszúrható volt**
ugyanabba a projektbe; `'active'`-kal viszont a második elbukott. Vagyis az index működött,
csak egy olyan értékre, amit a rendszer soha nem állít be.

**Ez a hibaosztály lényege:** egy *feltételes* kényszer sosem jelez, ha a feltétel nem
illeszkedik. Egy sima `UNIQUE` vagy `NOT NULL` az első használatnál kiderül; egy parciális
index csendben elfogad mindent. Ugyanaz a logika, amiért a konkurenciavezérléshez az `xmin`
rendszeroszlop lett a választás a kézzel kezelt verzióoszlop helyett: azt minden írási úton
növelni kell, és ha egy helyen kimarad, a védelem némán megszűnik.

**Megoldás:** a szűrő literálja **a konstansból képződik**, nem kézzel beírva, így a két érték
nem tud elcsúszni. A migráció eldobja és újraépíti az indexet, és **előtte ellenőrzi az
előfeltételt**: mivel a kényszer eddig nem érvényesült, létezhet olyan projekt, amelyben több
aktív sprint van - ott a `CREATE UNIQUE INDEX` elbukna egy nehezen érthető hibával. A migráció
ezért egy `RAISE EXCEPTION`-nel kimondja, mit kell tenni, és a javítás **szándékosan nem
automatikus**: azt, hogy a többletből melyik sprint maradjon aktív, csak a projekt tagjai
tudják eldönteni. (Fejlesztőin mérve nincs ilyen projekt.)

Plusz négy integrációs teszt, mert a kényszer **az adatbázisról** szól, nem a kódról: a szűrő
tartalmazza-e a konstanst (a `pg_index`-ből olvasva), két aktív sprint egy projektben
elbukik-e, két *különböző* projektben megengedett-e (ne legyen túl szigorú), és hogy egy aktív
mellett a lezárt/tervezett sprintek megmaradnak-e.

#### 4. A létrehozás megkerülte az aktiválás ellenőrzését

A `CreateSprintAsync` közvetlenül a `dto.State`-et írta, a validátor pedig engedte az
`"Active"`-ot - ellenőrzés nélkül. Vagyis két aktív sprintet nem is kellett versenyhelyzetben
előállítani: elég volt kétszer létrehozni egyet `state: "Active"`-kal.

**Megoldás:** létrehozni csak `Planning` állapotban lehet. Az állapotgép
(`Planning -> Active -> Completed`) így nem indul középről, és az aktiválás egyetlen úton,
az `ActivateSprintAsync`-en történik. A felület mindig `'Planning'`-ot küldött, tehát ez nem
töréses változás.

A validátor-teszt, amely addig azt állította, hogy **minden** deklarált állapot elfogadható,
átíródott: a védő szerepe megmaradt, csak máshogy. Ha a `SprintStates` bővül, a teszt elbukik,
és akkor el kell dönteni, hogy az új állapot létrehozható-e - enélkül egy új állapot csendben
bekerülne anélkül, hogy bárki végiggondolta volna, honnan érhető el.

#### 5. Egy pontosítás a saját elemzésünkhöz

Az első átvizsgálás azt állította, hogy az `ActivateSprintAsync` ellenőrzése *olvasás-majd-írás
tranzakció nélkül*. **Ez téves volt:** a metódus `Serializable` tranzakciót nyit, és azon belül
ellenőriz, tehát a versenyhelyzet meg van előzve.

Ami tényleg hibás volt: a vesztes kérés **500**-at kapott. A szerializációs hiba a generikus
`catch (Exception)` ágon át a middleware-be futott, ami minden nem `AppException`-t 500-ra
képez - miközben a felhasználó szempontjából ez ugyanaz az eset, amit a fenti ellenőrzés elkap
("már van aktív sprint"), tehát `409` a helyes válasz.

**Megoldás:** a konkurencia-kimenet `ConflictException`-re fordítása. A szűrő két hibaalakot
fog, és ez a lényegi rész: a PostgreSQL a szerializációs hibát (40001) a `COMMIT`-nál nyers
`PostgresException`-ként adja, az `UPDATE`-nél viszont az EF Core **`DbUpdateException`-be
csomagolja**. Egy csak a nyers alakra szűrő ág a csomagolt esetet átengedné - ezért a helper
végigjárja a kivétel-láncot. A 23505 (egyediség-sértés) ugyanígy jöhet, azt a javított szűrt
index adja.

**Ami nyitva marad:** a `CounterService` retry-ága pontosan ettől a csomagolástól szenvedhet
(`catch (PostgresException ex) when (ex.SqlState == "40001")`), és erre **nincs
konkurencia-teszt**. Vagyis a `TaskKey` számláló retry-ágáról ma nem tudjuk, teljes-e. Ez
tudatosan marad nyitva: a méréséhez két olyan kapcsolat kell, amely látja a másik commitját,
és ez önálló munka.

### A példányszám mint deklarált topológia: kérelemkorlátozás, backplane, DB pool

**Probléma:** a felülvizsgálat kiindulópontja az a feltételezés volt, hogy egy példánynál a
kérelemkorlátozás memóriában számol, és a Redis csak több példányhoz kell. **Méréssel kiderült,
hogy ilyen visszaesés nem létezett**: a `RateLimitService` kötelezően `IConnectionMultiplexer`-t
kér, az pedig csak akkor került a konténerbe, ha a `REDIS_CONNECTION` be volt állítva - az
`IRateLimitService` viszont feltétel nélkül regisztrált volt.

A következmény a csendes hibák osztályába tartozott, és a hatóköre szélesebb volt a korlátozott
végpontoknál. Mivel az `AuthService` konstruktora kéri az `IRateLimitService`-t, a **teljes
AuthController** feloldhatatlanná vált, az `AttachmentService`-szel és a webhook végponttal
együtt. Mérve, `REDIS_CONNECTION` nélkül:

| Környezet | Viselkedés |
|---|---|
| Development | Az API **el sem indul** - a DI validáció induláskor elkapja |
| **Production** | **Elindul**, majd minden bejelentkezés, regisztráció és tokencsere `500` |

Ez volt az **egyetlen** kritikus környezeti változó fail-fast ellenőrzés nélkül: 13 másik dob
`InvalidOperationException`-t induláskor. A `.env.example` kommentje ráadásul azt állította,
hogy „EGY backend példánnyal az alkalmazás elindul" - vagyis a dokumentáció megerősítette a
téves feltevést.

**Megoldás:** a **deklarált példányszám** lett az igazságforrás, nem az, hogy be van-e állítva
egy connection string. Egy új `API_REPLICAS` változó adja a compose `deploy.replicas` értékét
**és** az alkalmazás saját tudását is róla - ugyanabból a `${API_REPLICAS:-2}` kifejezésből,
tehát a kettő nem tud elcsúszni. Három dolog következik belőle:

1. **Hány konténer indul** (`deploy.replicas`).
2. **Kell-e Redis.** Egy példánynál nem: új `InMemoryRateLimitService` számol a folyamat
   memóriájában, ami egy példánnyal helyes, és a SignalR-nek sincs kit értesítenie. Több
   példánynál **kötelező**, és a hiánya induláskor dob.
3. **Mekkora a DB kapcsolatkészlet** példányonként.

Miért a példányszám a helyes kapcsoló, és nem a connection string megléte: egy feltétel nélküli
in-memory visszaesés **új** csendes hibát hozott volna. Ha több replikánál marad ki a
`REDIS_CONNECTION`, minden példány a saját számlálóit vezeti, tehát a tényleges korlát a
példányszámmal felszorozódik - és semmi nem hibázik. A példányszámot viszont nem lehet
„elfelejteni": az mondja meg, hány konténer induljon.

**Ami nyitva marad, és ezért hangos.** A `docker compose up --scale pm-api=N` felülírja a
`deploy.replicas` értékét az env var változása nélkül - ilyenkor az alkalmazás egypéldányosnak
hiszi magát. Erre nem több kód a válasz, hanem egy indulási `WRN` sor, amely kimondja, hogy
a korlátok memóriában számolnak. A fordított tévedés (több példányt deklarálsz, egy fut)
ártalmatlan: a Redis-es számláló akkor is helyes.

**A DB kapcsolatkészlet.** A kapacitásterv előre jelezte, és a mérés igazolta: az Npgsql
alapértelmezett 100-as készlete **folyamatonként** értendő, tehát két replika 200 kapcsolatot
kérhetett egy 100-as `max_connections` ellen. A 100 fölötti kérés `53300: too many clients
already`, ami **minden** replikát érint. A pool mostantól a példányszámból származik:

```
Maximum Pool Size = (max_connections - 20) / API_REPLICAS
```

A 20 tartalék a mentés `pg_dump`-ja, egy üzemeltetői `psql` és az induláskori migráció számára
van. Két replikánál ez 40 kapcsolat példányonként. A korlát értelme nem a szűkítés - a készlet
lusta, csak annyit nyit, amennyi kell -, hanem a **hibamód cseréje**: pool-timeout egyetlen
replikán (lokális, újrapróbálható) a globális kiesés helyett. Ha az üzemeltető explicit
`Maximum Pool Size`-t ad a `DATABASE_URL`-ben, az nyer.

**A `max_connections` is deklarált érték.** Az első változat a compose fájlokban **kiírta** a
`max_connections=100`-at, a kód pedig ugyanezt a számot állandóként tartotta - azért kiírva,
hogy ne egy implicit alapértékre hivatkozó feltevés legyen. Ez a felét oldotta meg a
problémának: az érték **átnézhető** lett, de továbbra is **két helyen élt**, és a két hely
együtt-átírása emberi fegyelem kérdése maradt. Pontosan az a hibaosztály, amit a példányszámnál
épp megszüntettünk.

A `POSTGRES_MAX_CONNECTIONS` ezért ugyanazt a mintát követi, mint az `API_REPLICAS`: egyetlen
változó adja a postgres konténer indítási paraméterét **és** a fenti származtatást. Beállítás
nélkül mindkettő 100, tehát egy változtatás nélküli telepítés viselkedése azonos a korábbival.

Az érdemi haszon nem a mai üzemben van, hanem abban, amit lehetővé tesz: ma a 100 nem a rendszer
tulajdonsága, hanem azé a gépé, amelyen az adatbázis az alkalmazással együtt fut. Amíg ez a szám
be volt égetve, az `API_REPLICAS` emelése nem adott kapacitást, csak **felosztotta ugyanazt a
100 kapcsolatot** - három példánynál már csak 26 jutott egyre. Külön adatbázis-kiszolgálón
viszont ez a korlát jóval magasabb, és onnantól ez a változó az, ami a példányszám növelését
tényleges kapacitássá fordítja. A vízszintes skálázás így nem egy kódbeli állandón akad el.

Nyolc replika felett a 10-es alsó pool-korlát miatt az összefüggés már nem állna; ilyenkor egy
`WRN` sor (`DbPoolFloorReached`) megadja a szükséges értéket. Ugyanez a sor szól akkor is, ha a
megadott `max_connections` eleve kisebb a 20-as tartaléknál - a `derived` ilyenkor nulla vagy
negatív lenne, és egy 0-as pool az Npgsql-ben **korlátlant** jelent, vagyis pont az ellenkezőjét
annak, amit a méretezés ad. Ezt a padló fogja el.

**Hidegindítás.** A `ConnectionMultiplexer.Connect()` szinkron és eager, `abortConnect=false`
nélkül. Mérve: ha a Redis még nem fogad kapcsolatot, az API `RedisConnectionException`-nel el
sem indul. A `pm-api` ezért `condition: service_healthy`-vel vár a redisre a korábbi
`service_started` helyett - a healthcheck a Redis jelszavas védésekor bekerült, tehát ez
ingyen volt.

**A kérelemkorlátozás lefedettsége.** A felülvizsgálat a hiányzó korlátokat is számba vette.
A hitelesítés nélküli végpontok közül négyen nem volt korlát: `refresh`, `logout`,
`verify-email`, `reset-password`. Ebből kettő kapott IP-alapú korlátot
(`reset_password_ip` 10/óra, `verify_email_ip` 20/óra), mindkettő **a tokenlekérdezés előtt**
futva - ugyanaz a sorrend, mint a regisztráción és a webhook végponton: a korlát a
drága műveletet megelőzi, különben nem védene attól, amiért van.

Ez **nem** a találgatás ellen szól: a tokenek 256 bitesek (`SecureTokenGenerator`), a brute
force nem reális - ugyanaz az érvelés, amivel a meghívó token korlátja tudatosan
elmaradt. Amit megszüntet: a hitelesítés nélkül, korlátlanul indítható adatbázis-lekérdezés.

A `refresh` és a `logout` **szándékosan korlátlan marad**. A klienst időzítő hívja a token
lejárata előtt, tehát egy IP-alapú korlát egy megosztott kijárat mögötti csapatot kizárna -
és ez az `AuthService` saját tanulsága: a `login_ip` is csak *társ*korlátként működik, a
szűkebb, e-mailt is tartalmazó kulcs mellett. Az e-mail-bombázás iránya zárt: mérve mindhárom
levélküldési hely az `AuthService`-ben van, és mind korlát alatt.

### Egy sebezhetőségi riasztás triázsolása a tényleges kódúthoz mérve

**Probléma:** a példányszám-munka közben egy kényszerített NuGet restore előhozott egy
**NU1902** figyelmeztetést: a `MessagePack 2.5.301` ismert sebezhetőséget tartalmaz
(CVE-2026-92707, CVSS 5.3 közepes). A csomag a `Microsoft.AspNetCore.SignalR.StackExchangeRedis
10.0.9`-en keresztül, **tranzitívan** érkezik - közvetlenül nem használjuk.

Két tanulság már itt, a javítás előtt:

- **A figyelmeztetés nem volt új, csak nem nézte meg senki.** Lokálisan azért nem látszott,
  mert a buildek gyorsítótárazott restore-ral futottak, és a NuGet audit nem futott le újra
  (mérve: a warning a változtatás nélkül is megjelenik `--force` restore-ral, az API projekten
  is). A **CI-ban viszont ott volt**: a workflow friss `dotnet restore`-t futtat NuGet
  gyorsítótár nélkül, tehát az audit minden futásnál lefutott és kiírta. Ez a kellemetlenebb
  tanulság - nem a mérés hiányzott, hanem a figyelem. Egy kiírt, de a buildet meg nem állító
  figyelmeztetés gyakorlatilag láthatatlan; a `-warnaserror:NU1901,NU1902,NU1903` megfontolása
  ezért az `OPERATIONS.md` listájára került.
- **A riasztást a kódúthoz kell mérni, nem reflexből patchelni.** A tanácsadó szerint a
  támadáshoz nem megbízható MessagePack adat `System.Object`-be deszerializálása kell, és
  kifejezetten az „`object` paraméteres SignalR hub metódusokat" nevezi meg veszélyeztetettként.

**A triázs eredménye - mérve, nem feltételezve:**

| Feltétel | Állapot |
|---|---|
| MessagePack hub protokoll | **Nincs**: `AddMessagePackProtocol` nulla találat, a kliens felé JSON megy; a frontend sem húz be msgpack csomagot |
| `object` paraméteres hub metódus | **Nincs**: a `ProjectHub` két metódusa `(string projectId)` |
| A maradék felület: a Redis backplane boríték | A Redis élesben **nincs porttal kitéve**, `requirepass` mögött van, és csak a `pma-internal` hálózaton érhető el |

Vagyis a kliens bájtjai soha nem érnek el a MessagePack deszerializálóhoz. Aki a backplane
csatornára tudna payloadot tenni, annak már megvan a Redis jelszava és a belső hálózati
hozzáférése - abban a helyzetben pedig egyszerűen `DEL`-lel törli a kérelemkorlátozás kulcsait,
ami nagyobb baj egy memória-DoS-nál. Ez pontosan az a fenyegetésmodell, amit a Redis
jelszavas védése lezárt.
**Elérhető kódút tehát nincs, a javítás nem sürgős.**

**Megoldás - és az indok, ami nem a biztonság:** közvetlen `MessagePack 2.5.303` hivatkozás az
API projektben. Nem azért, mert a kockázat valós itt, hanem mert az alternatíva egy **állandó
NU1902 minden buildben**, ami arra tanít, hogy a figyelmeztetéseket figyelmen kívül kell hagyni -
a projekt szabálya viszont a 0 warning. A figyelmeztetés költsége folyamatos, a javítás egyszeri
és egy soros.

**Ami a 30 napos szabállyal történt, és miért érdekes.** A szabály és a biztonsági javítás itt
**nem ütközött**, de ez nem volt garantált:

| Lehetőség | Kiadás | Kor | Döntés |
|---|---|---|---|
| `MessagePack 2.5.303` | 2026-09-17 | **36 nap** | **Ez lett** - megfelel a szabálynak |
| `SignalR.StackExchangeRedis 10.0.13` (maga is `>= 2.5.303`-at kér) | 2026-10-13 | **10 nap** | Elvetve: megsértené a szabályt, és magával vonná az ASP.NET patch-családot |

Vagyis a **tisztább** út (a tranzitív pin elhagyása) éppen az, amelyik a saját szabályunkba
ütközik. A pin ezért **átmeneti**: 2026-11-12 után a `10.0.13` felvehető, és akkor a közvetlen
`MessagePack` hivatkozás törölhető. Ez a `csproj` kommentjében is ott áll.

### Az objektumtároló leváltása: MinIO -> SeaweedFS

**Probléma:** a MinIO közösségi kiadása a fejlesztés alatt fokozatosan megszűnt. A GitHub repó
**2026-04-25 óta archivált**, a README kimondja, hogy `THIS REPOSITORY IS NO LONGER MAINTAINED`,
és a `latest` image egy befagyott, biztonsági javítást nem kapó verzió. Ez súlyosabb, mint
elsőre látszik: a tároló a presigned URL-es feltöltés miatt **publikusan elérhető** Traefiken,
tehát egy javítás nélküli szerver állt az internet felé.

A választás a tervezéskor (2025. szeptember) megalapozott volt - a MinIO volt a legelterjedtebb
self-hosted, ingyenes S3-kompatibilis tároló. A tanulság nem a választásban van, hanem abban,
hogy **a megvalósításkor (2026. április) a függőség állapotát nem ellenőriztük újra**, pedig a
README akkor már jelezte a helyzetet. Egy külső függőség állapotát nemcsak a kiválasztáskor,
hanem a tényleges integráció előtt is meg kell nézni.

**Megoldás:** SeaweedFS (Apache 2.0, aktívan fejlesztett, közösségi projekt - tehát épp az a
kockázat szűnik meg, ami a MinIO-t elvitte), `chrislusf/seaweedfs:4.46` pinnelt verzióval.

Az architektúra erre fel volt készítve, és ez a csere mérlege a legjobb bizonyíték rá: az S3
SDK-t **két fájl** használta, a DI-regisztráció **egy sor**, és a 12 szolgáltatás egyike sem
tudott a tárolóról. A `Minio` NuGet csomag maradhatott, mert szabványos S3-at beszél.

A cserével együtt a konfiguráció **szolgáltató-függetlenre** került: a hét `MINIO_*` változó
`S3_*` lett, a `MinioOptions` `ObjectStorageOptions`, a `MinIOFileStorageService`
`S3FileStorageService`, a frontend `uploadToMinIOAsync` pedig `uploadToStorageAsync`. Így a
következő cserénél ezekhez már nem kell hozzányúlni.

**Amit a csere közben mérésből derült ki - és nem feltételezésből:**

- A SeaweedFS S3 gateway-ének **saját állapot-végpontja van a 8333-on** (`/status`, 200-at ad).
  Ez került a healthcheckbe, szándékosan nem a master vagy a filer `healthz`-je: a `pm-api`
  `depends_on`-ja az S3 API-ra vár, nem a klaszterre.
- Az `-s3.allowedOrigins` **alapértelmezése csillag**, nem „nincs CORS". A beállítás tehát nem
  azért kell, mert különben nem működne, hanem mert különben **minden origin** feltölthetne.
- Kulcsok nélkül az S3 API **hitelesítés nélkül** fut. Kulcsokkal minden hitelesítés nélküli
  kérés 403-at kap - leellenőrizve.

**A legfontosabb üzemeltetési következmény:** a mentés **egy volume nevére** van konfigurálva a
Dokploy felületén, nem a repóban. A volume `minio_data`-ról `seaweed_data`-ra változott, tehát a
backup jobot át kell állítani - különben a napi mentés továbbra is lefut és zöld marad, de a
felhasználói csatolmányok kimaradnak belőle. Lásd `OPERATIONS.md`, 2. fejezet.

### A presigned feltöltés aláírt Content-Type-ja nem működött

**Probléma:** a tárolócsere ellenőrzése közben kiderült, hogy a presigned PUT URL **nem kötötte
aláírásba a Content-Type-ot** - pedig a kód kommentje, a tervdokumentum és az indoklás is ezt
állította, „valódi biztonsági javításként".

A `Minio` SDK 7.0.0 `PresignedPutObjectArgs.WithHeaders(...)` hívása nem a kanonikus fejlécek
közé teszi az értéket: a kiadott URL-ben `X-Amz-SignedHeaders=host` áll, a Content-Type pedig
egy **query paraméterként** szivárog ki, `Minio.DataModel.Args.PresignedPutObjectArgs` értékkel
- vagyis a .NET típus nevével.

Méréssel igazolva, **MinIO és SeaweedFS ellen is**, a projekt pontos SDK-verziójával: helyes,
eltérő és hiányzó Content-Type mellett is **mindhárom feltöltés 200-at ad**. Tehát ez nem a
SeaweedFS-szel jött be, hanem mindig így volt.

**Megoldás:** a fájltípust valójában az `AttachmentService` confirm lépése kényszeríti ki: ott a
`StatObject`-ből olvasott tényleges Content-Type össze van vetve a presigned kéréskor
naplózottal, és eltérés esetén nem jön létre `Attachment` rekord. **Kihasználható lyuk tehát
nincs** - a hibás típusú fájl bekerül a tárolóba, de rekord nélkül marad, és az
`OrphanCleanupJob` elviszi.

Ami hibás volt, az az **állítás**: a védelem nem két rétegű, hanem egy. Mindkét helyen a
kommentek javítva, a valódi működés és a mérés eredménye leírva. A presigned úton az aláírt
fejléc kikényszerítése (presigned POST policy `content-length-range` és `Content-Type`
feltétellel) külön munka, és nem ebbe a cserébe tartozik.

### Az éles üzembe állítás tanulságai: ami csendben elromlott

Mindkét csere kódszinten elsőre zöld volt, az éles beállítás viszont **öt** olyan hibát
termelt, amelyek közül négy **némán** jelentkezett. Mindegyik ugyanabba a mintába tartozik:
egy üres vagy félreértett konfigurációs érték nem hibát ad, hanem rosszabb viselkedést.

**1. A `.env` betöltése a naplózás konfigurálása UTÁN futott.** A Serilog sink a környezetből
olvassa a betöltési hitelesítő adatokat, tehát fejlesztői környezetben MINDIG üresek voltak,
bármi is volt a fájlban - és minden napló 401-gyel elakadt. A Seq-nél ez rejtve maradt, mert
az nem igényelt hitelesítést. Javítva: a betöltés a fájl elejére került, indoklással.

**2. A sink hibái el voltak nyelve.** A Serilog alapértelmezésben nem jelzi, ha egy köteg
elbukik. Javítva: `SelfLog` a hibakimenetre, plusz indulási figyelmeztetés hiányzó hitelesítő
adatra. Ez a figyelmeztetés az élesben is azonnal megmutatta, mi a baj.

**3. Két különböző név ugyanarra az értékre.** A compose `ZO_ROOT_USER_PASSWORD:
${OO_ROOT_USER_PASSWORD}` alakja miatt a telepítő a gyártó által dokumentált `ZO_` nevet
állította be, a behelyettesítés üresre oldódott, és a konténer "password is too weak" hibával
meg sem indult. Javítva: ahol a változó a szolgáltatóé, ott a neve is a szolgáltatóé
(`ZO_*`); ahol a miénk, ott `OO_*`.

**4. Az admin felület jelszó nélkül futott.** A SeaweedFS `-admin.password` flagje üres
értéknél **kikapcsolja a hitelesítést** ("if empty, auth is disabled"), és a konténer
elindul. Ugyanez igaz az `AWS_*` kulcsokra az S3 API-n, amely a presigned URL-ek miatt
publikusan elérhető.

Javítva, és ez a legfontosabb: a három hitelesítési változó a Compose **kötelező-változó**
alakját kapta (`${VAR:?üzenet}`), tehát egy hiányzó érték mellett a **deploy elbukik** egy
olvasható hibaüzenettel, nem pedig egy bárkit beengedő szolgáltatás indul el.

**5. YAML blokk-skalárba tett komment.** A `command: >` blokkban a `#` nem komment, hanem
szöveg: egy magyarázat 23 hamis argumentumként került a parancsba, és mivel a Go
flag-feldolgozó az első nem-flag argumentumnál leáll, az utána jövő `-admin.password` **soha
nem érvényesült**. Minden magyarázat a blokk ELÉ tartozik.

#### Két viselkedés, amit érdemes megjegyezni - mindkettő mérve

| | Hogyan működik | Változtatható utólag? |
|---|---|---|
| `ZO_ROOT_USER_*` (OpenObserve) | adatbázis-sort hoz létre az első inicializáláskor | **Nem** - a kötet törlése kell hozzá |
| `-admin.password` (SeaweedFS) | folyamat-argumentum, minden induláskor újraolvasódik | **Igen** - elég egy újraindítás |

Az elsőnél a kötettörlés külön csapdát hozott: a `docker volume rm` **leállított** konténer
mellett is "volume is in use" hibát ad - a konténert **törölni** kell, nem leállítani.

#### Egy hibakeresési tanulság az SSH-tunnelről

A tároló admin felülete `ERR_CONNECTION_RESET`-tel jött, és a helyi reprodukció is ugyanezt
adta - miközben a helyi konténer rendben futott. Az ok: a nyitott SSH-tunnel a `127.0.0.1`-en
**elfedte** a helyi portot, tehát a kérés az éles szerverre ment, ahol nem volt publikált
port. Két következménye van: a tunnelt érdemes eltérő helyi portra irányítani, és a
fejlesztői alkalmazás nyitott tunnel mellett az **éles** aggregátorba küldi a naplóit.

#### Az ellenőrző teszt is kapott egy javítást

Az `EnvExampleCoverageTests` mintája csak a csupasz `${VAR}` alakot ismerte, a kötelező
`${VAR:?...}`-t nem - így egy valóban használt változót "dokumentált, de nem hivatkozott"-ként
jelzett. Kiterjesztve a Compose mindhárom alakjára. A háló egyébként a csere alatt **négyszer**
fogott hibát, ezért érte meg megírni.

## Git Webhook Enhancements
PR body-based task matching in addition to title matching. GitLab webhook full support and testing. Git provider abstraction using Factory Pattern for easy extension with new providers. Webhook endpoint hardening: rate limiting to prevent spam/abuse despite existing HMAC signature validation.

**Elvégzett munkák**
- **Payload normalizálás szolgáltatók között** - provider-független rekordok az `IGitPayloadParser`
  mögött. Ez volt a fejezet legsúlyosabb tétele: a GitLab merge request eseményeket addig
  GitHub-specifikus kód olvasta, ami kivétellel szállt el
- **Illesztés a PR leírásából**, nem csak a címből
- **Minden hivatkozás szinkronban tartása** - újraillesztés szerkesztéskor, állapotfrissítés
  az összes kapcsolódó soron, és a séma javítása, ami eddig 500-zal buktatta a többtaskos
  commitokat
- **Kézi átrendelés** és a védelme: az `IsManuallyLinked` jelző miatt egy későbbi webhook
  esemény nem írja felül az ember döntését
- **A kapcsolt elemek megtalálhatósága** - a git nézet Kapcsolt füle kereséssel és
  áthelyezéssel

**Kihagyott elemek (tudatos döntés)**
- **IP allowlist a webhook végponton.** A HMAC aláírás már kriptográfiailag hitelesíti a
  payloadot, és a kérésszám-korlátozás is megvan. Cserébe: a szolgáltatók IP tartományai
  változnak, tehát a lista karbantartás nélkül némán elromló webhookot jelentene; a Traefik
  mögött az `X-Forwarded-For` helytelen kezelése önmagában sebezhetőség; self-hosted GitLabnál
  pedig az egész értelmezhetetlen, mert a cím a repót üzemeltetőtől függ. Rossz csereüzlet
- **Bitbucket és Gitea támogatás.** A provider absztrakció készen áll rá, de nincs rá igény
- **Aszinkron, sorbaállított feldolgozás.** A webhook ma a kérésben fut; egy nagy push lassú
  lehet, de a jelenlegi terheléssel ez nem probléma

### Webhook payloadok normalizálása szolgáltatók között

**Probléma:**
A GitLab merge request webhook nem hiányzott - ELSZÁLLT. 
A `WebhookController` a "Merge Request Hook" eseményt ugyanarra a metódusra irányította,
mint a GitHub `pull_request` eseményét, az viszont GitHub-specifikus JSON-t olvasott:
a gyökérszintű `action` és `pull_request` mezőket. A GitLab payloadban egyik sincs
(`object_attributes` a gyökérelem, `iid` a sorszám, és az action is máshol van, más szavakkal), 
tehát minden merge request kezeletlen kivétellel végződött. 
Az app felkínálta a GitLabot, elkérte a secretet, ellenőrizte az aláírást - és utána 500-zal elhasalt,
amitől a GitLab hibásnak jelöli a webhookot, és ismétlődő hiba után kikapcsolja.

A push ág csak azért működött, mert a két szolgáltató commit-payloadja véletlenül egybeesik.

Emellett a payload olvasása végig `GetProperty`-vel ment, ami hiányzó mezőnél dob: 
egy váratlan alakú payload így 500-at adott volna a szolgáltató felé ahelyett, hogy csendben átugorjuk.
Az időbélyegeket pedig kultúrafüggő `DateTime.Parse` értelmezte, tehát az eredmény a konténer nyelvi beállításától függött.

**Megoldás:**
Normalizáló réteg a `Services/GitWebhookService/Payloads/` alatt.
A nyers JSON nem megy tovább a feldolgozó szolgáltatásba: 
a controller a provider szerinti parserrel közös alakú rekordokká fordítja, és a `GitWebhookService` már csak azokkal dolgozik.

Új típusok:
- `GitCommitInfo`, `GitPushEvent`, `GitPullRequestEvent` - szolgáltatófüggetlen rekordok
- `GitPullRequestAction` enum és `GitPrStates` konstansok
- `WebhookEventKind` - az esemény típusa a fejlécnevek ismerete nélkül
- `IGitPayloadParser` + `GitHubPayloadParser`, `GitLabPayloadParser`
- `JsonPayloadReader` - védekező olvasás, `CommitArrayReader` - a közös commit-alak

A parser kiválasztása az `Integration.Provider` alapján történik: a controller `IEnumerable<IGitPayloadParser>`-t kap,
és `Provider` szerint választ. Ez a "factory", külön regiszter-osztály nélkül. A parserek szándékosan függőség nélküliek 
(se adatbázis, se naplózó, se óra), ezért singletonok és Docker nélkül tesztelhetők.

A GitLab leképezés, ami miatt az egész kell:
| Fogalom | GitHub | GitLab |
|---|---|---|
| MR gyökér | `pull_request` | `object_attributes` |
| Sorszám | `number` | `iid` (nem `id`!) |
| Akció | `action` a gyökérben | `object_attributes.action` |
| Akció értékei | opened / closed / reopened / edited | open / close / reopen / merge / update |
| URL | `html_url` | `url` |
| Szerző | `pull_request.user.login` | `user.name` a gyökérben |
| Leírás | `body` | `description` |
| Állapot | `state` + `merged` jelző | `state` (opened/closed/merged/locked) |

Menet közben javított további hibák:
(Mivel az MVP szintről lett felhozva a feature ezért tényleg csak egy minimális megvalósítás volt ez elött)
- **Beégetett "GitHub" az activity szövegében** - a GitLabról érkező eseményre is azt írta volna ki. Most a provider neve megy a szövegbe.
- **Szerkesztés visszanyitotta a lezárt PR-t.** Az `edited` akcióból nem következik állapot, a korábbi kód mégis "open"-t adott rá. Most a PR saját `state`/`merged` mezője dönt.
- **Kultúrafüggő időbélyeg-értelmezés.** Most `DateTimeOffset` + `InvariantCulture`, ami egy lépésben ad `DateTimeKind.Utc` értéket. A GitLab merge request dátumai ráadásul NEM ISO 8601 alakúak (`2026-09-16 12:05:00 UTC`), amit az általános elemző elutasít - erre külön formátum került be.
- **`sha[..7]` csonka azonosítón.** Rövidebb sha-ra kivételt dobott volna; most hossz-ellenőrzött.
- **`GetProperty` mindenütt.** Helyette `TryGetProperty` + `ValueKind` ellenőrzés: egy  váratlan alakú, de érvényes JSON-ra a végpont 200 "Event ignored"-ot ad, nem 500-at. (A `TryGetProperty` önmagában nem elég: JSON `null`-ra is igazat ad.)
- **Néma commit-kihagyás.** A `GitPushEvent` viszi a kihagyott commitok számát, hogy a controller figyelmeztetést írhasson - enélkül a push feldolgozottnak látszana hiányzó adattal.

A `GitProviders` konstans osztály kiváltja a "GitHub"/"GitLab" szövegliterálokat a controllerben és a validátorban.

**Tesztek (66 új, Docker nélkül):**
- `GitHubPayloadParserTests`, `GitLabPayloadParserTests` - mintapayloadok mindkét szolgáltatótól, a fenti leképezési táblázat minden sorára
- `GitPayloadParserContractTests` - minden ismert providernek van pontosan egy parsere (egy új provider parser nélkül csendben minden eseményt eldobna); egyik parser sem dob kivételt ellenséges payloadra; és a két szolgáltató payloadjából ugyanaz a normalizált rekord jön ki

**Amihez nem nyúltunk:**
Az aláírás-ellenőrzés már jó volt a controllerben, provider szerinti elágazással. 
Az nem a payload alakjáról szól, hanem arról, melyik FEJLÉCBEN érkezik a hitelesítő adat - egy biztonsági ág átrendezése külön döntés.

### Illesztés a leírásból és minden hivatkozás szinkronban tartása

**Probléma:**
Négy hiba ugyanabban a feldolgozóban, plusz egy ötödik, ami csak a tesztek írásakor derült ki.

1. **A PR leírásába írt kulcs semmit nem csinált.** Az illesztés csak a CÍMRE futott, pedig a
   legtöbb PR sablon a leírásba teszi a hivatkozást.
2. **A szerkesztés nem illesztett újra.** A létező PR ága frissítette a címet és korán
   visszatért, tehát aki UTÓLAG írta bele a kulcsot, annál az összekapcsolás sosem jött létre.
3. **A hozzárendeletlen helyőrző sor bent maradt.** Ha egy kulcs nélküli PR később kulcsot
   kapott, a PR egyszerre látszott a "hozzárendeletlen" listában és a task alatt.
4. **Az állapotváltozás nem jutott el a böngészőig.** Merge után a sor frissült az
   adatbázisban, de sem SignalR esemény, sem tevékenység-bejegyzés nem keletkezett: a
   felhasználó egy mergelt PR-t "open" jelöléssel látott az oldal újratöltéséig.
5. **Egy két taskot említő commit vagy PR 500-zal szállt el.** Ez a tesztek írása közben
   derült ki, és súlyosabb a többinél. A `CommitLinks` és a `PrLinks` táblán egyedi index
   állt `(IntegrationId, CommitSha)`, illetve `(IntegrationId, PrNumber)` oszlopokon - a kód
   viszont TASKONKÉNT egy sort szúr be. Vagyis egy `"AAA-1 és AAA-2 javítása"` üzenetű commit
   egyedi index sértést okozott, és a webhook kezeletlen kivétellel végződött. A séma és a kód
   sosem értett egyet: a többtaskos illesztés a gyakorlatban soha nem működött.

**Megoldás:**

*Séma* - `ScopeGitLinkUniquenessToTask` migráció. Az egyedi index a `TaskId`-vel bővül:
`(IntegrationId, CommitSha, TaskId)` és `(IntegrationId, PrNumber, TaskId)`. Így ugyanaz a
commit vagy PR több task alá is bekerülhet, de taskonként csak egyszer.

A `NULLS NOT DISTINCT` nélkülözhetetlen: PostgreSQL-ben alapból minden NULL külön értéknek
számít, tehát nélküle a hozzárendeletlen sorok (`TaskId = null`) korlátozás nélkül
duplikálódhatnának - épp az a védelem veszne el, ami eddig megvolt.

*Illesztés* - a `MatchTasksAsync` a címre ÉS a leírásra fut (`cím` + újsor + `leírás`). Az
elválasztó nem lehet üres: enélkül a cím vége és a leírás eleje összeragadna, és egy sor végi
kulcs elveszne.

*Feldolgozás* - a két ág (commit és pull request) azonos szerkezetű lett:
- a meglévő sorok listaként jönnek le, nem `FirstOrDefault`-tal
- mindegyik megkapja a friss állapotot, címet és üzenetet
- a hiányzó hozzárendelések kiegészülnek, a meglévők érintetlenül maradnak
- a helyőrző sor eltűnik, amint van valódi találat
- a kulcs kivétele a szövegből NEM bontja fel a meglévő összekapcsolást: az már megtörtént
  tény, és a felhasználó kézzel is állíthatta

*Valós idejű frissítés* - állapotváltozáskor minden kapcsolódó task megkapja a friss sort és a
tevékenység-bejegyzést. Ha az állapot nem változott (puszta címátírás), nem megy semmi -
enélkül minden szerkesztés bejegyzést szórna a listába.

*A SignalR payload alakja* - a `CommitLinked` és a `PrLinked` eseményt két helyről küldjük (a
webhookból és a kézi összekapcsolásból), és a két alak eltért egymástól, mindkettő
hiányos volt a kártyához képest. 
A webhook `sha` néven küldte azt, amit a frontend `commitSha`-ként várt, és egyik sem küldött azonosítót - így a kártya azonosító és időpont nélkül érkezett meg, a kulcsolt `{#each}` blokk pedig két ilyen elemtől hibát dobott volna. 
Mostantól mindkét forrás a REST válasz DTO-jának alakját küldi, plusz a `taskId`.

*Frontend* - a `handleCommitLinked` és a `handlePrLinked` azonosító szerint illeszt be vagy
ír felül, nem vakon hozzáfűz (ugyanaz a hivatkozás többször is megérkezhet), és a megnyitott
részletnézetet is frissíti - ahogy a többi handler már régóta.

*Tiszta függvény* - a kulcskeresés a `TaskKeyMatcher` osztályba került, a projekt kulcsát
paraméterként kapva. Így az illesztés határesetei Docker nélkül mérhetők. Két apró javítás is
belefért: `CultureInvariant` a kis-nagybetű összevetéshez (török területi beállítás mellett az
"i" nem az "I" párja), és a `RegexMatchTimeoutException` elkapása, ami eddig 500-at adott volna.

**Tesztek (+36 gyors, +19 integrációs):**
- `TaskKeyMatcherTests` - elfogadott és elutasított alakok, escape-elés, cím+leírás összefűzés
- `PullRequestLinkSyncTests`, `CommitLinkSyncTests` - a többsoros hozzárendelés, az
  újraillesztés, a helyőrző eltűnése és a valós idejű értesítés. Ezekhez adatbázis kell:
  a mért viselkedés maga a több sor kezelése


### Összekapcsolt commit vagy pull request áthelyezése

**Probléma:**
Ha valaki rossz task kulcsot írt a commit üzenetébe vagy a PR címébe, az elem a HIBÁS task
alá került, és onnan nem volt mód elmozdítani. A `GitView` ugyanis csak a *hozzárendeletlen*
listákat mutatja, tehát egy már összekapcsolt elemhez a felületen nem lehetett eljutni.

A backend nagy része viszont megvolt: az `AssignCommitToTaskAsync` és az `AssignPrToTaskAsync`
egyszerűen átírja a `TaskId`-t, és nem követeli meg, hogy a hivatkozás hozzárendeletlen legyen.
Új végpont tehát nem kellett.

**A nem nyilvánvaló rész:** az áthelyezés önmagában visszafordult volna. 
Ha egy commit automatikusan az AAA-1-hez került, a felhasználó átteszi az AAA-2-re, majd egy forcepush újra elküldi ugyanazt a sha-t a régi, hibás üzenettel, akkor az illesztő ismét megtalálja az AAA-1-et, nem talál hozzá létező sort (hiszen az már máshová mutat), és létrehoz egy újat, az elem mindkettő task alatt megjelenne. 
Pull requesteknél ez gyakoribb, mert a webhook szerkesztéskor, lezáráskor és mergeléskor is újra lefut.

**Megoldás:**

*Séma* - `AddManualGitLinkFlag` migráció: `IsManuallyLinked` logikai mező a `CommitLink` és a `PrLink` entitáson, `false` alapértékkel. A meglévő sorok mind az illesztőtől származnak, tehát ez a helyes visszamenőleges érték.

Az `Assign*` metódusok igazra állítják. A webhook illesztő ága kihagyja az automatikus illesztést arra a commitra vagy pull requestre, amelyhez tartozik kézzel beállított sor.

A flag jelentése: *ehhez valaki hozzányúlt, ne bíráljuk felül utólag.*

Amit a jelölő NEM tilt: állapot, cím üzenet frissítését. Az a szolgáltató adata, nem illesztési döntés, enélkül egy átrendelt PR örökre nyitva maradna a felületen.

*Felület* - a `TaskDetailModal` git fülén minden kártyára került egy áthelyezés gomb, ami a meglévő `TaskPickerModal`-t nyitja, majd a meglévő API-függvényt hívja. A `CommitCard`-nak már volt `actions` slotja, a `PrCard` most kapott egyet.

Két javítás kellett hozzá:
- A store handlerek mostantól áthelyeznek, nem csak hozzáadnak: egy hivatkozás az adatbázisban egy sor, egy `TaskId`-vel, tehát ha megjelenik az egyik task alatt, a többiről el kell tűnnie. Enélkül az áthelyezés duplikálásnak látszott volna az oldal újratöltéséig.
- A git listák eddig a `task` propból rendereltek, ami nem követi a store-t - a `currentTask` viszont igen, ahogy a címkéknél és a csatolmányoknál is. Enélkül a nyitott részletnézetben semmi nem történt volna az áthelyezés után.

**Tesztek (+5 frontend, +8 integrációs):**
- `ManualLinkTests` - a jelölő beállítása, a forcepush és a szerkesztés utáni védelem, és külön az, hogy az állapot- és üzenetfrissítés TOVÁBBRA IS átmegy. Plusz egy teszt arra, hogy a jelölő nélküli sorokon az újraillesztés változatlanul működik: a védelem csak a kézi döntésekre szól, nem kapcsolja ki a funkciót
- `taskStore.test.ts` - az áthelyezés szemantikája, beleértve azt, hogy az érintetlen taskok objektuma nem íródik újra


### A kapcsolt commitok és pull requestek megtalálhatósága

**Probléma:**
Az átrendelés elkészült, de a *megtalálás* nem. Egy rossz task kulccsal **hibás taskhoz**
kapcsolt commit gyakorlatilag elérhetetlen volt: a git nézet kizárólag a hozzárendeletlen
listákat mutatta, a task részletnézete pedig csak akkor segít, ha már tudod, melyik taskra
ment. Vagyis épp az a forgatókönyv maradt lefedetlen, amiért az átrendelés készült - nem
elhagytuk a task kulcsot, hanem rosszat adtunk meg.

**Megoldás:**

*Backend* - a két `unmatched-*` végpont helyére `GET .../git/commits` és `GET .../git/prs`
lépett, ami a projekt ÖSSZES hivatkozását adja, mindegyiken a task adatával (`TaskId`,
`TaskKey`, `TaskTitle`) és a kézi jelölővel. A task mezők nullozhatók: a hozzárendeletlen
hivatkozás pontosan az, ahol nincs task. A „hozzárendeletlen" fogalom így kliensoldali
szűréssé vált - ugyanaz a feltétel, ami az adatbázisban is. A végpontok száma nem nőtt.

*Felület* - a git nézet két fülre bomlott (Hozzárendeletlen és Kapcsolt). A Kapcsolt fülön
keresés sha, üzenet, szerző, PR-szám és **task kulcs** szerint, minden kártyán a task kulcsa
és egy áthelyezés gomb, ami a meglévő `TaskPickerModal`-t nyitja. Új komponens nem kellett.

**Egy zsákutca, ami tanulságos.** Az első tervváltozat a `taskStore`-ból akarta építeni a
listát - hiszen a hivatkozások már megérkeznek a `TaskResponse`-ban. Ez két okból hibás volt:

1. A store csak a backlog és a nyitott sprintek taskjait tartalmazza (`TaskService`,
   `scope == "initial"`), tehát egy **lezárt sprintben lévő task hivatkozása némán kimaradt
   volna** - pedig épp a régebbi munkákhoz tartozik a legtöbb commit.
2. A `BoardView` **lecseréli** a store-t egyetlen board nyitott taskjaira, tehát a lista
   tartalma attól függött volna, honnan navigált oda a felhasználó.

A végpont mindkettőt a gyökerénél oldja meg: a lekérdezés nem tud sprintről, és nem függ a
kliens állapotától. Erre külön integrációs teszt is van.

**Ami tudatosan kimaradt:** a leválasztás (`TaskId` → `null`). A meglévő `Assign*` végpontok
kötelező `taskId`-t várnak, és a következő webhook esemény úgyis visszakapcsolná - ehhez egy
külön „elutasítva" fogalom kellene.


### Az aláírt feltöltés kikényszerítése: PUT helyett POST policy

**Probléma:** a fenti *Content-type whitelist nem érvényesült* javítás **nem oldotta meg**, amit
állított. A megoldásként rögzített `.WithHeaders(["Content-Type"] = contentType)` hívás a Minio
SDK 7.0.0-ban nem teszi a fejlécet az aláírásba: a kiadott URL-ben `X-Amz-SignedHeaders=host`
áll, a fejléc pedig egy query paraméterként szivárog ki, a .NET típusnév értékével. A tároló
tehát **bármilyen** típust elfogad a presigned PUT-on. Méréssel ellenőrizve: mindhárom eset
(helyes, eltérő, hiányzó `Content-Type`) `200`-at ad. A whitelist a presigned úton továbbra is
csak formalitás volt, a tényleges kikényszerítés egyedül a confirm lépés `StatObject`
összevetésében élt — akkor viszont a fájl már fent van. Ugyanebből következett, hogy a
**méretre sem** volt feltöltéskori korlát (lásd *Tárhely-kimerítés*).

**Megoldás:** aláírt **POST policy** a presigned PUT helyett. A POST policy a feltétellistát
írja alá, és a tároló kikényszeríti. A `PresignedUpload` (URL + űrlapmezők) váltja a puszta
URL-t, a policy pedig három feltételt köt: a kulcsot, a `Content-Type`-ot és a **pontos**
tartalomhosszt (a `PostPolicy.SetContentLength` `content-length-range min=max` feltételt ad, nem
felső korlátot — itt ez a helyes, mert a kliens a méretet előre bejelenti).

Ugyanazon a SeaweedFS 4.46-on mérve, a valódi `S3FileStorageService`-en keresztül:

| Eset | Eredmény |
|---|---|
| egyező típus és méret | `204` |
| eltérő típus (bejelentett `image/png`, küldött `application/x-msdownload`) | **`403`** |
| a bejelentettnél nagyobb fájl | **`400`** |
| a bejelentettnél kisebb fájl | **`400`** |

A fájltípus és a méret így már a feltöltéskor, a tárolóban eldől. A confirm ellenőrzései
**megmaradnak második rétegként**, mert a kikényszerítés a tároló viselkedésén nyugszik, az
pedig csere vagy verzióváltás után némán megváltozhat.

Érintett fájlok: `IFileStorageService` (`GeneratePresignedPutUrlAsync` →
`GeneratePresignedUploadAsync`), új `PresignedUpload`, `S3FileStorageService`,
`PresignedUrlResponseDto` (`PresignedUrl` → `UploadUrl` + `Fields`), `AttachmentService`,
`attachmentApi.ts` (`axios.put` → `FormData` + `axios.post`), `TaskDetailModal.svelte`,
`TeamResources.svelte`.

Két részlet, ami nélkül a feltöltés némán elbukik: a `Content-Type` **űrlapmezőként** utazik
(a policy arra van aláírva, nem a fejlécre), és a `file` mező kötelezően az **utolsó**. A
böngésző felé a `Content-Type` kérésfejlécet nem állítjuk be, mert a multipart boundary-t a
böngészőnek kell generálnia.

**Teszt:** `Storage/PresignedUploadPolicyTests` — saját SeaweedFS konténert indít (adatbázis nem
kell hozzá), és a fenti négy esetet, plusz a feltöltött objektum visszaolvasott típusát és
méretét állítja. Ez az a fajta állítás, amit **nem lehet a kódból olvasva igazolni**: a
viselkedés a tárolóé, nem a miénk.

**Nyitva maradt:** a tárhelykvóta és a bucket lifecycle szabály továbbra is üzemeltetési döntés.
A `presigned_upload:{userId}` rate limit és az induláskor is lefutó cleanup változatlanul kell,
mert a meg nem erősített feltöltés objektuma attól még a tárolóban marad, hogy a típusa és a
mérete helyes.

## Csonkolt pushok észlelése és pótlása

A git szolgáltatók nem küldik el minden push minden commitját. A korlátok a dokumentációban
állnak, de a fogadó oldalon eddig semmi nem jelezte őket: egy 25 commitos GitLab pushból 20
érkezett meg, 5 pedig **némán elveszett** - és ha egy feladatkulcs épp a 21. commit üzenetében
szerepelt, az a kapcsolat soha nem jött létre. Ez rosszabb egy elvesztett valós idejű
értesítésnél: azt a következő betöltés pótolja, ezt semmi.

A terv és az indoklások teljes szövege: `docs/private/TERV-GIT-INTEGRACIO-BOVITES.md`.

**A négy korlát, és ami belőlük kezelhető**

| Korlát | Észlelhető a fogadó oldalról? |
|---|---|
| GitLab: a `commits` tömb csak az első **20** commit; a valódi darabszám a `total_commits_count` | **igen**, egy mező elolvasásával |
| GitHub: a `commits` tömb legfeljebb **2048** elemű | csak **sejthető** (a tömb pontosan a határon áll) |
| GitHub: a **25 MB** feletti payloadot a szolgáltató nem kézbesíti | **nem** - definíció szerint meg sem érkezik |
| GitLab: `push_event_hooks_limit` (alapból **3 ág**) felett nem indul webhook | **nem** |

**Elvégzett munkák**
- **Észlelés és nyilvántartás** - a normalizált `GitPushEvent` megkapta a szolgáltatói
  darabszámot és a push azonosítóit (`before`/`after`/`ref`), a csonkolás eldöntése pedig a
  parserbe került, mert szolgáltatófüggő: GitLabnál TÉNY, GitHubnál csak VALÓSZÍNŰ. A hiányból
  `CommitBackfills` sor keletkezik, újraküldés ellen egyedi indexszel
- **A törölt hozzáférési token visszahozása**, ezúttal **AES-GCM-mel titkosítva**, opcionálisan
  (publikus tárházból token nélkül is olvasható a commitlista). Az üres és a hiányzó token egy
  állapot: egy üres szöveg titkosított alakja érvényes ciphertext lenne
- **Kimenő lekérő réteg** - a rendszer eddig nem indított kimenő hívást. Providerenkénti
  megvalósítás a parserek mintájára, named `HttpClient`-tel, a GitHub ágán lapozással (100-as
  lapok, 10 lap felső határ), a GitLab ágán a `compare_timeout` és a token nélküli 100-as vágás
  figyelésével. A hibák osztályozva: hitelesítési / nem található / átmeneti / végleges
- **Saját telepítésű szolgáltató támogatása** (`InstanceUrl`): a webhook irányban mindegy, hol
  áll a szolgáltató, a pótlásnál viszont nekünk kell tudnunk, kit kérdezzünk
- **Kézi pótlás** - foglalás feltételes `UPDATE`-tel és **lejárattal**, a lekért commitok a
  MEGLÉVŐ illesztő úton mennek át (`ProcessPushEventAsync`), az idempotenciát az adatbázis adja
- **Automatikus kísérlet**, integrációnként bekapcsolható, **pontosan egyszer**: a webhook csak
  várólistára tesz és válaszol, a lekérés háttérfutásból indul
- **Felület** - a git nézet hiányos push listája négy állapottal, és az integrációs kártya
  pótlás-beállításai (kiszolgálócím, token, automatika)
- **Naplózás** kísérletenként, a szintekkel együtt: a hitelesítési hiba és az ismétlődő hiba
  `Error`, mert emberi beavatkozást kér

**Kihagyott elemek (tudatos döntés)**
- **Automatikus ismétlés hiba után.** A tipikus hibaok nem átmeneti (visszavont token,
  átnevezett tárház), egy második hívás nem segít, viszont kvótát éget. Hiba után a felületről
  indítható újra: azt már ember döntötte el, nem egy ciklus
- **A pótlás a webhook kérésében.** A lapozó API-hívás a webhook válaszidejét a szolgáltató
  válaszidejéhez kötné, a lassú webhookot pedig a GitHub és a GitLab is hibásnak jelöli, és
  végül kikapcsolja
- **Megosztott (Redis-es) várólista.** A sort az adatbázisbeli foglalás védi, nem a várólista;
  amelyik példány észlelte a hiányt, ugyanaz pótolja. Az ára kimondva: egy deploy a még le nem
  futott automatikus kísérleteket elveszti, a sor ilyenkor `Pending` marad, és kézzel indítható
- **A PR commitjainak behúzása.** A pull request payload egyáltalán nem tartalmaz commitlistát,
  tehát ez nem hiánypótlás, hanem ÚJ képesség - külön döntés
- **A két észlelhetetlen korlát.** A nem kézbesített payload és az ágkorlát ellen a fogadó
  oldalon nincs mit tenni. Erre nem kód a válasz, hanem kimondás: a git integráció **nem
  garantálja a teljességet**, és ennek a határa nem a mi kódunkban van. Üzemeltetési oldalon a
  szolgáltató saját kézbesítési naplója az egyetlen hely, ahol utólag látszik

### A feltételes UPDATE harmadik előfordulása

**Probléma:**
Ha két ember egyszerre nyomja meg a Pótlás gombot, két lapozó API-hívás indulna ugyanarra az
intervallumra: dupla kvótafogyás és egymásba futó beillesztések. Az ellenőrzés-majd-írás itt nem
elég, mert a kettő között épp a másik kérés írna.

**Megoldás:**
Ugyanaz a minta, amely a projektben már kétszer előállt - a refresh token rotációjánál és a
feltöltés megerősítésénél -, most **harmadszor, egymástól függetlenül**: feltételes `UPDATE`, és
a döntés az érintett sorok számából születik. Nulla sor esetén a hívó `409`-et kap, és **nem
indít kimenő hívást**.

Egy részlet, ami nélkül a megoldás beragad: a foglalásnak **lejárata** van (10 perc). Enélkül
egy megszakadt futás (újraindítás, telepítés) örökre `InProgress` állapotban hagyná a sort, és
senki nem tudná újraindítani - a funkció csendben használhatatlanná válna. Ugyanaz a gondolat,
mint a rotáció türelmi ablakánál, csak ellenkező irányba: ott a friss állapot volt a kivétel,
itt az elévült.

A felületen ez külön állapot („Megszakadt futás"), és a döntést a **szerver** hozza meg a soron
adott `canRun` jelzéssel: a lejárat szerveroldali szabály, egy kliensoldali másolat második
igazságforrás lenne.

### A visszahozott hitelesítő adat

**Probléma:**
Az `Integration.AccessToken` oszlop egyszer már létezett, és tudatosan töröltük
(`RemoveUnusedIntegrationAccessToken`). Az akkori indok: *„Egy sosem használt hitelesítő adat
törlése jobb, mint a titkosítása […] itt viszont nincs mire várni."*

**Megoldás:**
Most lett mire várni: a kimaradt commitok CSAK a szolgáltató API-jából kérhetők le. A döntés
tehát megfordul - de érdemes pontosan látni, hogy **nem a döntés volt hibás, hanem a feltétele
változott meg**. Az eredeti érv a saját feltételén belül helyes volt.

A visszahozás négy helyen járt következménnyel: séma (titkosítva), űrlap, az **adatkezelési
tájékoztató** git sora és a 32. cikkes felsorolása (a „két titok" háromra bővült), valamint az
5. fejezet ugyanerre a felsorolásra épülő szakasza.

**Tesztek (+96 unit, +33 integrációs):**
- `PushTruncationDetectionTests` - a csonkolás észlelése mindkét szolgáltatónál, és külön az,
  hogy az ÉRTELMEZHETETLEN commit (amit a mi parserünk hagyott ki) nem csonkolás
- `GitHubCommitFetcherTests`, `GitLabCommitFetcherTests`, `GitFetchErrorClassifierTests`,
  `GitApiRootTests`, `BackfillQueueTests` - kézi HTTP válaszadóval, Docker és hálózat nélkül;
  a hibaágak (401, 403 kifogyott kvótával, 500, időtúllépés) élesben szándékosan nem
  előállíthatók
- `CommitBackfillRecordingTests`, `IntegrationAccessTokenTests`, `IntegrationInstanceUrlTests`,
  `CommitBackfillRunTests`, `CommitBackfillAutomaticTests` - a nyilvántartás, a titok tárolása
  (a token egyetlen szerializált válaszban sem jelenik meg), a párhuzamos indítás, az elévült
  foglalás, az idempotencia és az „pontosan egyszer" invariáns
- `backfillStore.test.ts`, `validators.test.ts` - a megjelenítendő szövegek: a részleges pótlás
  nem siker, az automatikus kudarc nem a felhasználó mulasztása, és a GitHub hiányát nem
  számmal írjuk le, mert nem ismerjük

**Nyitva maradt:** az üzemeltetési ellenőrzés (`OPERATIONS.md` 8. szakasz) a `Failed` sorokra,
illetve a megjelenítést javító és a statisztikai tervek (a terv 3-6. pontja), amelyek mind a
commitlista teljességét feltételezik - ezért vártak erre a munkára.

## Git View Sprint Overview
Sprint-based task grouping in Git View with associated commits and PRs. Manual commit/PR reassignment between tasks. Sprint selector filter. Built on existing TaskResponse.commitLinks/prLinks - no new backend endpoints required.

**Megjegyzés:** a "Manual commit/PR reassignment between tasks" tétel a Git Webhook fejezetben **elkészült** - lásd *Összekapcsolt commit vagy pull request áthelyezése* és *A kapcsolt commitok és pull requestek megtalálhatósága*. Az áthelyezés a task részletnézetéből ÉS a git nézet Kapcsolt füléből is elérhető, kereséssel együtt.

Ami ebből a fejezetből hátravan: a **sprint szerinti csoportosítás** és a **sprint szűrő**. A "no new backend endpoints required" feltevés menet közben megdőlt: a kapcsolt elemek listájához végpont kellett, mert a `TaskResponse.commitLinks` csak a betöltött taskokat fedi - a lezárt sprintekét nem.

## Git Intelligence – Branches & Insights
Extended Git integration providing branch tracking, developer activity insights, and sprint-level git analytics. All data derived exclusively from incoming webhook payloads - no access token required.

### Tervezett implementáció

#### Branches

**Cél:**
Átlátható képet adni arról melyik branch-en folyik munka és az melyik taskhoz tartozik - anélkül hogy a GitHubon vagy GitLaben kellene keresgélni.

**Új modell: Branch**
Id, ProjectId, IntegrationId, Name, TaskId (null = unmatched), LastPushedBy, LastPushedAt, CreatedAt

**Stale detektálás:**
Lekérdezéskor számított - nem tárolt State mező (Nem a pontos statisztika a lényeg, a PM tudja hogy miért nem volt Kód feltöltve a csapata által, egy figyelem felhívó metrika)
Threshold: LastPushedAt + X nap (projekt szinten konfigurálható)
Alapértelmezett: 5 nap
Stale + task Done státusz -> külön kiemelés ("branch cleanup szükséges")

**Webhook feldolgozás bővítések:**

Push event:
A payload ref mezője alapján branch név kinyerése (refs/heads/ prefix levágása)
TaskKey matching a branch névben (pl. feature/GTP-1-login-fix)
Branch record létrehozás vagy LastPushedAt frissítés

Delete event (új):
ref_type == "branch" -> Branch record soft delete / Deleted state
ref_type == "tag" -> ignorálva
Merged state meghatározása: volt-e merge-elt PR ehhez a branch-hez?

**UI - Git View Branches tab:**

Branch lista: név, kapcsolódó task, utolsó push, fejlesztő
Stale branchek kiemelve (sárga jelzés)
Stale + Done task -> piros jelzés ("cleanup szükséges")
Manuális task-branch összerendelés unmatched brancheknél
Info üzenet: "Csak az integráció bekapcsolása után érkezett push-ok láthatók"
TaskDetailModal: kapcsolódó branchek megjelenítése

**Provider absztrakció (Factory Pattern):**
IGitProvider interface:

ValidateSignature(payload, headers)
GetBranchName(payload)
GetEventType(headers)
ProcessPushEvent(payload)
ProcessPullRequestEvent(payload)
ProcessDeleteEvent(payload)

GitHubProvider : IGitProvider
GitLabProvider : IGitProvider
GitProviderFactory -> provider alapján helyes implementáció
Könnyen bővíthető: Bitbucket, Gitea stb.

---

#### Insights

**Cél:**
Objektív, git aktivitáson alapuló sprint analitika - automatikus, nem manipulálható manuálisan.

**Nincs új modell szükséges:**
CommitLink: TaskId, AuthorName, CommittedAt -> fejlesztői aktivitás
PrLink: TaskId, AuthorName, CreatedAt, MergedAt, State -> PR analitika
Sprint + Task kapcsolat -> sprint szintű szűrés

**InsightsService metódusok:**
GetSprintGitActivityAsync(projectId, sprintId):
- Hány taskhoz érkezett legalább egy commit
- Hány task van nulla git aktivitással (stale taskok)
- Git aktivitás nélküli taskok listája
GetDeveloperActivityAsync(projectId, sprintId):
- Fejlesztőnként commit szám
- Fejlesztőnként érintett taskok száma
- Fejlesztőnként PR szám
GetPrAnalyticsAsync(projectId, sprintId):
- Merged PR-ok átlagos cycle time (CreatedAt -> MergedAt)
- Closed PR-ok száma és aránya (visszautasítási arány)
- Nyitott PR-ok száma
GetSprintSummaryAsync(projectId, sprintId):
- Összes commit a sprintben
- Merged PR-ek száma
- Closed (visszautasított) PR-ek száma
- Legtöbbet commitoló fejlesztő
- Legtöbb aktivitást kapott task
- Stale taskok száma (nyitva + nulla git aktivitás)
- Átlagos PR cycle time
GetMostActiveTasksAsync(projectId, sprintId):
- Legtöbb commitot kapott taskok
- Segít a jövőbeli sprint planning becslésekben

**Sprint összehasonlítás (később - min. 3-4 sprint adat szükséges):**
- PR cycle time trend sprintről sprintre
- Stale task arány változása
- Csapat git aktivitás változása
- Csak akkor jelenik meg ha elegendő historikus adat áll rendelkezésre

**UI - Git View Insights tab:**
Sprint szűrő selector
Fejlesztői szűrő (adott fejlesztő aktivitása)
Megjelenítés:

**Sprint Git Activity kártya** (committal rendelkező vs stale taskok)
- Fejlesztői aktivitás táblázat (commit szám, érintett taskok, PR-ok)
- PR Analytics kártya (cycle time, merged/closed arány)
- Sprint Summary blokk (exportálható/megosztható)
- Stale taskok listája (nyitva + nulla git aktivitás)
- Legtöbb aktivitást kapott taskok listája
---

### Közös technikai megjegyzések

- Minden adat kizárólag webhook payloadokból - access token nem szükséges
- Branch-task matching: TaskKey a branch névben (pl. feature/GTP-1-login)
- "Fejlesztő" azonosítása: commit/PR author mező alapján Opcionálisan összeköthető a saját user rendszerrel
- Insights adatok nem real-time: webhook feldolgozáskor frissülnek
- Stale branch threshold: projekt szinten konfigurálható (alapértelmezett: 5 nap)
- PR cycle time: csak merged PR-oknál számított átlag
- Closed PR-ok visszautasítási arányként külön mutatva
- Sprint összehasonlítás: minimum 3-4 sprint után érhető el

### Implementációs sorrend

- Branch modell + migration
- GitProviderFactory + IGitProvider interface
- GitHubProvider + GitLabProvider implementációk
- Push event bővítés: branch tracking
- Delete event kezelés
- IBranchService + BranchService
- BranchController endpointok
- IInsightsService + InsightsService
- InsightsController endpointok
- Git View Branches tab frontend
- Git View Insights tab frontend
- TaskDetailModal: kapcsolódó branchek
- Sprint összehasonlítás (ha elegendő az adat)

## Multi-Sprint Analytics
Sprint comparison charts after minimum 3-4 sprints of data. PR cycle time trends, stale task ratios, and team git activity over time.

#### Team Workload (Team & Project Improvements fejezetből áthozva)
Az aktív sprint tagonkénti terhelés megjelenítése és a backlog összesített statisztikák halasztva, mivel:
- Completed sprint statisztikák helyesen csak sprint snapshot-tal valósíthatók meg
- A továbbvitt taskok (carried over) nyomon követése backend támogatást igényel
- A Multi-Sprint Analytics fejezet úgyis tervez historikus sprint adatokat