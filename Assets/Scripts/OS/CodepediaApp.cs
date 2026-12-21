using System.Collections.Generic;
using FakeItTillYouCrash.Core;
using FakeItTillYouCrash.MainMenu;
using UnityEngine;
using UnityEngine.UI;

namespace FakeItTillYouCrash.OS
{
    /// <summary>
    /// CODEPEDIA.EXE — oyuncular için kılavuz/ansiklopedi.
    /// Kod bulmacasındaki her operatörü, anahtar kelimeyi, devre parçasını ve oyun terimini açıklar.
    /// Kod editöründeki "?" düğmesi seçili bloğun maddesini doğrudan açar (OnArgument).
    /// </summary>
    public sealed class CodepediaApp : OsApp
    {
        public override string Id { get { return "codepedia"; } }
        public override string Title { get { return "CODEPEDIA.EXE"; } }
        public override string Label { get { return "CODEPEDIA"; } }
        public override string IconRows { get { return IconWiki; } }
        public override Color32 IconColor { get { return Pal.EdgeHi; } }
        public override Vector2Int Size { get { return new Vector2Int(460, 270); } }

        const string IconWiki = "#########/#..###..#/#.#...#.#/#.....#.#/#....#..#/#...#...#/#.......#/#...#...#/#########";
        const int PaneX = 124, PaneChars = 53;

        sealed class Article
        {
            public string Id, Cat, Name, Title, Syntax, Body, Tip;
            public string[] Example;
        }

        static readonly string[] Cats = { "COMPARE", "LOGIC", "VALUES", "FLOW", "CIRCUIT", "GAME", "BIZ" };
        static readonly List<Article> All = BuildArticles();

        string _cat = "COMPARE";
        string _sel = ">";
        RectTransform _c, _tabs, _list, _pane;
        ChipAudio _audio;

        // =====================================================================
        //  KURULUM
        // =====================================================================
        public override void Build(RectTransform c, int w, int h, ChipAudio audio)
        {
            _c = c; _audio = audio;
            _tabs = PixelUI.Rt("Tabs", c, Vector2.zero, new Vector2(w, h));
            Line(c, 20, w);
            PixelUI.Block("Divider", c, PaneX - 6, 24, 1, h - 28, Pal.Dim);
            _list = PixelUI.Rt("List", c, Vector2.zero, new Vector2(w, h));
            _pane = PixelUI.Rt("Pane", c, Vector2.zero, new Vector2(w, h));
            RebuildAll();
        }

        /// <summary>Dışarıdan bir maddeyi açmak için (ör. kod editöründeki "?" düğmesi).</summary>
        public override void OnArgument(string arg)
        {
            var a = Find(arg);
            if (a == null) return;
            _cat = a.Cat;
            _sel = a.Id;
            if (_c != null) RebuildAll();
        }

        /// <summary>Kod bloğu → madde kimliği.</summary>
        public static string ArticleForToken(string token)
        {
            switch (token)
            {
                case "NONE": return "!";
                case "0":
                case "1": return "ARRAY";
                default: return Find(token) != null ? token : ">";
            }
        }

        static Article Find(string id)
        {
            foreach (var a in All) if (a.Id == id) return a;
            return null;
        }

        void RebuildAll()
        {
            Clear(_tabs);
            int x = 4;
            foreach (var cat in Cats)
            {
                string cc = cat;
                int bw = PixelFont.Width(cat, 1) + 12;
                var b = PixelUI.Button(_tabs, "Tab_" + cat, x, 2, bw, 14, cat, () => SelectCat(cc), _audio, Navigation.Mode.None);
                if (cat == _cat) { b.TextNormal = Pal.Cyan; b.Refresh(); }
                x += bw + 3;
            }

            Clear(_list);
            int y = 24;
            foreach (var a in All)
            {
                if (a.Cat != _cat) continue;
                string id = a.Id;
                var b = PixelUI.Button(_list, "Item_" + a.Id, 2, y, 112, 14, a.Name, () => Select(id), _audio, Navigation.Mode.None);
                if (a.Id == _sel) { b.TextNormal = Pal.Cyan; b.Refresh(); }
                y += 15;
            }
            RebuildPane();
        }

