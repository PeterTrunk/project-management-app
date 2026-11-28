namespace ProjectManager.API.Model
{
    public class CommitLink
    {
        public Guid Id { get; set; }
        public Guid? TaskId { get; set; }
        public Guid IntegrationId { get; set; }
        public string CommitSha { get; set; } = string.Empty;
        public string? CommitUrl { get; set; }
        public string Message { get; set; } = string.Empty;
        /// <summary>
        /// A commit szerzőjének e-mail címe, ahogy a verziókezelő tárolja - vagyis a szerző
        /// azonosítója magában a commitban. Az értéket NEM küldjük ki a felületre
        /// (CommitLinkResponseDto): a megjelenítéshez a név elég.
        ///
        /// Miért tároljuk mégis:
        /// - ez az egyetlen megkülönböztető két azonos megjelenített nevű szerző között;
        /// - és ez az egyetlen kulcs, amivel egy commit szerzőjének érintetti kérése
        ///   TELJESÍTHETŐ: ezeknek az embereknek nincs fiókjuk a rendszerben, tehát a
        ///   soraikat máshogy nem lehet megtalálni (lásd OPERATIONS.md, érintetti kérések).
        ///
        /// Amit NEM csinálunk vele: nem kapcsoljuk össze e-mail egyezés alapján a rendszer
        /// felhasználóival. Az e-mail megerősítése ebben a rendszerben nem kötelező, tehát egy
        /// ilyen egyezés nem bizonyít személyazonosságot - megerősítés nélkül bárki
        /// regisztrálhatna egy olyan címmel, amelyhez nem tartozik hozzáférése, és a rendszer
        /// a más commitjait rendelné hozzá. Ez tudatosan elhagyott funkció, nem hiány.
        /// </summary>
        public string AuthorEmail { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public DateTime CommittedAt { get; set; }

        /// <summary>
        /// Igaz, ha ezt a hozzárendelést EMBER állította be, nem az illesztő.
        ///
        /// A jelentése egy mondatban: ehhez valaki hozzányúlt, ne bíráljuk felül. 
        /// A webhook ezért kihagyja az automatikus illesztést arra a commitra / pull requestre, 
        /// amelyhez tartozik kézzel beállított sor - különben egy újabb esemény (forcepush, szerkesztés,merge)
        /// újra megtalálná az eredeti, HIBÁS kulcsot, és a javítás visszacsinálná.
        ///
        /// Az állapot- és üzenetfrissítés viszont továbbra is lefut.
        /// </summary>
        public bool IsManuallyLinked { get; set; }

        public ProjectTask? ProjectTask { get; set; }
        public Integration Integration { get; set; } = null!;
    }
}
