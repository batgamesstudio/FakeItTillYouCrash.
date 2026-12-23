namespace FakeItTillYouCrash.MainMenu
{
    /// <summary>
    /// Ana menüdeki "NASIL OYNANIR" rehberinin sayfaları. Her sayfa iki dilde ayrı yazıldı
    /// (Türkçe metin çeviri motorundan geçirilmez, doğrudan Türkçe kaleme alındı).
    /// Gövdede '\n' paragraf ayırır.
    /// </summary>
    public static class TutorialData
    {
        public sealed class Page
        {
            public string Icon;
            public string TitleEn, BodyEn, TodoEn;
            public string TitleTr, BodyTr, TodoTr;

            public string Title { get { return FakeItTillYouCrash.Core.Loc.IsTurkish ? TitleTr : TitleEn; } }
            public string Body { get { return FakeItTillYouCrash.Core.Loc.IsTurkish ? BodyTr : BodyEn; } }
            public string Todo { get { return FakeItTillYouCrash.Core.Loc.IsTurkish ? TodoTr : TodoEn; } }
        }

        // 9x9 simgeler (OS uygulamalarında olmayanlar)
        public const string IconBook  = ".###.###./#...#...#/#.#.#.#.#/#...#...#/#.#.#.#.#/#...#...#/#.#.#.#.#/#...#...#/.###.###.";
        public const string IconChip  = ".#.#.#.#./#########/#.......#/#..###..#/#..#.#..#/#..###..#/#.......#/#########/.#.#.#.#.";
        public const string IconRobot = "....#..../..#####../.#.....#./.#.#.#.#./.#.....#./.#.###.#./..#####../..#...#../.##...##.";
        public const string IconAlert = "..#####../.#.....#./#...#...#/#...#...#/#...#...#/#.......#/#...#...#/.#.....#./..#####..";
        public const string IconFlag  = "#......../######.../#######../########./#######../######.../#......../#......../#........";

        public static readonly Page[] Pages =
        {
            new Page
            {
                Icon = "play",
                TitleEn = "WELCOME, FOUNDER",
                BodyEn = "YOU RUN A TINY TECH STARTUP. YOUR RIVALS ARE BIGGER, RICHER AND FASTER. YOUR JOB: BUILD A REAL PRODUCT, GROW AND SURVIVE.\n" +
                         "THERE ARE FOUR ENDINGS. REACH 80% MARKET SHARE (MONOPOLY) OR SELL TO TITANCORE FOR A HUGE EXIT. RUN OUT OF MONEY AND THE BANK TAKES YOUR COMPUTER (BANKRUPT). PUMP YOUR GROWTH WITH AI CODE AND THE BUBBLE BURSTS.\n" +
                         "EVERY RUN EARNS XP. SPEND IT ON PERKS FOR YOUR NEXT STARTUP.",
                TodoEn = "WIN WITH REAL GROWTH. EVERY SHORTCUT HAS A PRICE.",
                TitleTr = "HOŞ GELDİN, KURUCU",
                BodyTr = "KÜÇÜK BİR TEKNOLOJİ GİRİŞİMİNİN BAŞINDASIN. RAKİPLERİN DAHA BÜYÜK, DAHA ZENGİN VE DAHA HIZLI. GÖREVİN: GERÇEK BİR ÜRÜN YAPMAK, BÜYÜMEK VE AYAKTA KALMAK.\n" +
                         "OYUNUN DÖRT SONU VAR. PAZARIN %80'İNİ ELE GEÇİR (TEKEL) YA DA ŞİRKETİ TITANCORE'A SATIP KÖŞEYİ DÖN. PARAN BİTERSE BANKA BİLGİSAYARINA EL KOYAR (İFLAS). BÜYÜMEYİ AI KODUYLA ŞİŞİRİRSEN BALON PATLAR.\n" +
                         "HER OYUN XP KAZANDIRIR. BU XP'Yİ SONRAKİ GİRİŞİMİN İÇİN AVANTAJLARA HARCARSIN.",
                TodoTr = "GERÇEK BÜYÜMEYLE KAZAN. HER KESTİRMENİN BİR BEDELİ VAR."
            },
            new Page
            {
                Icon = "disk",
                TitleEn = "SET UP YOUR STARTUP",
                BodyEn = "NEW GAME OPENS THE PROJECT SETUP. NAME YOUR STARTUP AND WRITE A ONE-LINE PITCH.\n" +
                         "THEN PICK ONE CARD PER ROW: SECTOR, HARDWARE AND SOFTWARE. THE TAGS ARE NOT JUST FLAVOR. THEY DECIDE THE WORDS IN YOUR PUZZLES, WHICH AUDIENCES LIKE YOUR ADS AND HOW INVESTORS SEE YOU.\n" +
                         "DIFFICULTY: EASY GIVES MORE CASH, SLOWER RIVALS AND FREQUENT TIPS. HARD MEANS LESS CASH, FASTER RIVALS, MORE CRISES AND NO TIPS.",
                TodoEn = "FIRST RUN? PICK EASY OR NORMAL.",
                TitleTr = "GİRİŞİMİNİ KUR",
                BodyTr = "YENİ OYUN, PROJE KURULUMUNU AÇAR. GİRİŞİMİNE BİR AD VER VE TEK CÜMLELİK BİR TANITIM YAZ.\n" +
                         "SONRA HER SATIRDAN BİR KART SEÇ: SEKTÖR, DONANIM VE YAZILIM. BU ETİKETLER SÜS DEĞİL. BULMACALARINDAKİ SÖZCÜKLERİ, REKLAMLARINI HANGİ KİTLENİN SEVECEĞİNİ VE YATIRIMCILARIN SENİ NASIL GÖRECEĞİNİ BELİRLER.\n" +
                         "ZORLUK: EASY DAHA ÇOK PARA, DAHA YAVAŞ RAKİP VE SIK İPUCU VERİR. HARD İSE AZ PARA, HIZLI RAKİP, DAHA ÇOK KRİZ DEMEK VE İPUCU YOK.",
                TodoTr = "İLK OYUNUN MU? EASY YA DA NORMAL SEÇ."
            },
            new Page
            {
                Icon = "term",
                TitleEn = "THE OFFICE AND CONTROLS",
                BodyEn = "TIME PASSES IN WEEKS. EVERY WEEK YOU EARN FROM YOUR USERS AND PAY FOR STAFF, SERVERS AND ADS. THE TOP BAR SHOWS THE WEEK, YOUR CASH, USERS AND STABILITY.\n" +
                         "KEYS: C COMPUTER, W WORKBENCH, SPACE PAUSE, 1-3 SPEED, ESC MENU. WHEN SOMETHING NEEDS YOU: E DECISION, P INVESTOR PITCH, O TITANCORE OFFER, T TALK TO STAFF. YOU CAN ALSO CLICK THINGS IN THE OFFICE.\n" +
                         "SAVE & MAIN MENU KEEPS YOUR RUN. CONTINUE PICKS IT UP AGAIN.",
                TodoEn = "PAUSE WITH SPACE WHENEVER YOU NEED TIME TO THINK.",
                TitleTr = "OFİS VE KONTROLLER",
                BodyTr = "ZAMAN HAFTA HAFTA İLERLER. HER HAFTA KULLANICILARINDAN PARA KAZANIR; MAAŞ, SUNUCU VE REKLAM PARASI ÖDERSİN. ÜST ÇUBUKTA HAFTA, NAKİT, KULLANICI VE DENGE (KARARLILIK) GÖRÜNÜR.\n" +
                         "TUŞLAR: C BİLGİSAYAR, W TEZGAH, BOŞLUK DURAKLAT, 1-3 HIZ, ESC MENÜ. BİR ŞEY SENİ BEKLERKEN: E KARAR, P YATIRIMCI SUNUMU, O TITANCORE TEKLİFİ, T ÇALIŞANLA KONUŞ. OFİSTEKİ EŞYALARA TIKLAYARAK DA AÇABİLİRSİN.\n" +
                         "KAYDET VE ANA MENÜ OYUNUNU SAKLAR. DEVAM ET KALDIĞIN YERDEN SÜRDÜRÜR.",
                TodoTr = "DÜŞÜNMEK İÇİN ZAMANA İHTİYACIN OLDUĞUNDA BOŞLUKLA DURAKLAT."
            },
            new Page
            {
                Icon = "chip",
                TitleEn = "BUILD YOUR PRODUCT",
                BodyEn = "YOUR PRODUCT GROWS ONE R&D MODULE AT A TIME. EACH MODULE NEEDS TWO PUZZLES.\n" +
                         "CIRCUIT (W): DRAG FROM A PIN TO ITS TWIN OF THE SAME COLOR. WIRES CANNOT CROSS. RIGHT-CLICK CUTS A WIRE.\n" +
                         "CODE (C, THEN CODE): FILL EVERY BLANK WITH A BLOCK AND RUN THE TESTS. EVERY ROW MUST PASS. THE FIRST COMMENT SAYS WHAT THE CODE SHOULD DO.\n" +
                         "A SHIPPED MODULE GIVES +1 FEATURE AND SOME STABILITY. EVERY 5TH MODULE IS A MAJOR RELEASE (V2.0, V3.0...): HARDER, BUT +3 FEATURES AND A WAVE OF USERS.",
                TodoEn = "STUCK ON A SYMBOL? OPEN CODEPEDIA ON THE COMPUTER.",
                TitleTr = "ÜRÜNÜNÜ GELİŞTİR",
                BodyTr = "ÜRÜNÜN AR-GE MODÜLLERİYLE, BİRER BİRER BÜYÜR. HER MODÜL İKİ BULMACA İSTER.\n" +
                         "DEVRE (W): BİR PİNDEN AYNI RENKTEKİ İKİZİNE SÜRÜKLE. KABLOLAR KESİŞEMEZ. SAĞ TIK KABLOYU KESER.\n" +
                         "KOD (C, SONRA KOD): HER BOŞLUĞU BİR BLOKLA DOLDUR VE TESTLERİ ÇALIŞTIR. HER SATIR GEÇMELİ. İLK YORUM SATIRI KODUN NE YAPMASI GEREKTİĞİNİ SÖYLER.\n" +
                         "ÇIKAN HER MODÜL +1 ÖZELLİK VE BİRAZ KARARLILIK VERİR. HER 5. MODÜL BÜYÜK SÜRÜMDÜR (V2.0, V3.0...): DAHA ZORDUR AMA +3 ÖZELLİK VE BİR KULLANICI DALGASI GETİRİR.",
                TodoTr = "BİR SEMBOLDE TAKILDIN MI? BİLGİSAYARDAN CODEPEDIA'YI AÇ."
            },
            new Page
            {
                Icon = "robot",
                TitleEn = "AI ASSIST AND TECH DEBT",
                BodyEn = "EVERY PUZZLE HAS AN AI ASSIST BUTTON. IT SOLVES THE PUZZLE IN SECONDS. VERY TEMPTING.\n" +
                         "BUT AI CODE QUIETLY ADDS TECH DEBT. DEBT CAUSES SERVER CRASHES AND DRAGS STABILITY DOWN. IF YOUR GROWTH IS BUILT ON IT, ONE DATA LEAK ENDS THE GAME: THE BUBBLE BURSTS.\n" +
                         "SOLVE MOST PUZZLES YOURSELF. SECURITY STAFF CAN CLEAN UP OLD DEBT.",
                TodoEn = "USE AI ONLY WHEN YOU REALLY HAVE TO.",
                TitleTr = "AI YARDIMI VE TEKNİK BORÇ",
                BodyTr = "HER BULMACADA BİR AI YARDIMI DÜĞMESİ VAR. BULMACAYI SANİYELER İÇİNDE ÇÖZER. ÇOK CAZİP.\n" +
                         "AMA AI KODU SESSİZCE TEKNİK BORÇ BİRİKTİRİR. BORÇ SUNUCULARI ÇÖKERTİR VE KARARLILIĞI DÜŞÜRÜR. BÜYÜMEN BUNUN ÜSTÜNE KURULUYSA TEK BİR VERİ SIZINTISI OYUNU BİTİRİR: BALON PATLAR.\n" +
                         "BULMACALARIN ÇOĞUNU KENDİN ÇÖZ. BİRİKMİŞ BORCU GÜVENLİKÇİLER TEMİZLEYEBİLİR.",
                TodoTr = "AI'YI SADECE GERÇEKTEN MECBUR KALINCA KULLAN."
            },
            new Page
            {
                Icon = "docs",
                TitleEn = "SERVER CRASHES",
                BodyEn = "SOMETIMES YOUR SERVERS GO DOWN WITH AN ERROR CODE, FOR EXAMPLE ERR_503. WHILE THEY ARE DOWN, YOU LOSE USERS EVERY DAY.\n" +
                         "OPEN DEVDOCS ON THE COMPUTER AND TYPE THE CODE. READ THE ARTICLE AND MEMORIZE THE PATCH STEPS. WHEN YOU START THE PATCH THE STEPS HIDE, AND YOU MUST PICK THEM IN THE RIGHT ORDER BEFORE TIME RUNS OUT.\n" +
                         "LOW STABILITY AND TECH DEBT MAKE CRASHES MORE COMMON.",
                TodoEn = "FIX CRASHES FAST. NEVER ADVERTISE WHILE SERVERS ARE DOWN.",
                TitleTr = "SUNUCU ÇÖKMELERİ",
                BodyTr = "ARADA BİR SUNUCULARIN BİR HATA KODUYLA ÇÖKER, ÖRNEĞİN ERR_503. ÇÖKÜK KALDIKLARI HER GÜN KULLANICI KAYBEDERSİN.\n" +
                         "BİLGİSAYARDA DEVDOCS'U AÇ VE KODU YAZ. MAKALEYİ OKU VE YAMA ADIMLARINI EZBERLE. YAMAYI BAŞLATINCA ADIMLAR GİZLENİR; SÜRE BİTMEDEN ONLARI DOĞRU SIRAYLA SEÇMELİSİN.\n" +
                         "DÜŞÜK KARARLILIK VE TEKNİK BORÇ ÇÖKMELERİ SIKLAŞTIRIR.",
                TodoTr = "ÇÖKMELERİ HIZLI GİDER. SUNUCULAR ÇÖKÜKKEN ASLA REKLAM VERME."
            },
            new Page
            {
                Icon = "feedr",
                TitleEn = "MARKETING",
                BodyEn = "OPEN FEEDR TO RUN AD CAMPAIGNS. PICK A BUDGET, A PLATFORM AND AN AUDIENCE. THE FORECAST SHOWS AUDIENCE FIT AND BACKLASH RISK. NEW USERS ARRIVE AT THE END OF THE WEEK.\n" +
                         "ADVERTISING A BUGGY PRODUCT BACKFIRES: USERS LEAVE AND YOUR SENTIMENT (REPUTATION) DROPS. GOOD CAMPAIGNS RAISE IT, AND HIGH SENTIMENT BRINGS FREE ORGANIC USERS.\n" +
                         "WHEN A RIVAL CRASHES, FEEDR OFFERS AN OPPORTUNITY AD: HALF PRICE, AND IT STEALS THEIR USERS.",
                TodoEn = "CHOOSE AN AUDIENCE THAT FITS YOUR SECTOR. KEEP STABILITY HIGH.",
                TitleTr = "PAZARLAMA",
                BodyTr = "REKLAM KAMPANYASI İÇİN FEEDR'I AÇ. BÜTÇE, PLATFORM VE KİTLE SEÇ. TAHMİN EKRANI KİTLE UYUMUNU VE TERS TEPME RİSKİNİ GÖSTERİR. YENİ KULLANICILAR HAFTA SONUNDA GELİR.\n" +
                         "HATALI ÜRÜNÜN REKLAMI TERS TEPER: KULLANICILAR GİDER, İTİBARIN DÜŞER. İYİ KAMPANYALAR İTİBARI ARTIRIR; YÜKSEK İTİBAR DA BEDAVA ORGANİK KULLANICI GETİRİR.\n" +
                         "BİR RAKİP ÇÖKTÜĞÜNDE FEEDR FIRSAT REKLAMI SUNAR: YARI FİYATINA, ÜSTELİK O RAKİBİN KULLANICILARINI KAPAR.",
                TodoTr = "SEKTÖRÜNE UYAN KİTLEYİ SEÇ, KARARLILIĞI YÜKSEK TUT."
            },
            new Page
            {
                Icon = "market",
                TitleEn = "THE MARKET AND RIVALS",
                BodyEn = "THE MARKET IS A FIXED POOL OF USERS. YOUR PRODUCT SCORE IS FEATURES X STABILITY, AND EVERY WEEK USERS MOVE FROM WEAKER PRODUCTS TO STRONGER ONES. THE MARKET APP SHOWS WHO TO BEAT NEXT.\n" +
                         "FOUR RIVALS START WITH YOU. AROUND WEEK 32 A FIFTH ONE, NOVA LABS, JOINS WITH BIG MONEY. TITANCORE IS THE FINAL BOSS.\n" +
                         "A RIVAL UNDER 5% SHARE OR DEEP IN DEBT IS NEAR BANKRUPTCY. BUY IT IN THE DEALS APP WITHIN 4 WEEKS TO TAKE MOST OF ITS USERS, OR TITANCORE WILL.",
                TodoEn = "BEAT ONE RIVAL'S SCORE AT A TIME.",
                TitleTr = "PAZAR VE RAKİPLER",
                BodyTr = "PAZAR SABİT BİR KULLANICI HAVUZUDUR. ÜRÜN PUANIN ÖZELLİK X KARARLILIK'TIR; HER HAFTA KULLANICILAR ZAYIF ÜRÜNLERDEN GÜÇLÜ OLANLARA GEÇER. SIRADAKİ HEDEFİNİ PAZAR UYGULAMASI GÖSTERİR.\n" +
                         "DÖRT RAKİPLE BAŞLARSIN. 32. HAFTA CİVARINDA BEŞİNCİSİ, NOVA LABS, BOL PARAYLA PAZARA GİRER. TITANCORE SON BOSS'TUR.\n" +
                         "PAYI %5'İN ALTINA DÜŞEN YA DA BORCA BATAN RAKİP İFLASIN EŞİĞİNDEDİR. 4 HAFTA İÇİNDE DEALS'TAN SATIN AL VE KULLANICILARININ ÇOĞUNU AL; YOKSA ONU TITANCORE YUTAR.",
                TodoTr = "RAKİPLERİ TEK TEK GEÇ: ÖNCE EN YAKINDAKİNİ."
            },
            new Page
            {
                Icon = "bank",
                TitleEn = "MONEY AND INVESTORS",
                BodyEn = "THE BANK APP SHOWS YOUR CASH, CREDIT AND RUNWAY (HOW MANY WEEKS YOUR MONEY LASTS). YOU CAN DIP BELOW ZERO UP TO YOUR CREDIT LIMIT. PAST IT, THE BANK REPOSSESSES OFFICE ITEMS ONE BY ONE. LOSE THE MAIN COMPUTER AND IT IS GAME OVER.\n" +
                         "ECONOMIC CRISES CUT REVENUE AND DOUBLE INTEREST FOR A FEW WEEKS.\n" +
                         "AS YOU GROW, INVESTORS CALL (PRESS P): SEED, SERIES A, B, C AND THE IPO. ANSWER THEIR QUESTIONS WITH EVIDENCE CARDS. A CARD THAT MATCHES THE TOPIC GETS +3. WIN 2 QUESTIONS TO TAKE THE MONEY.",
                TodoEn = "WATCH YOUR RUNWAY. WHEN IT TURNS RED, CUT COSTS.",
                TitleTr = "PARA VE YATIRIMCILAR",
                BodyTr = "BANKA UYGULAMASI NAKDİNİ, KREDİNİ VE PİSTİNİ (PARANIN KAÇ HAFTA YETECEĞİNİ) GÖSTERİR. KREDİ LİMİTİNE KADAR EKSİYE DÜŞEBİLİRSİN. LİMİTİ AŞARSAN BANKA OFİS EŞYALARINI TEK TEK HACZEDER. ANA BİLGİSAYARI DA KAYBEDERSEN OYUN BİTER.\n" +
                         "EKONOMİK KRİZLER BİRKAÇ HAFTA BOYUNCA GELİRİ DÜŞÜRÜR VE FAİZİ İKİYE KATLAR.\n" +
                         "BÜYÜDÜKÇE YATIRIMCILAR ARAR (P'YE BAS): TOHUM, A, B, C SERİSİ VE HALKA ARZ. SORULARINI KANIT KARTLARIYLA CEVAPLA. KONUYA UYAN KART +3 ALIR. PARAYI ALMAK İÇİN 2 SORU KAZAN.",
                TodoTr = "PİSTİNİ TAKİP ET. KIRMIZIYA DÖNERSE GİDERLERİ KIS."
            },
            new Page
            {
                Icon = "team",
                TitleEn = "TEAM AND DECISIONS",
                BodyEn = "HIRE STAFF IN THE TEAM APP. ENGINEERS SHIP SMALL FEATURES ON THEIR OWN, MARKETERS BRING USERS AND BOOST ADS, SECURITY CLEANS TECH DEBT AND PREVENTS CRASHES. EVERYONE COSTS A WEEKLY SALARY.\n" +
                         "CLICK SOMEONE IN THE OFFICE (OR PRESS T) TO TALK, BUY A COFFEE, GIVE A BONUS, THROW A PARTY OR USE THEIR SKILL. LOW MORALE SLOWS THEM DOWN, THEN THEY QUIT.\n" +
                         "RANDOM EVENTS ASK FOR A DECISION (PRESS E). WAIT 3 WEEKS AND THE SECOND OPTION IS CHOSEN FOR YOU.",
                TodoEn = "HIRE ONLY WHEN YOU ARE PROFITABLE.",
                TitleTr = "EKİP VE KARARLAR",
                BodyTr = "TEAM UYGULAMASINDAN İŞE ALIM YAP. MÜHENDİSLER KENDİ BAŞLARINA KÜÇÜK ÖZELLİKLER ÇIKARIR, PAZARLAMACILAR KULLANICI GETİRİP REKLAMI GÜÇLENDİRİR, GÜVENLİKÇİLER TEKNİK BORCU TEMİZLEYİP ÇÖKMELERİ ÖNLER. HERKESİN HAFTALIK BİR MAAŞI VAR.\n" +
                         "OFİSTE BİRİNE TIKLA (YA DA T'YE BAS): KONUŞ, KAHVE ISMARLA, PRİM VER, PARTİ YAP YA DA YETENEĞİNİ KULLAN. MORALİ DÜŞEN ÇALIŞAN YAVAŞLAR, SONRA İSTİFA EDER.\n" +
                         "RASTGELE OLAYLAR SENDEN KARAR İSTER (E'YE BAS). 3 HAFTA BEKLERSEN İKİNCİ SEÇENEK SENİN YERİNE SEÇİLİR.",
                TodoTr = "SADECE KÂRDAYKEN İŞE AL."
            },
            new Page
            {
                Icon = "flag",
                TitleEn = "YOUR FIRST WEEKS",
                BodyEn = "1. SOLDER THE CIRCUIT (W), WRITE THE CODE (C), SHIP MODULE 1.\n" +
                         "2. KEEP SHIPPING. SCORE = FEATURES X STABILITY.\n" +
                         "3. ONCE STABILITY IS HIGH, RUN A SMALL AD IN FEEDR.\n" +
                         "4. CHECK THE BANK APP EVERY FEW WEEKS AND KEEP SOME RUNWAY.\n" +
                         "5. WHEN INVESTORS CALL, PITCH WITH CARDS THAT MATCH THE TOPIC.\n" +
                         "6. ONCE PROFITABLE, HIRE AN ENGINEER. LATER, BUY WEAK RIVALS.\n" +
                         "ON EASY AND NORMAL AN ADVISOR GIVES TIPS AS YOU PLAY.",
                TodoEn = "GOOD LUCK. FAKE IT... BUT NOT TOO MUCH.",
                TitleTr = "İLK HAFTALARIN",
                BodyTr = "1. DEVREYİ LEHİMLE (W), KODU YAZ (C) VE İLK MODÜLÜNÜ ÇIKAR.\n" +
                         "2. ÇIKARMAYA DEVAM ET. PUAN = ÖZELLİK X KARARLILIK.\n" +
                         "3. KARARLILIK YÜKSELİNCE FEEDR'DA KÜÇÜK BİR REKLAM VER.\n" +
                         "4. BİRKAÇ HAFTADA BİR BANKAYA BAK, PİSTİNDE HEP PAY BIRAK.\n" +
                         "5. YATIRIMCILAR ARAYINCA KONUYA UYAN KARTLARLA SUNUM YAP.\n" +
                         "6. KÂRA GEÇİNCE MÜHENDİS AL, SONRA ZAYIF RAKİPLERİ SATIN AL.\n" +
                         "EASY VE NORMAL'DE OYNARKEN BİR DANIŞMAN SANA İPUCU VERİR.",
                TodoTr = "BOL ŞANS. ROL YAP... AMA ÇOK DA ABARTMA."
            }
        };
    }
}
