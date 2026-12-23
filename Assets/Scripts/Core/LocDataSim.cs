using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FakeItTillYouCrash.Core
{
    /// <summary>Türkçe çeviriler: haftalık haberler, FEEDR gönderileri, rakipler, arızalar, Ar-Ge mesajları.</summary>
    public static partial class LocData
    {
        /// <summary>Öncelikli kalıp: listenin başına eklenir (uzun ve özel cümleler, genel kalıplardan önce denenir).</summary>
        static void PF(string regex, string tr)
        {
            _p.Insert(0, new KeyValuePair<Regex, string>(new Regex("^" + regex + "$", RegexOptions.CultureInvariant), tr));
        }

        static partial void AddSim()
        {
            // ---------------------------------------------------------------- pazar tablosu
            // "YOU" tek başına çevrilmez (oyun adındaki YOU bozulur); pazar tablosu kendi seçer
            E("MARKET:", "PAZAR:");
            E("YOUR STARTUP", "GİRİŞİMİN");
            E("SERVERS DOWN!", "SUNUCULAR ÇÖKTÜ!");
            E("ACQUIRED BY YOU", "SENİN OLDU");
            E("NEAR BANKRUPTCY", "İFLASIN EŞİĞİNDE");
            E("UNCLAIMED", "SAHİPSİZ");
            E("UP FOR GRABS", "KAPAN KAPANA");
            E("SHIPS FAST, LOW CASH", "HIZLI ÇIKARIR, PARASI AZ");
            E("BIG ADS, AI-BLOATED CODE", "DEV REKLAM, AI ŞİŞİRMESİ KOD");
            E("RICH BUT SLOW", "ZENGİN AMA YAVAŞ");
            E("VC-FUNDED COPYCAT", "SERMAYELİ TAKLİTÇİ");
            E("TECH GIANT (FINAL BOSS)", "DEV ŞİRKET (SON BOSS)");

            // ---------------------------------------------------------------- haftalık haberler
            PF(@"NEW RIVAL! (.+) ENTERS THE MARKET WITH (\S+) OF VC MONEY\.", "YENİ RAKİP! {=1}, {2} GİRİŞİM SERMAYESİYLE PAZARA GİRDİ.");
            PF(@"(.+) SERVERS CRASHED! RUN AN OPPORTUNITY AD IN FEEDR\.", "{=1} SUNUCULARI ÇÖKTÜ! FEEDR'DA FIRSAT REKLAMI VER.");
            PF(@"(.+) IS NEAR BANKRUPTCY! BUY IT IN DEALS BEFORE TITANCORE DOES\.", "{=1} İFLASIN EŞİĞİNDE! TITANCORE'DAN ÖNCE DEALS'TAN SATIN AL.");
            PF(@"(\S+) BOUGHT (.+)\. IT JUST GOT STRONGER\.", "{=1}, {=2} ŞİRKETİNİ SATIN ALDI. DAHA DA GÜÇLENDİ.");
            PF(@"(.+) WENT BANKRUPT\. ITS USERS ARE UP FOR GRABS!", "{=1} İFLAS ETTİ. KULLANICILARI KAPAN KAPANA!");
            PF(@"ACQUIRED (.+): \+(\S+) USERS, \+(\d+) FEATURES?", "{=1} SATIN ALINDI: +{2} KULLANICI, +{3} ÖZELLİK");
            PF(@"(.+) WANTS A MEETING! (.+): (\S+) ON THE TABLE\.", "{=1} GÖRÜŞMEK İSTİYOR! {2}: MASADA {3} VAR.");
            E("THE ECONOMIC CRISIS IS OVER. REVENUE AND INTEREST BACK TO NORMAL.", "EKONOMİK KRİZ BİTTİ. GELİR VE FAİZ NORMALE DÖNDÜ.");
            PF(@"ECONOMIC CRISIS! REVENUE -40% AND INTEREST X2 FOR (\d+) WEEKS\.", "EKONOMİK KRİZ! {1} HAFTA BOYUNCA GELİR -%40, FAİZ X2.");
            PF(@"FINAL NOTICE: YOU ARE OVER YOUR CREDIT LIMIT\. NEXT WEEK THEY TAKE THE (.+)\.", "SON UYARI: KREDİ LİMİTİNİ AŞTIN. GELECEK HAFTA ALINACAK: {1}.");
            PF(@"REPOSSESSED: (.+) \(\+(\S+) TOWARDS YOUR DEBT\)\.", "HACZEDİLDİ: {1} (BORCUNA +{2}).");
            PF(@"REPOSSESSED: (.+)\.", "HACZEDİLDİ: {1}.");
            E("OFFICE", "OFİS");
            PF(@"TITANCORE OFFERS (\S+) TO BUY YOUR COMPANY! PRESS O TO DECIDE\.", "TITANCORE ŞİRKETİNE {1} TEKLİF EDİYOR! KARAR İÇİN O'YA BAS.");
            PF(@"IPO WON! YOU ARE PUBLIC\. \+(\S+), REVENUE \+15%", "HALKA ARZ BAŞARILI! ARTIK HALKA AÇIKSIN. +{1}, GELİR +%15");
            PF(@"(.+) WON! \+(\S+)", "{1} KAZANILDI! +{2}");
            PF(@"(.+) LOST\. (.+) TOOK THE MONEY\.", "{1} KAYBEDİLDİ. PARAYI {=2} ALDI.");

            // ---------------------------------------------------------------- Ar-Ge
            PF(@"V(\d+)\.0 LAUNCHED! \+(\d+) FEATURES, HYPE \+ NEW USERS", "V{1}.0 ÇIKTI! +{2} ÖZELLİK, HEYECAN + YENİ KULLANICI");
            PF(@"MODULE SHIPPED: (.+)  \+1 FEATURE", "MODÜL ÇIKTI: {=1}  +1 ÖZELLİK");
            P(@"V(\d+)\.0 MAJOR RELEASE", "V{1}.0 BÜYÜK SÜRÜM");
            E("LGTM! SHIPPING IT.", "LGTM! YAYINLIYORUM.");
            E("CONFIDENCE: 99.7%", "GÜVEN: %99.7");
            E("I TESTED IT IN MY HEAD.", "KAFAMDA TEST ETTİM.");
            E("WORKS ON MY MACHINE.", "BENİM MAKİNEDE ÇALIŞIYOR.");
            E("NO ISSUES FOUND. PROBABLY.", "SORUN BULUNAMADI. MUHTEMELEN.");
            E("OPTIMIZED. DO NOT LOOK INSIDE.", "OPTİMİZE EDİLDİ. İÇİNE BAKMA.");

            // ---------------------------------------------------------------- arızalar (DevDocs)
            E("MEMORY LEAK", "BELLEK SIZINTISI");
            E("A PROCESS KEEPS GRABBING MEMORY AND NEVER GIVES IT BACK UNTIL THE SERVER CHOKES.", "BİR SÜREÇ SUNUCU TIKANANA KADAR BELLEK KAPIYOR VE HİÇ GERİ VERMİYOR.");
            E("FLUSH CACHE", "ÖNBELLEĞİ BOŞALT");
            E("RESTART WORKER", "WORKER'I YENİDEN BAŞLAT");
            E("PATCH ALLOCATOR", "AYIRICIYI YAMALA");
            E("ADD MORE RAM", "DAHA ÇOK RAM TAK");
            E("FORMAT DISK", "DİSKİ BİÇİMLENDİR");
            E("BLAME INTERN", "STAJYERİ SUÇLA");
            E("POWER SURGE", "VOLTAJ DALGALANMASI");
            E("A POWER SPIKE HIT THE BOARD. PARTS ARE RESETTING OVER AND OVER.", "KARTA AŞIRI GERİLİM GELDİ. PARÇALAR SÜREKLİ YENİDEN BAŞLIYOR.");
            E("CUT POWER", "GÜCÜ KES");
            E("SWAP REGULATOR", "REGÜLATÖRÜ DEĞİŞTİR");
            E("RESEAT CHIP", "ÇİPİ YENİDEN TAK");
            E("TURN IT UP", "GÜCÜ ARTIR");
            E("TAPE IT", "BANTLA GEÇ");
            E("UNPLUG ROUTER", "MODEMİ ÇEK");
            E("API TIMEOUT", "API ZAMAN AŞIMI");
            E("THE CLOUD API IS TOO SLOW TO ANSWER. REQUESTS PILE UP AND FAIL.", "BULUT API'Sİ ÇOK YAVAŞ CEVAP VERİYOR. İSTEKLER YIĞILIP BAŞARISIZ OLUYOR.");
            E("SCALE SERVERS", "SUNUCULARI ÖLÇEKLE");
            E("RAISE TIMEOUT", "SÜRE SINIRINI ARTIR");
            E("RETRY QUEUE", "TEKRAR KUYRUĞU");
            E("DELETE LOGS", "KAYITLARI SİL");
            E("TWEET SORRY", "ÖZÜR TWEETLE");
            E("RESTART WIFI", "WIFI'YI KAPA AÇ");
            E("SENSOR DRIFT", "SENSÖR KAYMASI");
            E("SENSOR READINGS SLOWLY WANDER AWAY FROM REALITY. DATA IS GARBAGE.", "SENSÖR OKUMALARI YAVAŞ YAVAŞ GERÇEKTEN UZAKLAŞIYOR. VERİ ÇÖP.");
            E("RECALIBRATE", "YENİDEN KALİBRE ET");
            E("FILTER NOISE", "GÜRÜLTÜYÜ SÜZ");
            E("UPDATE OFFSET", "SAPMAYI GÜNCELLE");
            E("SHAKE IT", "SALLA");
            E("IGNORE DATA", "VERİYİ YOK SAY");
            E("DOUBLE GAIN", "KAZANCI İKİYE KATLA");
            E("DEADLOCK", "KİLİTLENME");
            E("TWO TASKS WAIT FOR EACH OTHER FOREVER. NOTHING MOVES.", "İKİ GÖREV SONSUZA DEK BİRBİRİNİ BEKLİYOR. HİÇBİR ŞEY KIPIRDAMIYOR.");
            E("KILL STUCK JOB", "TAKILAN İŞİ ÖLDÜR");
            E("ADD LOCK ORDER", "KİLİT SIRASI EKLE");
            E("REPLAY TASKS", "GÖREVLERİ YENİDEN OYNAT");
            E("WAIT LONGER", "DAHA ÇOK BEKLE");
            E("RUN TWICE", "İKİ KEZ ÇALIŞTIR");
            E("DISABLE TESTS", "TESTLERİ KAPAT");
            E("PACKET LOSS", "PAKET KAYBI");
            E("WIRELESS DATA GETS LOST ON THE WAY. DEVICES STOP RESPONDING.", "KABLOSUZ VERİ YOLDA KAYBOLUYOR. CİHAZLAR CEVAP VERMİYOR.");
            E("SWITCH CHANNEL", "KANAL DEĞİŞTİR");
            E("BOOST ANTENNA", "ANTENİ GÜÇLENDİR");
            E("RESEND DATA", "VERİYİ YENİDEN GÖNDER");
            E("MOVE ROUTER", "MODEMİ TAŞI");
            E("LOWER POWER", "GÜCÜ DÜŞÜR");
            E("PING GOOGLE", "GOOGLE'A PING AT");

            // ---------------------------------------------------------------- FEEDR gönderileri
            P(@"(@\S+) \(AD\)", "{=1} (REKLAM)");
            PF(@"JUST TRIED (.+)\. WHY DID NOBODY TELL ME\?", "{=1} UYGULAMASINI DENEDİM. NEDEN KİMSE SÖYLEMEDİ?");
            PF(@"(.+) IS THE (.+) TOOL I DID NOT KNOW I NEEDED\.", "{=1}, İHTİYACIM OLDUĞUNU BİLMEDİĞİM {=2} ARACIYMIŞ.");
            PF(@"OK (@\S+), YOU GOT ME\. SIGNED UP\.", "TAMAM {=1}, İKNA OLDUM. KAYDOLDUM.");
            PF(@"THAT (.+) AD WAS ACTUALLY GOOD\. AND SO IS THE APP\.", "O {=1} REKLAMI GERÇEKTEN İYİYDİ. UYGULAMA DA ÖYLE.");
            PF(@"SWITCHED FROM TITANCORE TO (.+)\. NO REGRETS\.", "TITANCORE'DAN {=1} UYGULAMASINA GEÇTİM. HİÇ PİŞMAN DEĞİLİM.");
            PF(@"(.+) CRASHED THREE TIMES DURING SIGN-UP\. LOL\.", "{=1} KAYIT SIRASINDA ÜÇ KEZ ÇÖKTÜ. LOL.");
            E("SAW THE AD. TRIED IT. IT BROKE. UNINSTALLED.", "REKLAMI GÖRDÜM. DENEDİM. BOZULDU. SİLDİM.");
            PF(@"WHO APPROVED THIS AD\? FIX YOUR BUGS FIRST, (@\S+)\.", "BU REKLAMI KİM ONAYLADI? ÖNCE HATALARINI DÜZELT, {=1}.");
            PF(@"(@\S+)FAIL IS TRENDING AND I AM HERE FOR IT\.", "{=1}FAIL GÜNDEMDE VE BEN TAM BURADAYIM.");
            PF(@"PAID FOR (.+)\. GOT AN ERROR SCREEN\. REFUND PLS\.", "{=1} İÇİN PARA ÖDEDİM. HATA EKRANI ALDIM. PARAMI İADE EDİN.");
            E("THE AD SAYS 'STABLE'. THE APP SAYS 'ERROR'.", "REKLAM 'KARARLI' DİYOR. UYGULAMA 'HATA' DİYOR.");
            PF(@"(.+) HAS BEEN ROCK SOLID THIS WEEK\.", "{=1} BU HAFTA KAYA GİBİ SAĞLAMDI.");
            PF(@"SMALL TEAM, BIG ENERGY\. KEEP GOING (@\S+)\.", "KÜÇÜK EKİP, BÜYÜK ENERJİ. DEVAM {=1}.");
            PF(@"USING (.+) DAILY NOW\. IT JUST WORKS\.", "ARTIK HER GÜN {=1} KULLANIYORUM. SADECE ÇALIŞIYOR.");
            PF(@"IS (.+) SLOW TODAY OR IS IT JUST ME\?", "{=1} BUGÜN YAVAŞ MI, YOKSA BANA MI ÖYLE GELİYOR?");
            PF(@"(.+) LOGGED ME OUT AGAIN\. CUTE\.", "{=1} BENİ YİNE ATTI. NE TATLI.");
            PF(@"LOVE THE IDEA OF (.+)\. HATE THE BUGS\.", "{=1} FİKRİNE BAYILIYORUM. HATALARINDAN NEFRET EDİYORUM.");
            PF(@"(.+) IS DOWN\. AGAIN\. \((\S+)\)", "{=1} ÇÖKTÜ. YİNE. ({=2})");
            PF(@"CAN SOMEONE AT (@\S+) TURN IT OFF AND ON AGAIN\?", "{=1} TARAFINDA BİRİ ŞUNU KAPATIP AÇABİLİR Mİ?");
            PF(@"(\S+)\?\? WHAT DOES THAT EVEN MEAN, (.+)\?", "{=1}?? BU NE DEMEK ŞİMDİ, {=2}?");
            E("OUR SERVERS ARE FINE. TOTALLY FINE. PLEASE STOP ASKING.", "SUNUCULARIMIZ İYİ. GAYET İYİ. LÜTFEN SORMAYI BIRAKIN.");
            PF(@"WE ARE WATCHING THE (.+) MARKET VERY CLOSELY\.", "{=1} PAZARINI ÇOK YAKINDAN İZLİYORUZ.");
            E("SHIPPED FOUR FEATURES BEFORE LUNCH. TESTS? WHAT TESTS?", "ÖĞLEDEN ÖNCE DÖRT ÖZELLİK ÇIKARDIK. TEST Mİ? NE TESTİ?");
            E("NOW ACCEPTING FAX ORDERS 24/7.", "ARTIK 7/24 FAKSLA SİPARİŞ ALIYORUZ.");
            E("HELLO WORLD. WE ARE HERE TO WIN.", "MERHABA DÜNYA. KAZANMAYA GELDİK.");
            PF(@"(.+) IS DOWN AGAIN\. MY WHOLE TEAM IS JUST STARING AT A 503\.", "{=1} YİNE ÇÖKTÜ. BÜTÜN EKİBİM 503 EKRANINA BAKIYOR.");
            PF(@"DAY 2 OF THE (.+) OUTAGE\. ANY ALTERNATIVES OUT THERE\?", "{=1} KESİNTİSİNİN 2. GÜNÜ. ALTERNATİF VAR MI?");
            PF(@"HEARD THE (.+) CRASH CAME FROM AI-GENERATED CODE\. CLASSIC\.", "{=1} ÇÖKÜŞÜ AI'NIN YAZDIĞI KODDAN OLMUŞ. KLASİK.");
            PF(@"(.+) SUPPORT SAYS 'WE ARE AWARE'\. COOL\. STILL DOWN\.", "{=1} DESTEK EKİBİ 'FARKINDAYIZ' DİYOR. SÜPER. HÂLÂ ÇÖKÜK.");
            PF(@"WELCOME TO THE FAMILY, (.+)\. RESISTANCE WAS FUTILE\.", "AİLEYE HOŞ GELDİN, {=1}. DİRENMEK BOŞUNAYDI.");
            E("IT WAS A GOOD RUN. THANK YOU ALL. LIGHTS OFF.", "GÜZEL BİR YOLCULUKTU. HEPİNİZE TEŞEKKÜRLER. IŞIKLAR KAPANIYOR.");
            PF(@"(.+) JUST ACQUIRED (.+)\. THE MARKET IS SHIFTING\.", "{=1}, {=2} ŞİRKETİNİ SATIN ALDI. PAZAR DEĞİŞİYOR.");
            E("MARKETS CRASH. SUBSCRIPTIONS ARE THE FIRST THING PEOPLE CANCEL. STARTUPS, HOLD ON TIGHT.", "PİYASALAR ÇÖKTÜ. İNSANLARIN İLK İPTAL ETTİĞİ ŞEY ABONELİKLER. GİRİŞİMLER, SIKI TUTUNUN.");
            PF(@"SOMEONE SHOULD AUDIT (.+)\. THAT CODE LOOKS MACHINE-WRITTEN\. JUST SAYING\.", "BİRİ {=1} KODUNU DENETLEMELİ. MAKİNE YAZMIŞ GİBİ DURUYOR. SÖYLEMİŞ OLAYIM.");
            PF(@"FOUND AN OPEN DOOR IN (.+)'S API\. REPORTED IT\. NO REPLY YET\.", "{=1} API'SİNDE AÇIK KAPI BULDUM. BİLDİRDİM. HENÜZ CEVAP YOK.");
            E("MASSIVE DATA LEAK: MILLIONS OF RECORDS EXPOSED. A COURT ORDERS THE SERVICE SHUT DOWN.", "DEV VERİ SIZINTISI: MİLYONLARCA KAYIT AÇIĞA ÇIKTI. MAHKEME SERVİSİN KAPATILMASINA KARAR VERDİ.");
            PF(@"(.+) RINGS THE OPENING BELL\. SHARES UP 80% ON DAY ONE\.", "{=1} AÇILIŞ GONGUNU ÇALDI. HİSSELER İLK GÜN %80 YÜKSELDİ.");
            PF(@"(.+) RAISES (\S+) IN (.+)\. (.+) LEFT EMPTY-HANDED\.", "{=1}, {3} TURUNDA {2} TOPLADI. {=4} ELİ BOŞ DÖNDÜ.");
            PF(@"(.+) CLOSES A (\S+) (.+) AFTER A TENSE PITCH BATTLE\.", "{=1}, GERGİN BİR SUNUM DÜELLOSUNDAN SONRA {2} DEĞERİNDE {3} TURUNU KAPATTI.");
            PF(@"(.+) V(\d+)\.0 IS OUT AND IT IS A BIG ONE\. EVERYONE IS TALKING ABOUT IT\.", "{=1} V{2}.0 ÇIKTI VE BÜYÜK BİR SÜRÜM. HERKES ONU KONUŞUYOR.");
            E("THIS STARTUP", "BU GİRİŞİM");
            E("SEED", "TOHUM");
            E("A STARTUP", "BİR GİRİŞİM");

            // rakip gönderileri ({V} = sürüm, {NAME} = senin girişimin)
            PF(@"HACKED ALL WEEKEND\. VERSION (\S+) IS LIVE\. NO SLEEP, ONLY SHIP\.", "BÜTÜN HAFTA SONU KODLADIK. SÜRÜM {1} YAYINDA. UYKU YOK, SADECE ÇIKIŞ.");
            E("NEW FEATURE OUT! BUILT IN A GARAGE, TESTED IN PRODUCTION.", "YENİ ÖZELLİK ÇIKTI! GARAJDA YAPILDI, CANLIDA TEST EDİLDİ.");
            PF(@"OK FINE, (.+) IS GOOD\. WE ARE JUST GETTING STARTED\.", "TAMAM, {=1} İYİ. BİZ DAHA YENİ ISINIYORUZ.");
            PF(@"WHO ARE THESE (.+) PEOPLE AND WHY ARE OUR USERS LEAVING\?", "BU {=1} DA KİM, KULLANICILARIMIZ NEDEN GİDİYOR?");
            PF(@"VERSION (\S+) WRITTEN 100% BY AI\. REVOLUTIONARY\. DISRUPTIVE\. SYNERGY\.", "SÜRÜM {1} %100 AI TARAFINDAN YAZILDI. DEVRİMSEL. YIKICI. SİNERJİ.");
            E("ANOTHER AI-POWERED FEATURE JUST DROPPED. DO NOT ASK WHAT IT DOES.", "YENİ BİR AI DESTEKLİ ÖZELLİK DAHA. NE İŞE YARADIĞINI SORMAYIN.");
            PF(@"(.+) IS A FAD\. OUR AI SAYS SO\.", "{=1} GEÇİCİ BİR HEVES. AI'MIZ ÖYLE DİYOR.");
            PF(@"WE ARE NOT WORRIED ABOUT (.+)\. AT ALL\. STOP ASKING\.", "{=1} BİZİ HİÇ ENDİŞELENDİRMİYOR. HİÇ. SORMAYI BIRAKIN.");
            PF(@"AFTER 3 YEARS OF MEETINGS, VERSION (\S+) IS FINALLY HERE\.", "3 YILLIK TOPLANTILARIN ARDINDAN SÜRÜM {1} SONUNDA BURADA.");
            E("NEW FEATURE RELEASED. PLEASE FAX US YOUR FEEDBACK.", "YENİ ÖZELLİK YAYINDA. GÖRÜŞLERİNİZİ LÜTFEN FAKSLAYIN.");
            PF(@"OUR BOARD WILL SCHEDULE A MEETING ABOUT (.+) NEXT QUARTER\.", "YÖNETİM KURULUMUZ {=1} HAKKINDA GELECEK ÇEYREK TOPLANTI PLANLAYACAK.");
            PF(@"(.+) MOVES FAST\. WE PREFER TO MOVE CAREFULLY\.", "{=1} HIZLI GİDİYOR. BİZ DİKKATLİ GİTMEYİ TERCİH EDERİZ.");
            PF(@"VERSION (\S+) IS LIVE\. WE SHIP FASTER THAN YOU CAN READ THIS\.", "SÜRÜM {1} YAYINDA. SİZ BUNU OKUYANA KADAR YENİSİNİ ÇIKARIRIZ.");
            E("ANOTHER FEATURE. INSPIRED BY... NOBODY. TOTALLY ORIGINAL.", "BİR ÖZELLİK DAHA. İLHAM KAYNAĞI... HİÇ KİMSE. TAMAMEN ÖZGÜN.");
            PF(@"(.+) WAS LUCKY\. OUR INVESTORS SAY WE ARE STILL WINNING\.", "{=1} ŞANSLIYDI. YATIRIMCILARIMIZ HÂLÂ KAZANDIĞIMIZI SÖYLÜYOR.");
            PF(@"WE ARE PIVOTING AWAY FROM COMPETING WITH (.+)\. FOR NOW\.", "{=1} İLE REKABETTEN UZAKLAŞIP PİVOT YAPIYORUZ. ŞİMDİLİK.");
            E("WE JUST RAISED $1.5M TO DISRUPT THIS MARKET. EVERYONE ELSE IS DINOSAURS.", "BU PAZARI ALT ÜST ETMEK İÇİN 1.5 MİLYON $ TOPLADIK. GERİ KALAN HERKES DİNOZOR.");
            E("WE JUST RAISED $1.5M TO DISRUPT THIS MARKET. EVERYONE ELSE IS DINOSAURS. #BLITZSCALING", "BU PAZARI ALT ÜST ETMEK İÇİN 1.5 MİLYON $ TOPLADIK. GERİ KALAN HERKES DİNOZOR. #BLITZSCALING");
            PF(@"TITANCORE (\S+)\.0 - THE ONLY PLATFORM YOU WILL EVER NEED\.", "TITANCORE {1}.0 - İHTİYACIN OLAN TEK PLATFORM.");
            E("ANOTHER RECORD QUARTER. ANOTHER FEATURE. YOU ARE WELCOME.", "BİR REKOR ÇEYREK DAHA. BİR ÖZELLİK DAHA. RİCA EDERİZ.");
            PF(@"WE HAVE NOTICED (.+)\. WE NOTICE EVERYTHING\.", "{=1} DİKKATİMİZİ ÇEKTİ. HER ŞEY DİKKATİMİZİ ÇEKER.");
            PF(@"INTERESTING LITTLE STARTUP, (.+)\. HOW MUCH WOULD IT COST\?", "İLGİNÇ KÜÇÜK BİR GİRİŞİM ŞU {=1}. KAÇA MAL OLUR ACABA?");
        }
    }
}
