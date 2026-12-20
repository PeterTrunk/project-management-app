import { describe, it, expect } from 'vitest';

/**
 * Őrteszt: komponensben kézi store-feliratkozás csak leiratkozással együtt állhat.
 *
 * A store-ok modul szintűek, tehát túlélik a komponenst. A kézi `store.subscribe(...)` egy
 * leiratkozó függvényt ad vissza, és ha azt senki nem hívja meg, a megszűnt komponens
 * visszahívása a store-ban marad: minden további frissítés lefuttatja. A gyakran létrejövő
 * komponenseknél (feladatkártyák) ez nézetváltásonként halmozódik, a mellékhatásos
 * feliratkozásoknál (SignalR kapcsolat felépítése bejelentkezéskor) pedig egy újbóli
 * bejelentkezés a régi példány visszahívását is elindítja.
 *
 * A `$store` szintaxist a Svelte maga takarítja, azt ez a teszt nem érinti. A kézi alak
 * egyetlen elfogadott formája: `onDestroy(store.subscribe(...))`. Rúnákra épülő állapotnál
 * ez a teendő megszűnne, mert ott nincs feliratkozás - a rendszer jelenleg store-okat használ.
 */
const components = import.meta.glob('/src/**/*.svelte', {
    query: '?raw',
    import: 'default',
    eager: true
}) as Record<string, string>;

/** A kézi feliratkozások, amelyek előtt nem `onDestroy(` áll. */
function unguardedSubscriptions(source: string): string[] {
    return source
        .split('\n')
        .filter(line => /\b[A-Za-z_][A-Za-z0-9_]*\.subscribe\(/.test(line))
        .filter(line => !/onDestroy\(\s*[A-Za-z_][A-Za-z0-9_]*\.subscribe\(/.test(line))
        .map(line => line.trim());
}

describe('komponensek store-feliratkozásai', () => {
    it('a vizsgálat lát komponenseket', () => {
        //Ha a glob üres, minden további állítás üresen igaz lenne
        expect(Object.keys(components).length).toBeGreaterThan(40);
    });

    it('minden kézi feliratkozás le is iratkozik a komponens megszűnésekor', () => {
        const offenders = Object.entries(components)
            .flatMap(([path, source]) =>
                unguardedSubscriptions(source).map(line => `${path}: ${line}`));

        expect(offenders).toEqual([]);
    });

    it('az ellenőrzés a hibás alakot valóban észreveszi', () => {
        expect(unguardedSubscriptions('    teamStore.subscribe(state => {')).toHaveLength(1);
        expect(unguardedSubscriptions('    onDestroy(teamStore.subscribe(state => {')).toHaveLength(0);
    });
});