        void SelectCat(string cat)
        {
            _cat = cat;
            foreach (var a in All) if (a.Cat == cat) { _sel = a.Id; break; }
            RebuildAll();
        }

        void Select(string id)
        {
            _sel = id;
            RebuildAll();
        }

        void RebuildPane()
        {
            Clear(_pane);
            var a = Find(_sel);
            if (a == null) return;
            int x = PaneX, y = 26;

            PixelUI.Lbl(_pane, "Title", a.Title, x, y, 1, Pal.Cyan);
            y += 14;
            if (!string.IsNullOrEmpty(a.Syntax))
            {
                PixelUI.Pic("SynBox", _pane, PixelUI.FieldSprite(326, 18, Pal.Edge), x - 2, y);
                PixelUI.Lbl(_pane, "Syntax", a.Syntax, x + 4, y + 4, 1, Pal.Amber);
                y += 24;
            }

            string body = TextUtil.WrapClamp(a.Body, PaneChars, 5);
            PixelUI.Lbl(_pane, "Body", body, x, y, 1, Pal.TextLight);
            y += CountLines(body) * 12 + 4;

            if (a.Example != null && a.Example.Length > 0)
            {
                PixelUI.Lbl(_pane, "ExL", "EXAMPLE", x, y, 1, Pal.Grey);
                y += 12;
                int bh = a.Example.Length * 12 + 6;
                PixelUI.Pic("ExBox", _pane, PixelUI.FieldSprite(326, bh, Pal.Dim), x - 2, y);
                for (int i = 0; i < a.Example.Length; i++)
                {
                    string ln = a.Example[i];
                    int cut = ln.IndexOf("//");
                    if (cut > 0)
                    {
                        PixelUI.Lbl(_pane, "Ex", ln.Substring(0, cut), x + 4, y + 3 + i * 12, 1, Pal.Cyan);
                        PixelUI.Lbl(_pane, "ExC", ln.Substring(cut), x + 4 + cut * PixelFont.Advance, y + 3 + i * 12, 1, Pal.Grey);
                    }
                    else PixelUI.Lbl(_pane, "Ex", ln, x + 4, y + 3 + i * 12, 1, Pal.Cyan);
                }
                y += bh + 6;
            }

            if (!string.IsNullOrEmpty(a.Tip))
            {
                PixelUI.Lbl(_pane, "TipL", "IN THE GAME", x, y, 1, Pal.Amber);
                y += 12;
                PixelUI.Lbl(_pane, "Tip", TextUtil.WrapClamp(a.Tip, PaneChars, 3), x, y, 1, Pal.Grey);
            }
        }

        static int CountLines(string s)
        {
            int n = 1;
            foreach (char c in s) if (c == '\n') n++;
            return n;
        }

        static void Clear(Transform t)
        {
            var list = new List<GameObject>();
            foreach (Transform c in t) list.Add(c.gameObject);
            foreach (var g in list) Object.Destroy(g);
        }

        // =====================================================================
        //  İÇERİK
        // =====================================================================
        static Article A(string cat, string id, string name, string title, string syntax, string body, string[] ex, string tip)
        {
            return new Article { Cat = cat, Id = id, Name = name, Title = title, Syntax = syntax, Body = body, Example = ex, Tip = tip };
        }

