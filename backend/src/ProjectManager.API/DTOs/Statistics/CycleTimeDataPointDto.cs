namespace ProjectManager.API.DTOs.Statistics
{
    /// <summary>
    /// Egy feladat átfutási ideje: az első hozzá kapcsolt commit <b>szerzői dátumától</b> a
    /// pull request összeolvadásáig. A kezdőpont a verziókezelőből jön, és nem azonos a push
    /// időpontjával - lásd <see cref="FirstCommitAt"/>.
    ///
    /// Ez a kimutatás abban különbözik a többi ötől, hogy nem a feladatkezelésből dolgozik,
    /// hanem a <b>tényleges munkavégzésből</b>: a commit időpontja a verziókezelőből jön, az
    /// összeolvadás pedig a szolgáltatótól. Cserébe csak arra a feladatra áll elő, amelyhez
    /// van is commit és összeolvadt pull request.
    ///
    /// A nyers időpontok azért utaznak a számított órák MELLETT, mert a felület az
    /// összeolvadás napja szerint helyezi el a pontokat, az összegzést (középérték, átlag,
    /// leghosszabb) pedig a kliens számolja - ugyanúgy, ahogy a kimutatások egyike sem
    /// tárolódik, hanem lekérdezéskor áll elő.
    /// </summary>
    public class CycleTimeDataPointDto
    {
        public Guid TaskId { get; set; }
        public string TaskKey { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// A feladathoz kapcsolt legkorábbi commit <b>szerzői dátuma</b>, ahogy a verziókezelő
        /// adja (a webhook payload <c>timestamp</c>, illetve a lekérésnél a GitHub
        /// <c>commit.author.date</c> és a GitLab <c>created_at</c> mezője).
        ///
        /// <b>Ez NEM a push időpontja.</b> A szerzői dátum a fejlesztő gépének órája szerint
        /// keletkezik, a commit megírásakor - a tárházba kerülés órákkal vagy napokkal később
        /// is megtörténhet, és ez az idő a mérésben benne van. A dátum emellett átírható (a git
        /// engedi), rebase-t viszont túlél. A push időpontját a rendszer nem tárolja, tehát
        /// utólag nem is rekonstruálható.
        ///
        /// Ha az időbélyeg hiányzik vagy értelmezhetetlen, a feldolgozás ideje kerül be - egy
        /// ilyen sor közel nulla átfutást adna, ezért a mérőszámot középértékkel olvassuk,
        /// nem átlaggal.
        /// </summary>
        public DateTime FirstCommitAt { get; set; }

        /// <summary>A legutóbb összeolvadt pull request összeolvadásának ideje.</summary>
        public DateTime MergedAt { get; set; }

        /// <summary>
        /// A kettő között eltelt idő órában. <b>Lehet negatív</b>, és ez nem hiba: a commit
        /// időbélyege a fejlesztő gépéről jön (a git engedi átírni), és egy commit utólag is
        /// hozzárendelhető egy már összeolvadt pull requesthez. A szűrés ezért a megjelenítés
        /// dolga, nem a lekérdezésé - a lekérdezés nem dönt arról, mit nem mutatunk meg.
        /// </summary>
        public double Hours { get; set; }

        /// <summary>Ahány commit tartozik a feladathoz - a pont méretéhez és a buboréksúgóhoz.</summary>
        public int CommitCount { get; set; }

        /// <summary>Az összeolvadt pull request sorszáma.</summary>
        public int PrNumber { get; set; }
    }
}
