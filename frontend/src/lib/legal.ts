/**
 * A jogi dokumentumok verziója. Dátum alapú, hogy emberi szemmel is olvasható legyen.
 *
 * FONTOS: ezt az értéket a backend `TermsVersion` táblája is tárolja, 
 * és a regisztrációkor rögzített elfogadás erre a verzióra mutat. 
 * Ha a dokumentumok érdemben változnak, itt is és a backend seedben is új verziót kell felvenni:
 * különben a felhasználók elfogadása egy olyan szövegre hivatkozna, amit már senki nem lát.
 */
export const LEGAL_VERSION = '2026-09-09';
/** A dokumentumok hatálybalépésének napja, megjelenítésre. */
export const LEGAL_EFFECTIVE_DATE = '2026. szeptember 9.';

/**
 * Az adatkezelő azonosító adatai környezeti változóból jönnek, hogy a repóba ne kerüljön bele
 * senkinek a neve és címe. Így egy szakdolgozatot értékelő oktató a saját adataival futtathatja,
 * a git történet pedig nem őriz meg személyes adatot.
 *
 * FONTOS: a VITE_* változók build időben beépülnek a bundle-be, tehát NEM titkok - és nem is
 * annak szánjuk őket. Az adatkezelő azonosíthatósága jogszabályi követelmény (GDPR 13. cikk),
 * a közzétett oldalon ezeknek látszaniuk KELL. A cél kizárólag a repó tisztán tartása.
 */
const PLACEHOLDER_PREFIX = '[KITÖLTENDŐ';

function legalValue(value: string | undefined, label: string): string {
    //Hiányzó érték esetén a feltűnő helyőrző marad: egy láthatóan hiányos dokumentum jobb,
    //mint egy csendben üres mező, amit senki nem vesz észre.
    return value?.trim() ? value.trim() : `${PLACEHOLDER_PREFIX}: ${label}]`;
}

/** Igaz, ha az érték kitöltetlen - a felület ilyenkor kiemeli. */
export function isPlaceholder(value: string): boolean {
    return value.startsWith(PLACEHOLDER_PREFIX);
}

export const LEGAL_CONTROLLER_NAME = legalValue(
    import.meta.env.VITE_LEGAL_CONTROLLER_NAME, 'adatkezelő neve');

/**
 * Az adatkezelő levelezési címe, vagy null. Opcionális: a GDPR 13. cikk (1) a) pontja az
 * adatkezelő kilétét és elérhetőségét kéri, amit a név és a kötelező e-mail cím megad. Hiányában
 * a sor kimarad, nem helyőrző jelenik meg.
 */
export const LEGAL_CONTROLLER_ADDRESS: string | null =
    import.meta.env.VITE_LEGAL_CONTROLLER_ADDRESS?.trim() || null;

export const LEGAL_CONTACT_EMAIL = legalValue(
    import.meta.env.VITE_LEGAL_CONTACT_EMAIL, 'kapcsolattartási e-mail cím');

export const LEGAL_HOSTING_PROVIDER = legalValue(
    import.meta.env.VITE_LEGAL_HOSTING_PROVIDER, 'tárhelyszolgáltató neve és címe');

/**
 * A kéréseket a szolgáltatás előtt továbbító szolgáltató (például Cloudflare), vagy null.
 *
 * A tárhelyszolgáltatóval ellentétben OPCIONÁLIS: telepítésfüggő, és egy közvetlenül
 * elérhető telepítésben nincs ilyen. Ezért hiányában nem helyőrző jelenik meg, hanem a sor
 * kimarad - és vele együtt a tájékoztató EGT-n kívüli áthaladásra vonatkozó mondata is.
 */
export const LEGAL_PROXY_PROVIDER: string | null =
    import.meta.env.VITE_LEGAL_PROXY_PROVIDER?.trim() || null;

/**
 * A biztonsági mentéseket tároló külső szolgáltató (például Backblaze B2), vagy null.
 *
 * A mentés nem az alkalmazás része, hanem az üzemeltetésé (a telepítő platform készíti), ezért
 * a szolgáltatója telepítésfüggő. Hiányában a sor kimarad az adatfeldolgozók közül; a mentés
 * TÉNYE és megőrzési ideje viszont a tájékoztatóban marad, mert az üzemeltetési ígéret.
 */
export const LEGAL_BACKUP_PROVIDER: string | null =
    import.meta.env.VITE_LEGAL_BACKUP_PROVIDER?.trim() || null;

/** A mentések helye. Csak megadott szolgáltató mellett kötelező, akkor helyőrző jelzi a hiányát. */
export const LEGAL_BACKUP_LOCATION = legalValue(
    import.meta.env.VITE_LEGAL_BACKUP_LOCATION, 'a mentések helye');

/**
 * A mentés szolgáltatójára vonatkozó megjegyzés (kulcskezelés, anyavállalat, adatfeldolgozói
 * szerződés), vagy null. Szolgáltatófüggő állítás, amely nem általánosítható - ezért a telepítés
 * adja meg, és csak megadott szolgáltató mellett jelenik meg.
 */
export const LEGAL_BACKUP_NOTE: string | null =
    import.meta.env.VITE_LEGAL_BACKUP_NOTE?.trim() || null;