        static List<Article> BuildArticles()
        {
            return new List<Article>
            {
                // ---------------- COMPARE ----------------
                A("COMPARE", ">", ">  GREATER", "GREATER THAN  ( > )", "A > B",
                  "TRUE WHEN THE LEFT VALUE IS BIGGER THAN THE RIGHT ONE. IF BOTH ARE EQUAL THE ANSWER IS FALSE.",
                  new[] { "5 > 3     // TRUE", "3 > 3     // FALSE", "2 > 3     // FALSE" },
                  "A COMMENT THAT SAYS 'ABOVE' USUALLY MEANS >. CHECK THE TEST WHERE THE INPUT EQUALS THE LIMIT."),
                A("COMPARE", ">=", ">= AT LEAST", "GREATER OR EQUAL  ( >= )", "A >= B",
                  "TRUE WHEN THE LEFT VALUE IS BIGGER THAN OR EQUAL TO THE RIGHT ONE. THE LIMIT ITSELF COUNTS.",
                  new[] { "5 >= 3    // TRUE", "3 >= 3    // TRUE", "2 >= 3    // FALSE" },
                  "WORDS LIKE 'AT LEAST' OR 'INCLUSIVE' POINT TO >=."),
                A("COMPARE", "<", "<  LESS", "LESS THAN  ( < )", "A < B",
                  "TRUE WHEN THE LEFT VALUE IS SMALLER THAN THE RIGHT ONE. IF BOTH ARE EQUAL THE ANSWER IS FALSE.",
                  new[] { "2 < 3     // TRUE", "3 < 3     // FALSE" },
                  "'BELOW' USUALLY MEANS <. LOOPS USE I < LEN TO STOP RIGHT BEFORE THE END OF A LIST."),
                A("COMPARE", "<=", "<= AT MOST", "LESS OR EQUAL  ( <= )", "A <= B",
                  "TRUE WHEN THE LEFT VALUE IS SMALLER THAN OR EQUAL TO THE RIGHT ONE. THE LIMIT ITSELF COUNTS.",
                  new[] { "2 <= 3    // TRUE", "3 <= 3    // TRUE", "4 <= 3    // FALSE" },
                  "'AT MOST'. CAREFUL: I <= LEN IN A LOOP READS ONE SLOT TOO FAR AND CRASHES."),
                A("COMPARE", "==", "== EQUAL", "EQUAL TO  ( == )", "A == B",
                  "TRUE ONLY WHEN BOTH SIDES ARE EXACTLY THE SAME. TWO EQUAL SIGNS COMPARE. ONE EQUAL SIGN ASSIGNS A VALUE.",
                  new[] { "3 == 3    // TRUE", "3 == 4    // FALSE" },
                  "RARELY RIGHT FOR LIMITS: A SENSOR IS SELDOM EXACTLY ON THE LINE."),
                A("COMPARE", "!=", "!= NOT EQUAL", "NOT EQUAL TO  ( != )", "A != B",
                  "TRUE WHEN THE TWO SIDES ARE DIFFERENT. THE OPPOSITE OF ==.",
                  new[] { "3 != 4    // TRUE", "3 != 3    // FALSE" },
                  "I != LEN WORKS LIKE I < LEN IN A LOOP THAT COUNTS UP BY ONE."),

                // ---------------- LOGIC ----------------
                A("LOGIC", "&&", "&& AND", "LOGICAL AND  ( && )", "A && B",
                  "TRUE ONLY IF BOTH SIDES ARE TRUE. IF EITHER SIDE IS FALSE, THE WHOLE THING IS FALSE.",
                  new[] { "TRUE  && TRUE   // TRUE", "TRUE  && FALSE  // FALSE", "FALSE && FALSE  // FALSE" },
                  "'ONLY IF ... AND ...'. RANGE CHECKS USE IT: X >= MIN && X <= MAX."),
                A("LOGIC", "||", "|| OR", "LOGICAL OR  ( || )", "A || B",
                  "TRUE IF AT LEAST ONE SIDE IS TRUE. FALSE ONLY WHEN BOTH SIDES ARE FALSE.",
                  new[] { "TRUE  || FALSE  // TRUE", "FALSE || FALSE  // FALSE" },
                  "'... OR ...'. USING || IN A RANGE CHECK LETS ALMOST EVERYTHING THROUGH."),
                A("LOGIC", "!", "!  NOT", "LOGICAL NOT  ( ! )", "!A",
                  "FLIPS A VALUE: TRUE BECOMES FALSE AND FALSE BECOMES TRUE. !ERR READS AS 'NO ERROR'.",
                  new[] { "!TRUE     // FALSE", "!FALSE    // TRUE" },
                  "THE NONE BLOCK MEANS 'NO ! HERE'. PICK IT WHEN THE VALUE SHOULD STAY AS IT IS."),
                A("LOGIC", "BOOL", "BOOL", "BOOLEAN  ( BOOL )", "BOOL OK = TRUE;",
                  "A VALUE THAT IS EITHER TRUE OR FALSE. COMPARISONS LIKE X > 5 PRODUCE A BOOL.",
                  new[] { "BOOL HOT = TEMP > 30;" },
                  "FUNCTIONS THAT START WITH BOOL ANSWER A YES/NO QUESTION."),

                // ---------------- VALUES ----------------
                A("VALUES", "=", "=  ASSIGN", "ASSIGNMENT  ( = )", "X = VALUE;",
                  "STORES THE VALUE ON THE RIGHT INSIDE THE VARIABLE ON THE LEFT. WHATEVER WAS THERE BEFORE IS THROWN AWAY.",
                  new[] { "N = 1;    // N IS NOW 1", "N = 1;    // STILL 1, NOT 2" },
                  "INSIDE A LOOP, = FORGETS THE RUNNING TOTAL. YOU USUALLY WANT +=."),
                A("VALUES", "+=", "+= ADD TO", "ADD AND ASSIGN  ( += )", "X += VALUE;",
                  "ADDS THE VALUE TO THE VARIABLE. N += 1 IS SHORT FOR N = N + 1.",
                  new[] { "N = 0;", "N += 1;   // 1", "N += 5;   // 6" },
                  "THE GO-TO BLOCK FOR COUNTING AND SUMMING INSIDE LOOPS."),
                A("VALUES", "-=", "-= SUBTRACT", "SUBTRACT AND ASSIGN  ( -= )", "X -= VALUE;",
                  "TAKES THE VALUE AWAY FROM THE VARIABLE. N -= 1 IS SHORT FOR N = N - 1.",
                  new[] { "N = 10;", "N -= 3;   // 7" },
                  "A COUNT THAT ENDS UP NEGATIVE IS A SIGN YOU PICKED -= BY MISTAKE."),
                A("VALUES", "INT", "INT", "INTEGER  ( INT )", "INT N = 0;",
                  "A WHOLE NUMBER LIKE 0, 42 OR -7. INT[] IS A LIST OF WHOLE NUMBERS.",
                  new[] { "INT SPEED = 120;", "INT[] LIST = [4,8,15];" },
                  "FUNCTIONS THAT START WITH INT GIVE BACK A NUMBER."),
                A("VALUES", "CONST", "CONST", "CONSTANT  ( CONST )", "CONST INT MAX = 100;",
                  "A VALUE THAT NEVER CHANGES WHILE THE PROGRAM RUNS. PERFECT FOR LIMITS.",
                  new[] { "CONST INT MAX_BPM = 120;" },
                  "LIMIT NAMES IN YOUR PUZZLES COME FROM YOUR PROJECT TAGS."),
                A("VALUES", "VAR", "VARIABLES", "VARIABLES", "NAME = VALUE",
                  "A NAMED BOX THAT HOLDS A VALUE. TEMP, BPM OR SAMPLES ARE ALL VARIABLES. THE NAME TELLS YOU WHAT IS INSIDE.",
                  new[] { "INT TEMP = 21;" },
                  "YOUR SECTOR, HARDWARE AND SOFTWARE TAGS DECIDE THE VARIABLE NAMES YOU SEE."),

                // ---------------- FLOW ----------------
                A("FLOW", "IF", "IF", "IF STATEMENT", "IF (CONDITION) DO();",
                  "RUNS THE NEXT LINE ONLY WHEN THE CONDITION INSIDE ( ) IS TRUE. OTHERWISE THAT LINE IS SKIPPED.",
                  new[] { "IF (TEMP > 30)", "  TURN_ON_FAN();" },
                  "THE 'CALLED / SKIPPED' COLUMN IN TESTS SHOWS WHETHER AN IF FIRED."),
                A("FLOW", "FOR", "FOR LOOP", "FOR LOOP", "FOR (START; CHECK; STEP)",
                  "REPEATS CODE. START SETS THE COUNTER, CHECK IS TESTED BEFORE EVERY ROUND, STEP RUNS AFTER EACH ROUND.",
                  new[] { "FOR (INT I = 0; I < LEN; I++)", "  TOTAL += LIST[I];" },
                  "I = 0 AND I < LEN VISIT EVERY ITEM EXACTLY ONCE."),
                A("FLOW", "I++", "I++", "INCREMENT  ( I++ )", "I++",
                  "ADDS 1 TO I. IN A LOOP IT MOVES THE COUNTER TO THE NEXT ITEM.",
                  new[] { "I = 0;", "I++;      // 1" },
                  "THE LOOP COUNTER IS USUALLY CALLED I (FOR INDEX)."),
                A("FLOW", "ARRAY", "LEN & [I]", "LISTS, LEN AND [I]", "LIST[I]",
                  "LEN IS HOW MANY ITEMS A LIST HAS. LIST[I] READS ITEM NUMBER I. COUNTING STARTS AT 0, SO THE LAST ITEM IS LEN - 1.",
                  new[] { "LIST = [7,9,4]   // LEN = 3", "LIST[0]          // 7", "LIST[2]          // 4" },
                  "STARTING A LOOP AT 1 SKIPS THE FIRST ITEM."),
                A("FLOW", "CRASH", "CRASH", "CRASH: OUT OF RANGE", "",
                  "READING AN ITEM THAT DOES NOT EXIST, LIKE LIST[LEN], STOPS THE PROGRAM. TESTS SHOW THIS AS CRASH.",
                  new[] { "LIST = [7,9,4]", "LIST[3]          // CRASH" },
                  "A CRASH IN THE GOT COLUMN USUALLY MEANS THE LOOP CHECK USES <= INSTEAD OF <."),
                A("FLOW", "RETURN", "RETURN", "RETURN", "RETURN VALUE;",
                  "ENDS THE FUNCTION AND HANDS A VALUE BACK TO WHOEVER CALLED IT.",
                  new[] { "RETURN TOTAL;" },
                  "THE GOT COLUMN IN TESTS IS WHATEVER YOUR FUNCTION RETURNED."),
                A("FLOW", "FUNC", "FUNCTIONS", "FUNCTIONS", "TYPE NAME(INPUTS) { }",
                  "A NAMED BLOCK OF CODE. THE WORD IN FRONT TELLS WHAT IT GIVES BACK: INT, BOOL OR VOID (NOTHING). NAME(); RUNS IT.",
                  new[] { "VOID BEEP() { }", "BEEP();          // RUNS IT" },
                  "FUNCTION NAMES IN YOUR CODE COME FROM YOUR SOFTWARE CORE TAG."),
                A("FLOW", "//", "// COMMENT", "COMMENTS  ( // )", "// NOTE",
                  "NOTES FOR HUMANS. THE COMPUTER IGNORES EVERYTHING AFTER // ON THAT LINE.",
                  new[] { "// SUM ALL VALUES ABOVE 50" },
                  "IN EVERY PUZZLE THE FIRST COMMENT TELLS YOU WHAT THE CODE SHOULD DO."),
                A("FLOW", "TESTS", "TESTS", "RUNNING TESTS", "",
                  "RUN TESTS FEEDS EACH INPUT INTO YOUR CODE AND COMPARES WHAT IT GOT WITH WHAT WAS EXPECTED. EVERY ROW MUST PASS.",
                  null,
                  "A FAILING ROW IS A CLUE: LOOK AT ITS INPUT AND ASK WHICH BLOCK WOULD CHANGE THE ANSWER."),

                // ---------------- CIRCUIT ----------------
                A("CIRCUIT", "BOARD", "BREADBOARD", "BREADBOARD", "",
                  "A BOARD FOR BUILDING CIRCUITS WITHOUT SOLDERING. ON THE WORKBENCH, DRAG FROM A PIN TO ITS TWIN OF THE SAME COLOR.",
                  null,
                  "WIRES CANNOT CROSS. CROSSING ANOTHER WIRE CUTS IT. RIGHT-CLICK REMOVES A WIRE."),
                A("CIRCUIT", "VCC", "VCC", "VCC: POWER", "",
                  "THE POSITIVE SUPPLY. CURRENT STARTS HERE AND FEEDS YOUR DEVICE AND CHIP.",
                  null,
                  "THE RED NET USUALLY RUNS FROM VCC TO YOUR MAIN DEVICE."),
                A("CIRCUIT", "GND", "GND", "GND: GROUND", "",
                  "THE ZERO-VOLT RETURN PATH. EVERY CIRCUIT NEEDS A WAY BACK TO GROUND OR NOTHING FLOWS.",
                  null,
                  "BLUE NETS CONNECT THE CHIP TO GROUND."),
                A("CIRCUIT", "CHIP", "CHIP & PINS", "MICROCHIP AND PINS", "CHIP.PIN",
                  "THE CHIP IS THE BRAIN OF THE BOARD. EACH PIN HAS A JOB, LIKE READING A SIGNAL (SIG_IN) OR OUTPUT (OUT).",
                  null,
                  "CHIP AND PIN NAMES COME FROM YOUR HARDWARE MODULE TAG. CHIP PINS SIT RIGHT NEXT TO THE CHIP."),
                A("CIRCUIT", "R1", "R1 RESISTOR", "RESISTOR  ( R1 )", "",
                  "LIMITS HOW MUCH CURRENT FLOWS, SO PARTS DO NOT BURN OUT.",
                  null,
                  "THE GREEN NET LINKS THE CHIP OUTPUT TO R1."),
                A("CIRCUIT", "LED", "LED", "LED", "",
                  "A SMALL LIGHT. IT GLOWS WHEN CURRENT FLOWS THROUGH IT TOWARD GROUND.",
                  null,
                  "HARDER BOARDS ADD A STATUS LED THAT MUST REACH GND."),
                A("CIRCUIT", "C1", "C1 CAPACITOR", "CAPACITOR  ( C1 )", "",
                  "STORES A LITTLE CHARGE AND SMOOTHS OUT VOLTAGE BUMPS, LIKE A TINY BATTERY.",
                  null,
                  "THE CYAN NET ON HARD BOARDS LINKS C1 TO VCC."),
                A("CIRCUIT", "NET", "NETS", "NETS AND NETLIST", "",
                  "A NET IS A GROUP OF POINTS THAT MUST BE CONNECTED. THE NETLIST SHOWS EVERY NET AND WHETHER IT IS DONE.",
                  null,
                  "WHEN EVERY NET SAYS OK, THE CIRCUIT IS SOLDERED."),

                // ---------------- GAME ----------------
                A("GAME", "STAB", "STABILITY", "SYSTEM STABILITY", "0 - 100%",
                  "HOW SMOOTHLY YOUR PRODUCT RUNS. HIGH STABILITY BRINGS USERS, LOW STABILITY MAKES THEM LEAVE.",
                  null,
                  "SHIPPING MODULES RAISES IT. SHORTCUTS MAY QUIETLY DRAG IT DOWN OVER THE WEEKS."),
                A("GAME", "FEAT", "FEATURES", "FEATURES", "",
                  "HOW MANY THINGS YOUR PRODUCT CAN DO. EVERY SHIPPED R&D MODULE ADDS ONE.",
                  null,
                  "MORE FEATURES RAISE YOUR PRODUCT SCORE."),
                A("GAME", "SCORE", "PRODUCT SCORE", "PRODUCT SCORE", "FEATURES X STABILITY",
                  "YOUR STRENGTH IN THE MARKET. EACH WEEK HIGHER SCORES PULL USERS AWAY FROM LOWER ONES.",
                  null,
                  "SEE IT IN MARKET ANALYSIS."),
                A("GAME", "RND", "R&D MODULE", "R&D MODULES", "",
                  "EACH MODULE NEEDS ONE CIRCUIT (WORKBENCH) AND ONE PIECE OF CODE (CODE EDITOR). FINISH BOTH TO SHIP IT.",
                  null,
                  "SHIPPING GIVES +1 FEATURE AND A SMALL STABILITY BOOST."),
                A("GAME", "RUNWAY", "RUNWAY", "RUNWAY", "",
                  "HOW MANY WEEKS YOUR CASH AND CREDIT LAST AT THE CURRENT BURN RATE.",
                  null,
                  "CHECK IT IN THE BANK APP. WHEN IT TURNS RED, ACT FAST."),
                A("BIZ", "SHARE", "MARKET SHARE", "MARKET SHARE + MIGRATION", "GOAL: 80%",
                  "THE MARKET IS A FIXED POOL OF USERS SPLIT BETWEEN YOU, THE RIVALS AND THE UNCLAIMED. EVERY WEEK USERS SWITCH FROM WEAKER PRODUCTS TO STRONGER ONES.",
                  null,
                  "BEAT A RIVAL'S PRODUCT SCORE AND ITS USERS START FLOWING TO YOU. CHECK THE MARKET APP."),
                A("BIZ", "NEWRIVAL", "NEW RIVAL", "NOVA LABS (LATE ENTRANT)", "AROUND WEEK 32",
                  "MID-GAME A VC-FUNDED COPYCAT ENTERS THE MARKET. IT STARTS WITH AS MANY FEATURES AS THE AVERAGE RIVAL, SHIPS FAST AND BUYS USERS WITH HUGE ADS.",
                  null,
                  "IT BURNS CASH FAST. SURVIVE ITS BLITZ AND IT MAY END UP IN YOUR DEALS APP. HARD: EARLIER. EASY: LATER."),
                A("BIZ", "OPP", "OPPORTUNITY AD", "OPPORTUNITY AD", "HALF PRICE",
                  "WHEN A RIVAL'S SERVERS CRASH, FEEDR SHOWS AN OPPORTUNITY AD BUTTON. IT COSTS HALF AND STEALS USERS STRAIGHT FROM THE CRASHED RIVAL.",
                  null,
                  "CRASHES LAST ABOUT 2 WEEKS. HYPEAI CRASHES THE MOST."),
                A("BIZ", "MA", "M&A", "MERGERS + ACQUISITIONS", "DEALS APP",
                  "A RIVAL WITH UNDER 5% SHARE OR TOO MUCH DEBT IS NEAR BANKRUPTCY. BUY IT IN DEALS: YOU GET 70% OF ITS USERS AND A QUARTER OF ITS MODULES.",
                  null,
                  "YOU HAVE 4 WEEKS. AFTER THAT TITANCORE MAY BUY IT AND GROW EVEN BIGGER."),
                A("BIZ", "PITCH", "INVESTOR PITCH", "INVESTOR PITCH BATTLE", "5/20/40/60/70% SHARE",
                  "INVESTORS ASK 2-3 QUESTIONS. ANSWER WITH EVIDENCE CARDS EARNED BY HOW YOU PLAYED. MATCH THE TOPIC FOR +3. WIN 2 QUESTIONS TO GET THE MONEY.",
                  null,
                  "SEED, A, B, C, THEN THE IPO: WIN IT TO GO PUBLIC FOR +15% REVENUE. TRUST CARDS BLOCK DIRTY TRICKS."),
                A("BIZ", "CRISIS", "CRISIS + REPO", "ECONOMIC CRISIS + FORECLOSURE", "REVENUE -40%, INTEREST X2",
                  "CRISES HIT EVERYONE FOR 6-10 WEEKS. IF YOUR CASH DROPS BELOW YOUR CREDIT LIMIT, THE BANK REPOSSESSES OFFICE ITEMS ONE BY ONE.",
                  null,
                  "ORDER: MONITOR, COFFEE, SOLDERING STATION, SERVER RACK, MAIN COMPUTER. LOSE THE LAST ONE AND IT IS GAME OVER."),
                A("BIZ", "ADS", "MARKETING", "MARKETING CAMPAIGNS", "BUDGET + PLATFORM + AUDIENCE",
                  "PAY FOR ADS IN FEEDR. NEW USERS ARRIVE AT THE END OF THE WEEK. BIGGER BUDGETS REACH MORE PEOPLE, BUT EACH EXTRA DOLLAR WORKS A LITTLE LESS.",
                  null,
                  "PICK AN AUDIENCE THAT FITS YOUR SECTOR. THE FORECAST SHOWS FIT AND RISK."),
                A("GAME", "BACKLASH", "BACKLASH", "BACKLASH", "",
                  "ADVERTISING A BUGGY PRODUCT BACKFIRES. NEW USERS HIT THE BUGS AND START A PILE-ON. YOU LOSE USERS AND REPUTATION.",
                  null,
                  "RISK GROWS WITH LOW STABILITY, BIG BUDGETS AND VIRAL PLATFORMS. NEVER ADVERTISE WHILE SERVERS ARE DOWN."),
                A("BIZ", "SENT", "SENTIMENT", "SENTIMENT (REPUTATION)", "0 - 100",
                  "HOW THE PUBLIC FEELS ABOUT YOU. HIGH SENTIMENT BRINGS MORE ORGANIC USERS AND MAKES ADS WORK BETTER.",
                  null,
                  "GOOD CAMPAIGNS RAISE IT. BACKLASHES CRUSH IT. SEE IT IN FEEDR."),
                A("BIZ", "EVENTS", "DECISIONS", "RANDOM EVENTS + DECISIONS", "PRESS E",
                  "PRIVACY LAWS, CHIP SHORTAGES, VIRAL STREAMS, CLOUD DEALS AND YOUR STAFF ASKING FOR RAISES, REMOTE WORK OR MATCHING A RIVAL'S OFFER. TWO CHOICES EACH.",
                  null,
                  "IF YOU DO NOT DECIDE WITHIN 3 WEEKS, THE SECOND OPTION IS CHOSEN FOR YOU. A STREAM ON SHAKY SERVERS CAN BACKFIRE."),
                A("BIZ", "TEAM", "TEAM", "HIRING STAFF", "TEAM APP",
                  "ENGINEERS SHIP SMALL FEATURES ON THEIR OWN. MARKETERS BRING ORGANIC USERS AND BOOST ADS. SECURITY CLEANS TECH DEBT AND PREVENTS INCIDENTS.",
                  null,
                  "CLICK STAFF IN THE OFFICE (OR PRESS T): TALK, COFFEE, BONUS, PARTY AND THEIR SKILL. LOW MORALE = SLOW WORK, THEN THEY QUIT."),
                A("GAME", "MAJOR", "MAJOR RELEASE", "MAJOR RELEASES (VX.0)", "EVERY 5TH MODULE",
                  "EVERY FIFTH MODULE IS A BIG LAUNCH: V2.0, V3.0 AND SO ON. ITS CIRCUIT BOARD IS BIGGER AND ITS CODE PUZZLE IS THE HARDEST KIND.",
                  null,
                  "THE REWARD: +3 FEATURES, STABILITY, SENTIMENT AND A WAVE OF NEW USERS. USING AI HERE COSTS EXTRA DEBT."),
                A("GAME", "AI", "AI ASSIST", "AI ASSIST", "",
                  "AN AI THAT FINISHES A PUZZLE FOR YOU IN SECONDS. VERY CONFIDENT. VERY FAST.",
                  null,
                  "RUMOR SAYS AI-WRITTEN CODE COMES WITH COSTS YOU DO NOT SEE RIGHT AWAY.")
            };
        }
    }
}
