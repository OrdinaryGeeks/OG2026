using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrdinaryGeeks.Shared.Startup;
using OrdinaryGeeks.TLife.Domain;
using OrdinaryGeeks.TLife.Persistence;

namespace OrdinaryGeeks.TLife.Services;

/// <summary>
/// Installs the four tradition entries and one introductory track per
/// tradition on first run. Source material is verbatim from
/// public-domain translations — see each track's <c>SourceAttribution</c>
/// for the exact edition. Editorial framing is deliberately spare; the
/// substantive interpretation is left to teachers within each tradition
/// (the <c>TeacherNote</c> on every tradition makes this explicit).
///
/// <para>
/// Idempotent: on a fresh DB it inserts everything; on a DB that
/// already has any tradition rows it returns immediately. Re-running
/// never duplicates seed content.
/// </para>
/// </summary>
public class SteepleSeeder : IStartupTask
{
    private readonly IServiceProvider _services;
    private readonly ILogger<SteepleSeeder> _log;

    public SteepleSeeder(IServiceProvider services, ILogger<SteepleSeeder> log)
    {
        _services = services;
        _log = log;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TLifeDbContext>();

        if (await db.SteepleTraditions.AnyAsync(ct))
        {
            _log.LogInformation("Steeple traditions already present; seeder skipped.");
            return;
        }

        var traditions = new[]
        {
            BuildChristianity(),
            BuildIslam(),
            BuildHinduism(),
            BuildBuddhism(),
        };

        db.SteepleTraditions.AddRange(traditions);
        await db.SaveChangesAsync(ct);

        _log.LogInformation("Seeded {n} Steeple traditions with {t} tracks and {l} lessons.",
            traditions.Length,
            traditions.Sum(x => x.Tracks.Count),
            traditions.Sum(x => x.Tracks.Sum(t => t.Lessons.Count)));
    }

    // ── Christianity ──────────────────────────────────────────────────────

    private static SteepleTradition BuildChristianity()
    {
        var trad = new SteepleTradition
        {
            Slug = "christianity",
            Name = "Christianity",
            Description = "A 2,000-year-old tradition rooted in the life and teachings of Jesus of Nazareth, " +
                "drawing on the Hebrew Bible (Old Testament) and the New Testament writings of his early followers. " +
                "Practitioners number over 2 billion across thousands of denominations worldwide.",
            Color = "#5C6BC0",
            TeacherNote = "This is a short introduction to texts beloved by Christians for centuries — not a " +
                "substitute for study with a pastor, priest, or mentor in this tradition. Different denominations " +
                "read these passages in different ways; if a question moves you, seek out a teacher who can " +
                "speak to your specific path.",
            SortOrder = 1,
        };

        var t = new SteepleTrack
        {
            Slug = "sermon-on-the-mount",
            Name = "Five Days with the Sermon on the Mount",
            Description = "The Sermon on the Mount (Matthew chapters 5-7) is among the most influential ethical " +
                "discourses in human history. We sit with five short passages — the Beatitudes, salt and light, " +
                "the Lord's Prayer, treasure in heaven, and the Golden Rule — one per day.",
            Level = "beginner",
            DurationDays = 5,
            SourceAttribution = "King James Version (1611), public domain.",
            SortOrder = 1,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "The Beatitudes",
                    SourceReference = "Matthew 5:3-9",
                    SourceText =
                        "Blessed are the poor in spirit: for theirs is the kingdom of heaven. " +
                        "Blessed are they that mourn: for they shall be comforted. " +
                        "Blessed are the meek: for they shall inherit the earth. " +
                        "Blessed are they which do hunger and thirst after righteousness: for they shall be filled. " +
                        "Blessed are the merciful: for they shall obtain mercy. " +
                        "Blessed are the pure in heart: for they shall see God. " +
                        "Blessed are the peacemakers: for they shall be called the children of God.",
                    Context = "Jesus is teaching on a hillside near the Sea of Galilee. The Beatitudes open his " +
                        "longest recorded sermon by naming people the world tends to overlook — the grieving, " +
                        "the meek, the merciful — and calling them blessed.",
                    ReflectionPrompt = "Which of these states feels closest to where you are right now? " +
                        "What would it mean to be called \"blessed\" while in that state?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "Salt and Light",
                    SourceReference = "Matthew 5:13-16",
                    SourceText =
                        "Ye are the salt of the earth: but if the salt have lost his savour, wherewith shall it " +
                        "be salted? it is thenceforth good for nothing, but to be cast out, and to be trodden " +
                        "under foot of men. " +
                        "Ye are the light of the world. A city that is set on an hill cannot be hid. " +
                        "Neither do men light a candle, and put it under a bushel, but on a candlestick; " +
                        "and it giveth light unto all that are in the house. " +
                        "Let your light so shine before men, that they may see your good works, " +
                        "and glorify your Father which is in heaven.",
                    Context = "Salt in the ancient world preserved food and made it taste alive; light let people " +
                        "live and work after sundown. Two images of usefulness — both meant to be visible, not hidden.",
                    ReflectionPrompt = "Where in your life are you tempted to hide the good you could offer? " +
                        "What would it look like to let it shine this week?",
                    Practice = "Do one small good thing in public today — hold a door, thank a worker by name, give honest praise.",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "The Lord's Prayer",
                    SourceReference = "Matthew 6:9-13",
                    SourceText =
                        "Our Father which art in heaven, " +
                        "Hallowed be thy name. " +
                        "Thy kingdom come. Thy will be done in earth, as it is in heaven. " +
                        "Give us this day our daily bread. " +
                        "And forgive us our debts, as we forgive our debtors. " +
                        "And lead us not into temptation, but deliver us from evil: " +
                        "For thine is the kingdom, and the power, and the glory, for ever. Amen.",
                    Context = "Jesus offers this prayer as a model — short, structured, and asking only for what " +
                        "is needed today. It has been prayed by Christians around the world every day for nearly 2,000 years.",
                    ReflectionPrompt = "If you were to write your own version of this prayer in seven lines, " +
                        "what would you ask for? What would you give thanks for?",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "Treasure in Heaven",
                    SourceReference = "Matthew 6:19-21",
                    SourceText =
                        "Lay not up for yourselves treasures upon earth, where moth and rust doth corrupt, " +
                        "and where thieves break through and steal: " +
                        "But lay up for yourselves treasures in heaven, where neither moth nor rust doth corrupt, " +
                        "and where thieves do not break through nor steal: " +
                        "For where your treasure is, there will your heart be also.",
                    Context = "A teaching about attention: what you spend yourself on becomes what you care about. " +
                        "Moth, rust, and thieves are the ancient world's reminders that what you store materially " +
                        "is always temporary.",
                    ReflectionPrompt = "Where has your heart been this week — what have you spent your attention on? " +
                        "Is that where you'd choose to put it if you were starting today fresh?",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "The Golden Rule",
                    SourceReference = "Matthew 7:12",
                    SourceText =
                        "Therefore all things whatsoever ye would that men should do to you, " +
                        "do ye even so to them: for this is the law and the prophets.",
                    Context = "One sentence that Jesus calls a summary of the entire Hebrew scriptures. Versions " +
                        "of this teaching appear in nearly every wisdom tradition — Confucius, Hillel the Elder, " +
                        "the Mahabharata. Here, Jesus frames it as the active form: do, not just refrain.",
                    ReflectionPrompt = "Think of one person you'll encounter today. How would you most like to be " +
                        "treated if you were them? What would it cost you to treat them that way?",
                    Practice = "Pick one person today and intentionally treat them the way you'd most want to be treated in their place.",
                },
            },
        };
        trad.Tracks.Add(t);

        var psalms = new SteepleTrack
        {
            Slug = "psalms-for-hard-days",
            Name = "Five Psalms for Hard Days",
            Description = "The Psalms are the prayer book of the Bible — 150 poems of praise, lament, and trust " +
                "that believers have prayed in every season of life. We sit with five of the best-loved: a " +
                "shepherd's comfort, eyes lifted to the hills, a refuge when the ground shakes, the tree by " +
                "the water, and a presence you cannot outrun.",
            Level = "beginner",
            DurationDays = 5,
            SourceAttribution = "King James Version (1611), public domain.",
            SortOrder = 2,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "The Lord Is My Shepherd",
                    SourceReference = "Psalm 23",
                    SourceText =
                        "The LORD is my shepherd; I shall not want. " +
                        "He maketh me to lie down in green pastures: he leadeth me beside the still waters. " +
                        "He restoreth my soul: he leadeth me in the paths of righteousness for his name's sake. " +
                        "Yea, though I walk through the valley of the shadow of death, I will fear no evil: " +
                        "for thou art with me; thy rod and thy staff they comfort me. " +
                        "Thou preparest a table before me in the presence of mine enemies: thou anointest my " +
                        "head with oil; my cup runneth over. " +
                        "Surely goodness and mercy shall follow me all the days of my life: and I will dwell " +
                        "in the house of the LORD for ever.",
                    Context = "Perhaps the most beloved of all 150 psalms, traditionally ascribed to David, who " +
                        "had been a shepherd before he was a king. It is read at bedsides and funerals the world " +
                        "over — a picture of being led, fed, and accompanied even through the darkest valley.",
                    ReflectionPrompt = "Where in your life right now do you most need to hear \"I shall not want\"? " +
                        "What would it feel like to trust that you are being led, even through a hard stretch?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "I Will Lift Up Mine Eyes",
                    SourceReference = "Psalm 121",
                    SourceText =
                        "I will lift up mine eyes unto the hills, from whence cometh my help. " +
                        "My help cometh from the LORD, which made heaven and earth. " +
                        "He will not suffer thy foot to be moved: he that keepeth thee will not slumber. " +
                        "Behold, he that keepeth Israel shall neither slumber nor sleep. " +
                        "The LORD is thy keeper: the LORD is thy shade upon thy right hand. " +
                        "The sun shall not smite thee by day, nor the moon by night. " +
                        "The LORD shall preserve thee from all evil: he shall preserve thy soul. " +
                        "The LORD shall preserve thy going out and thy coming in from this time forth, " +
                        "and even for evermore.",
                    Context = "One of the \"Songs of Ascents\" — psalms pilgrims sang as they walked up to " +
                        "Jerusalem. It is a traveller's psalm: a back-and-forth between the worried question " +
                        "\"where does my help come from?\" and the steady answer that someone is watching who " +
                        "never sleeps.",
                    ReflectionPrompt = "What are you carrying as you \"go out and come in\" this week? If you " +
                        "imagined it being kept by someone who never slumbers, what could you set down tonight?",
                    Practice = "Tonight, before sleep, name one worry aloud and deliberately leave it with the night.",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "Be Still",
                    SourceReference = "Psalm 46:1-2, 10",
                    SourceText =
                        "God is our refuge and strength, a very present help in trouble. " +
                        "Therefore will not we fear, though the earth be removed, and though the mountains be " +
                        "carried into the midst of the sea. " +
                        "Be still, and know that I am God: I will be exalted among the heathen, " +
                        "I will be exalted in the earth.",
                    Context = "A psalm of confidence written for times of upheaval — earthquake, flood, war. Its " +
                        "most quoted line, \"Be still, and know,\" is an invitation to stop striving in the middle " +
                        "of chaos and rest in something larger than the crisis.",
                    ReflectionPrompt = "What feels like it's \"being carried into the midst of the sea\" in your " +
                        "life? What would change if, for sixty seconds, you simply stopped and were still?",
                    Practice = "Set a timer for one minute today. Do nothing but breathe — no phone, no fixing. Just be still.",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "The Tree by the Water",
                    SourceReference = "Psalm 1:1-3",
                    SourceText =
                        "Blessed is the man that walketh not in the counsel of the ungodly, nor standeth in the " +
                        "way of sinners, nor sitteth in the seat of the scornful. " +
                        "But his delight is in the law of the LORD; and in his law doth he meditate day and night. " +
                        "And he shall be like a tree planted by the rivers of water, that bringeth forth his " +
                        "fruit in his season; his leaf also shall not wither; and whatsoever he doeth shall prosper.",
                    Context = "The opening psalm, set as a gateway to the whole collection. It contrasts two ways " +
                        "of living and lands on a single image: a person whose roots reach water stays green even " +
                        "in drought, and bears fruit in its own time — not on demand.",
                    ReflectionPrompt = "What \"waters\" keep you rooted when life gets dry — people, practices, " +
                        "habits? Are your roots reaching them lately, or have you drifted from the riverbank?",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "Whither Shall I Go",
                    SourceReference = "Psalm 139:7-10",
                    SourceText =
                        "Whither shall I go from thy spirit? or whither shall I flee from thy presence? " +
                        "If I ascend up into heaven, thou art there: if I make my bed in hell, behold, thou art there. " +
                        "If I take the wings of the morning, and dwell in the uttermost parts of the sea; " +
                        "Even there shall thy hand lead me, and thy right hand shall hold me.",
                    Context = "A meditation on being fully known and never abandoned. The psalmist tries to imagine " +
                        "anywhere God's presence might not reach — the heights, the depths, the far side of the " +
                        "sea — and concludes there is no such place.",
                    ReflectionPrompt = "Is the idea of being completely known a comfort to you, a discomfort, or " +
                        "both? What part of yourself do you most wish were fully seen and still held?",
                    Practice = "Write one sentence in your journal about a part of yourself you usually hide. Just naming it is enough.",
                },
            },
        };
        trad.Tracks.Add(psalms);
        return trad;
    }

    // ── Islam ─────────────────────────────────────────────────────────────

    private static SteepleTradition BuildIslam()
    {
        var trad = new SteepleTradition
        {
            Slug = "islam",
            Name = "Islam",
            Description = "A 1,400-year-old tradition originating with the revelations the Prophet Muhammad " +
                "received in 7th-century Arabia, recorded in the Quran. Practitioners — Muslims — number " +
                "over 1.9 billion worldwide and span Sunni, Shia, and Sufi expressions.",
            Color = "#26A69A",
            TeacherNote = "These are short English renderings of passages whose original Arabic is considered " +
                "the literal word of God by Muslims; English versions are properly called \"interpretations\" " +
                "rather than the Quran itself. To go deeper, sit with an imam, a teacher, or a study group — " +
                "and, if you are able, with the Arabic.",
            SortOrder = 2,
        };

        var t = new SteepleTrack
        {
            Slug = "opening-passages",
            Name = "Five Days with the Quran's Opening Passages",
            Description = "Five short surahs that Muslims around the world recite daily. We read each in English, " +
                "with a brief note on what it is and when it was revealed — a tiny window into a vast tradition.",
            Level = "beginner",
            DurationDays = 5,
            SourceAttribution = "Marmaduke Pickthall, \"The Meaning of the Glorious Koran\" (1930), public domain.",
            SortOrder = 1,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "Al-Fatiha — The Opening",
                    SourceReference = "Quran 1:1-7",
                    SourceText =
                        "In the name of Allah, the Beneficent, the Merciful. " +
                        "Praise be to Allah, Lord of the Worlds, " +
                        "The Beneficent, the Merciful. " +
                        "Owner of the Day of Judgment, " +
                        "Thee (alone) we worship; Thee (alone) we ask for help. " +
                        "Show us the straight path, " +
                        "The path of those whom Thou hast favoured; " +
                        "Not (the path) of those who earn Thine anger nor of those who go astray.",
                    Context = "Al-Fatiha is the first chapter of the Quran and is recited in every unit of the " +
                        "five daily Muslim prayers. It functions as both an opening and a touchstone — a complete " +
                        "prayer in seven short verses.",
                    ReflectionPrompt = "If you asked for guidance today — \"show me the straight path\" — what " +
                        "would you be asking to be shown? What does \"straight\" mean in your own life right now?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "Ayat al-Kursi — The Throne Verse",
                    SourceReference = "Quran 2:255",
                    SourceText =
                        "Allah! There is no god save Him, the Alive, the Eternal. Neither slumber nor sleep " +
                        "overtaketh Him. Unto Him belongeth whatsoever is in the heavens and whatsoever is in " +
                        "the earth. Who is he that intercedeth with Him save by His leave? He knoweth that which " +
                        "is in front of them and that which is behind them, while they encompass nothing of His " +
                        "knowledge save what He will. His throne includeth the heavens and the earth, and He is " +
                        "never weary of preserving them. He is the Sublime, the Tremendous.",
                    Context = "Often called the greatest verse in the Quran by Muslim tradition. It is a sweeping " +
                        "statement about God's nature — alive, attentive, beyond exhaustion. Many Muslims recite " +
                        "it before sleep or in moments of fear.",
                    ReflectionPrompt = "Sit with the image of someone who never sleeps or grows tired in their " +
                        "care for the world. Whether or not that is your picture of the divine, what does it stir in you?",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "Al-Ikhlas — Sincerity",
                    SourceReference = "Quran 112:1-4",
                    SourceText =
                        "Say: He is Allah, the One! " +
                        "Allah, the eternally Besought of all! " +
                        "He begetteth not nor was begotten. " +
                        "And there is none comparable unto Him.",
                    Context = "Four short verses said to summarise the entirety of Islamic monotheism. Tradition " +
                        "holds that reciting it three times equals reciting a third of the Quran — a measure of " +
                        "its theological weight, not its word count.",
                    ReflectionPrompt = "What in your life have you treated as ultimate — work, family, a person, " +
                        "an idea? What would it mean to keep that distinct from God (or from what you understand " +
                        "as ultimately real)?",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "An-Nas — Mankind",
                    SourceReference = "Quran 114:1-6",
                    SourceText =
                        "Say: I seek refuge in the Lord of mankind, " +
                        "The King of mankind, " +
                        "The God of mankind, " +
                        "From the evil of the sneaking whisperer, " +
                        "Who whispereth in the hearts of mankind, " +
                        "Of the jinn and of mankind.",
                    Context = "The final chapter of the Quran. A prayer of refuge from the \"whisperer\" — the " +
                        "inner suggestions that pull a person away from their better self. Often paired with the " +
                        "preceding chapter (Al-Falaq) in protective recitation.",
                    ReflectionPrompt = "What inner voice has been whispering at you lately — comparison, " +
                        "self-doubt, resentment? Name it specifically. What would refuge from it look like?",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "Two Verses on Mercy",
                    SourceReference = "Quran 2:286 (excerpt), Quran 39:53 (excerpt)",
                    SourceText =
                        "Allah tasketh not a soul beyond its scope. (2:286) " +
                        "Say: O My slaves who have been prodigal to their own hurt! Despair not of the mercy of " +
                        "Allah, who forgiveth all sins. Lo! He is the Forgiving, the Merciful. (39:53)",
                    Context = "Two short excerpts that frame how the Quran speaks about human limits and divine " +
                        "mercy. The first is a comfort in difficulty; the second is one of the most quoted verses " +
                        "to anyone wrestling with shame.",
                    ReflectionPrompt = "Where in your life have you been told — or told yourself — that you've " +
                        "gone too far to be forgiven? What would it take to hear differently?",
                    Practice = "Forgive someone (silently or aloud) today — including, if needed, yourself.",
                },
            },
        };
        trad.Tracks.Add(t);

        var shortSurahs = new SteepleTrack
        {
            Slug = "short-surahs",
            Name = "Five Short Surahs to Carry With You",
            Description = "Five of the shortest chapters of the Quran — among the first a Muslim child learns by " +
                "heart and recited daily in prayer. Each is only a few lines, yet tradition holds great weight " +
                "in them: time, refuge, sincerity of worship, and the kindness owed to the vulnerable.",
            Level = "beginner",
            DurationDays = 5,
            SourceAttribution = "Marmaduke Pickthall, \"The Meaning of the Glorious Koran\" (1930), public domain.",
            SortOrder = 2,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "Al-Asr — The Declining Day",
                    SourceReference = "Quran 103:1-3",
                    SourceText =
                        "By the declining day, " +
                        "Lo! man is in a state of loss, " +
                        "Save those who believe and do good works, and exhort one another to truth and exhort " +
                        "one another to endurance.",
                    Context = "Three short verses that the scholar al-Shafi'i said held the whole of guidance — if " +
                        "people only reflected on them. Against the backdrop of time slipping away, it names what " +
                        "saves a life from waste: faith, good work, truth, and patient endurance shared with others.",
                    ReflectionPrompt = "If you took seriously that time is \"declining\" — running out — what is " +
                        "one thing you'd stop wasting it on, and one thing you'd give it to instead?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "Al-Falaq — The Daybreak",
                    SourceReference = "Quran 113:1-5",
                    SourceText =
                        "Say: I seek refuge in the Lord of the Daybreak " +
                        "From the evil of that which He created; " +
                        "From the evil of the darkness when it is intense, " +
                        "And from the evil of malignant witchcraft, " +
                        "And from the evil of the envier when he envieth.",
                    Context = "A prayer of protection, recited at the edges of the day. Notice the last line — it " +
                        "asks refuge not only from external harm but from envy, including the corrosive envy that " +
                        "can grow inside the one who prays.",
                    ReflectionPrompt = "Envy is named here as something to seek refuge from. Where has comparison " +
                        "or envy crept into your week? What would \"refuge\" from it actually look like for you?",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "Al-Kafirun — A Clear Word",
                    SourceReference = "Quran 109:1-6",
                    SourceText =
                        "Say: O disbelievers! " +
                        "I worship not that which ye worship; " +
                        "Nor worship ye that which I worship. " +
                        "And I shall not worship that which ye worship. " +
                        "Nor will ye worship that which I worship. " +
                        "Unto you your religion, and unto me my religion.",
                    Context = "Revealed when Muhammad was pressed to compromise his message, this surah draws a " +
                        "clear, calm boundary. Its closing line — \"unto you your religion, and unto me my " +
                        "religion\" — is often cited in discussions of coexistence and freedom of belief.",
                    ReflectionPrompt = "Where do you need to draw a clear, calm boundary in your own life — without " +
                        "hostility, simply naming what is yours and what is not? What makes that hard to say plainly?",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "Al-Ma'un — Small Kindnesses",
                    SourceReference = "Quran 107:1-7",
                    SourceText =
                        "Hast thou observed him who belieth religion? " +
                        "That is he who repelleth the orphan, " +
                        "And urgeth not the feeding of the needy. " +
                        "Ah, woe unto worshippers " +
                        "Who are heedless of their prayer; " +
                        "Who would be seen (at worship) " +
                        "Yet refuse small kindnesses!",
                    Context = "A sharp little chapter that ties real faith to how you treat the powerless. It warns " +
                        "against worship that is for show — prayer performed to be seen, while the orphan is " +
                        "pushed away and the smallest acts of help are withheld.",
                    ReflectionPrompt = "\"Refuse small kindnesses\" — which small kindness have you let slip lately " +
                        "because it felt minor or inconvenient? What is one you could offer today?",
                    Practice = "Do one small, unseen kindness today — one no one will praise you for.",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "Ad-Duha — The Morning Hours",
                    SourceReference = "Quran 93:1-8",
                    SourceText =
                        "By the morning hours " +
                        "And by the night when it is stillest, " +
                        "Thy Lord hath not forsaken thee nor doth He hate thee, " +
                        "And verily the latter portion will be better for thee than the former, " +
                        "And verily thy Lord will give unto thee so that thou wilt be content. " +
                        "Did He not find thee an orphan and protect (thee)? " +
                        "Did He not find thee wandering and direct (thee)? " +
                        "Did He not find thee destitute and enrich (thee)?",
                    Context = "Tradition holds this was revealed after a painful pause in revelation, when " +
                        "Muhammad feared he had been abandoned. It is a gentle reassurance — that the difficult " +
                        "stretch is not the end of the story, and that past rescues are evidence for present hope.",
                    ReflectionPrompt = "Look back at a hard season you came through. How were you \"found\" or " +
                        "helped, even in small ways? What might that memory be telling you about the stretch " +
                        "you're in now?",
                },
            },
        };
        trad.Tracks.Add(shortSurahs);
        return trad;
    }

    // ── Hinduism ──────────────────────────────────────────────────────────

    private static SteepleTradition BuildHinduism()
    {
        var trad = new SteepleTradition
        {
            Slug = "hinduism",
            Name = "Hinduism",
            Description = "The oldest continuous religious tradition on earth, with roots over 3,000 years deep " +
                "in the Indian subcontinent. Hinduism is less a single creed than a family of practices and " +
                "philosophies — Vedic ritual, Bhakti devotion, Yoga, Vedanta, and many more — held together by " +
                "shared texts and a shared sense of dharma.",
            Color = "#EF6C00",
            TeacherNote = "Hinduism is vast and internally diverse; what one school treats as central another " +
                "may interpret very differently. These short readings introduce a few well-loved verses from " +
                "the Bhagavad Gita and the Upanishads. A guru or knowledgeable practitioner can take you " +
                "incomparably further than any introduction can.",
            SortOrder = 3,
        };

        var t = new SteepleTrack
        {
            Slug = "song-celestial",
            Name = "Five Days with the Bhagavad Gita",
            Description = "The Bhagavad Gita is a 700-verse dialogue set on the battlefield between Prince Arjuna " +
                "and the divine charioteer Krishna. We read five of its best-known verses — on the eternal self, " +
                "action without attachment, the inner friend, and surrender.",
            Level = "beginner",
            DurationDays = 5,
            SourceAttribution = "Sir Edwin Arnold, \"The Song Celestial\" (1885), public domain. " +
                "Closing day excerpts the Isha Upanishad, F. Max Müller translation (1879), public domain.",
            SortOrder = 1,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "The Self That Does Not Die",
                    SourceReference = "Bhagavad Gita 2:11-13 (Arnold)",
                    SourceText =
                        "Thou grievest where no grief should be! thou speak'st " +
                        "Words lacking wisdom! for the wise in heart " +
                        "Mourn not for those that live, nor those that die. " +
                        "Nor I, nor thou, nor any one of these, " +
                        "Ever was not, nor ever will not be, " +
                        "For ever and for ever afterwards. " +
                        "All, that doth live, lives always! To man's frame " +
                        "As there come infancy and youth and age, " +
                        "So come there raisings-up and layings-down " +
                        "Of other and of other life-abodes, " +
                        "Which the wise know, and fear not.",
                    Context = "Arjuna is overwhelmed by grief at the prospect of fighting his own relatives. " +
                        "Krishna's first response is to point past the body to something in him that does not " +
                        "come and go — a teaching central to most schools of Hindu thought.",
                    ReflectionPrompt = "What in you feels most permanent — what part of you was the same at age " +
                        "10 as it is now? Sit with that for a moment. What does it tell you about what you fear losing?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "Action Without Attachment",
                    SourceReference = "Bhagavad Gita 2:47 (Arnold)",
                    SourceText =
                        "Let right deeds be Thy motive, not the fruit which comes from them. " +
                        "And live in action! Labour! Make thine acts Thy piety, " +
                        "casting all self aside, contemning gains and merits; " +
                        "equable in good or evil: equability is Yog, is piety!",
                    Context = "One of the most famous verses in the Gita. The teaching is karma yoga — do what " +
                        "is right because it is right, not for the reward. A practical philosophy of action that " +
                        "Gandhi cited as foundational to his life.",
                    ReflectionPrompt = "Think of one task you'll do today. What would it look like to do it well " +
                        "without measuring it by the outcome — without needing it to land for you?",
                    Practice = "Pick one task today. Do it as well as you can, then deliberately let go of how it lands.",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "The Self as Friend, the Self as Foe",
                    SourceReference = "Bhagavad Gita 6:5-6 (Arnold)",
                    SourceText =
                        "Let each man raise the Self by Soul, not trample down his Self, " +
                        "since Soul that is Self's friend may grow Self's foe. " +
                        "Soul is Self's friend when Self doth rule o'er Self, " +
                        "but Self turns enemy if Soul's own Self hates Self as not itself.",
                    Context = "A teaching about the inner relationship — how the part of you that observes can " +
                        "either lift the rest of you or wear it down. The Gita treats this as the central task " +
                        "of a contemplative life.",
                    ReflectionPrompt = "Has your inner voice been a friend or a foe to you this week? What " +
                        "would the friendlier version of it say about the thing you're hardest on yourself for?",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "Surrender",
                    SourceReference = "Bhagavad Gita 18:66 (Arnold)",
                    SourceText =
                        "Cast off all earthly works, and fly to Me! Take refuge here! " +
                        "I will release thee from the bonds of sin. Be of good cheer!",
                    Context = "Often considered the climactic verse of the Gita — the moment Krishna invites " +
                        "Arjuna to set down his striving and trust. Different schools read \"Me\" differently " +
                        "(personal deity, the absolute, the true self), but the gesture is the same: rest.",
                    ReflectionPrompt = "What are you striving with right now that you might be able to set down? " +
                        "Even for a single afternoon — what would it cost to stop carrying it?",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "All This is For Habitation by the Lord",
                    SourceReference = "Isha Upanishad 1 (Müller)",
                    SourceText =
                        "All this, whatsoever moves on earth, is to be hidden in the Lord (the Self). " +
                        "When thou hast surrendered all this, then thou mayest enjoy. " +
                        "Do not covet the wealth of any man.",
                    Context = "The opening verse of the Isha Upanishad, one of the oldest philosophical texts " +
                        "in any tradition. Its central claim — that everything visible is permeated by a single " +
                        "underlying reality — anchors much of Hindu non-dualist thought.",
                    ReflectionPrompt = "Walk somewhere today and try, for sixty seconds, to look at everything " +
                        "as if it shared one underlying life. What changes about how you see it?",
                    Practice = "Take a one-minute walk today and try this — treat everything you see as related, not separate.",
                },
            },
        };
        trad.Tracks.Add(t);

        var upanishads = new SteepleTrack
        {
            Slug = "upanishad-verses",
            Name = "Five Days with the Upanishads",
            Description = "The Upanishads are the philosophical heart of the Vedas — dialogues and aphorisms, some " +
                "older than 700 BCE, that ask what the self really is and how it relates to the whole. We read " +
                "five short, famous passages on seeing oneself in all beings, the Self hidden in the heart, the " +
                "great prayer from unreal to real, \"that thou art,\" and the two birds on one tree.",
            Level = "intermediate",
            DurationDays = 5,
            SourceAttribution = "F. Max Müller, \"The Upanishads\" (Sacred Books of the East, Vols. I & XV, 1879-1884), public domain.",
            SortOrder = 2,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "The Self in All Beings",
                    SourceReference = "Isha Upanishad 6-7",
                    SourceText =
                        "And he who sees all beings in the Self, and the Self in all beings, he never turns away " +
                        "from it. " +
                        "When to a man who understands, the Self has become all beings, what sorrow, what trouble " +
                        "can there be to him who once beheld that unity?",
                    Context = "The Isha Upanishad, whose opening verse closed the Bhagavad Gita track, returns here. " +
                        "Its claim is that liberation is a shift in seeing — recognising the same underlying " +
                        "reality in yourself and in everything else, after which fear and grief lose their grip.",
                    ReflectionPrompt = "Think of someone you find difficult. What would change in how you treat " +
                        "them if you genuinely saw the same life in them that is in you?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "Smaller Than Small, Greater Than Great",
                    SourceReference = "Katha Upanishad 1.2.20",
                    SourceText =
                        "The Self, smaller than small, greater than great, is hidden in the heart of that creature. " +
                        "A man who is free from desires and free from grief, sees the majesty of the Self by the " +
                        "grace of the Creator.",
                    Context = "From the Katha Upanishad, framed as a teaching given by Death himself to a boy named " +
                        "Nachiketas. The paradox — smaller than the smallest, larger than the largest — points at " +
                        "something that can't be measured, only realised when craving and grief quiet down.",
                    ReflectionPrompt = "The verse links seeing clearly to being \"free from desires and free from " +
                        "grief.\" What desire or grief is loudest in you right now? What might quiet underneath it?",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "From the Unreal to the Real",
                    SourceReference = "Brihadaranyaka Upanishad 1.3.28",
                    SourceText =
                        "From the unreal lead me to the real; from darkness lead me to light; from death lead me " +
                        "to immortality.",
                    Context = "One of the oldest and most recited prayers in any living tradition, still chanted " +
                        "daily. Three movements: from illusion to truth, from ignorance to understanding, from " +
                        "what dies to what does not. It is a prayer for clear sight more than for escape.",
                    ReflectionPrompt = "Name your own three: what \"unreal\" thing are you ready to see through, " +
                        "what \"darkness\" do you want light on, and what dying thing are you clinging to?",
                    Practice = "Say the three lines slowly to yourself once today, filling in your own specifics for each.",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "That Thou Art",
                    SourceReference = "Chandogya Upanishad 6.8.7",
                    SourceText =
                        "That which is the subtle essence, in it all that exists has its self. It is the True. " +
                        "It is the Self, and thou, O Svetaketu, art it.",
                    Context = "The famous \"Tat tvam asi\" — \"that thou art\" — spoken by the sage Uddalaka to his " +
                        "son Svetaketu. It is the high-water mark of Hindu non-dualism: the essence at the root " +
                        "of everything is not separate from the one seeking it.",
                    ReflectionPrompt = "Sit for a moment with the possibility that what you're looking for isn't " +
                        "far away or separate from you. If that were true, what would you stop chasing?",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "Two Birds on One Tree",
                    SourceReference = "Mundaka Upanishad 3.1.1",
                    SourceText =
                        "Two birds, inseparable friends, cling to the same tree. One of them eats the sweet " +
                        "fruit, the other looks on without eating.",
                    Context = "A celebrated image: two birds on one branch. Traditionally one bird is the self " +
                        "caught up in tasting life's pleasures and pains, the other a calm witness that simply " +
                        "watches. The path is to recognise the watching bird as your deeper nature.",
                    ReflectionPrompt = "Can you feel both birds in yourself — the one grasping at experiences, and " +
                        "the one quietly watching it all? Spend a minute as the watcher. What do you notice?",
                    Practice = "For one minute today, just watch your own thoughts go by without chasing any of them.",
                },
            },
        };
        trad.Tracks.Add(upanishads);
        return trad;
    }

    // ── Buddhism ──────────────────────────────────────────────────────────

    private static SteepleTradition BuildBuddhism()
    {
        var trad = new SteepleTradition
        {
            Slug = "buddhism",
            Name = "Buddhism",
            Description = "A 2,500-year-old tradition originating with the teachings of Siddhartha Gautama, " +
                "the Buddha, in northern India. Buddhism centers on understanding the causes of suffering and " +
                "the path of practice that ends it. Today it spans Theravada, Mahayana, and Vajrayana lineages " +
                "with hundreds of millions of practitioners.",
            Color = "#F9A825",
            TeacherNote = "Buddhism is a path of practice as much as belief — much of what matters is learned " +
                "by doing it, ideally alongside a teacher and a community (a sangha). These short verses from " +
                "the Dhammapada are an invitation, not a curriculum. If they speak to you, find a meditation " +
                "teacher or group local to you.",
            SortOrder = 4,
        };

        var t = new SteepleTrack
        {
            Slug = "dhammapada-opening",
            Name = "Five Days with the Dhammapada",
            Description = "The Dhammapada is a collection of 423 verses traditionally attributed to the Buddha. " +
                "We read five of its best-known: on the mind that shapes everything, on the cessation of hatred, " +
                "on impermanence, on the heart of practice, and on the eightfold path.",
            Level = "beginner",
            DurationDays = 5,
            SourceAttribution = "F. Max Müller, \"The Dhammapada\" (1881, Sacred Books of the East vol. X), public domain.",
            SortOrder = 1,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "All That We Are",
                    SourceReference = "Dhammapada 1-2",
                    SourceText =
                        "All that we are is the result of what we have thought: it is founded on our thoughts, " +
                        "it is made up of our thoughts. If a man speaks or acts with an evil thought, pain " +
                        "follows him, as the wheel follows the foot of the ox that draws the carriage. " +
                        "All that we are is the result of what we have thought: it is founded on our thoughts, " +
                        "it is made up of our thoughts. If a man speaks or acts with a pure thought, happiness " +
                        "follows him, like a shadow that never leaves him.",
                    Context = "The opening of the Dhammapada — and an opening claim of Buddhist psychology. " +
                        "Mind is treated not as a passive observer but as the origin point of action and " +
                        "experience. What you cultivate inwardly shapes what you live outwardly.",
                    ReflectionPrompt = "Notice one thought that's been visiting you a lot this week. Does it " +
                        "draw a carriage of pain, or a shadow of happiness? What might you do with that knowing?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "Hatred Does Not Cease by Hatred",
                    SourceReference = "Dhammapada 5",
                    SourceText =
                        "For hatred does not cease by hatred at any time: hatred ceases by love, " +
                        "this is an old rule.",
                    Context = "One sentence that Buddhist tradition treats as a complete teaching. It names a " +
                        "specific dynamic — that animosity met with animosity reinforces itself — and points " +
                        "to the only thing that actually interrupts it.",
                    ReflectionPrompt = "Think of someone you're in conflict with. What would meeting them with " +
                        "love (or just unhostility) cost you? What might it open up?",
                    Practice = "Send a kind thought to someone you find difficult — silently is enough.",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "Like Bubbles, Like a Mirage",
                    SourceReference = "Dhammapada 170",
                    SourceText =
                        "Look upon the world as you would on a bubble, look upon it as you would on a mirage: " +
                        "the king of death does not see him who thus looks down upon the world.",
                    Context = "The Buddhist teaching of impermanence (anicca) in compressed form. The image of " +
                        "the bubble or mirage is not a denial of the world's beauty but a recognition that " +
                        "everything passes — clinging to it is what makes its passing hurt.",
                    ReflectionPrompt = "What are you holding tightly that you know is going to change anyway? " +
                        "What would it feel like to hold it just a little more loosely today?",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "Refrain, Do Good, Cleanse",
                    SourceReference = "Dhammapada 183",
                    SourceText =
                        "Not to commit any sin, to do good, and to purify one's mind, " +
                        "that is the teaching of (all) the Awakened.",
                    Context = "Buddhist tradition holds that all the Buddhas of every era reduce to this one " +
                        "verse. Notice the order — refrain from harm, then actively do good, then cultivate the " +
                        "mind. It is a practical sequence, not a vague aspiration.",
                    ReflectionPrompt = "Of those three — refraining from harm, doing good, purifying the mind — " +
                        "which is hardest for you right now? Why?",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "The Best of Paths",
                    SourceReference = "Dhammapada 273-275 (selection)",
                    SourceText =
                        "The best of ways is the eightfold; the best of truths the four words; the best of " +
                        "virtues passionlessness; the best of men he who has eyes to see. " +
                        "This is the way, there is no other that leads to the purifying of intelligence. " +
                        "Go on this way! Everything else is the deceit of Mara (the tempter).",
                    Context = "A pointer to the Buddha's central framework — the Four Noble Truths (suffering, " +
                        "its cause, its cessation, and the path) and the Noble Eightfold Path (right view, " +
                        "right intention, right speech, right action, right livelihood, right effort, right " +
                        "mindfulness, right concentration).",
                    ReflectionPrompt = "Read the eight \"rights\" again — view, intention, speech, action, " +
                        "livelihood, effort, mindfulness, concentration. Which one would you most want to grow " +
                        "in this year? What's one step toward it you could take this week?",
                    Practice = "Pick one of the eight (view/intention/speech/action/livelihood/effort/mindfulness/concentration) and write one sentence about what \"right\" would look like for you in that area.",
                },
            },
        };
        trad.Tracks.Add(t);

        var moreDhammapada = new SteepleTrack
        {
            Slug = "dhammapada-more",
            Name = "Five More Verses from the Dhammapada",
            Description = "A second short walk through the Dhammapada, the best-loved verse collection of the " +
                "Buddhist canon. These five turn from the mind itself to how we act in the world: self-mastery, " +
                "answering anger with love, taking responsibility for our own purity, the trap of victory, and " +
                "the effort no one can make for us.",
            Level = "beginner",
            DurationDays = 5,
            SourceAttribution = "F. Max Müller, \"The Dhammapada\" (1881, Sacred Books of the East vol. X), public domain.",
            SortOrder = 2,
            Lessons = new List<SteepleLesson>
            {
                new()
                {
                    DayNumber = 1,
                    Title = "The Greatest Conqueror",
                    SourceReference = "Dhammapada 103",
                    SourceText =
                        "If one man conquer in battle a thousand times thousand men, and if another conquer " +
                        "himself, he is the greatest of conquerors.",
                    Context = "The Dhammapada repeatedly turns the language of warfare inward. Conquering a million " +
                        "people, it says, is nothing beside the harder, quieter victory of mastering your own " +
                        "impulses — a battle no one else can see you win.",
                    ReflectionPrompt = "What is the inner \"battle\" you keep losing — a habit, a reaction, a " +
                        "craving? What would one small victory over yourself look like this week?",
                },
                new()
                {
                    DayNumber = 2,
                    Title = "Overcome Anger by Love",
                    SourceReference = "Dhammapada 223",
                    SourceText =
                        "Let a man overcome anger by love, let him overcome evil by good; let him overcome the " +
                        "greedy by liberality, the liar by truth.",
                    Context = "A practical formula: each negative force is answered not with its mirror image but " +
                        "with its opposite. Anger is met with love, stinginess with generosity. The teaching is " +
                        "that you defeat these things by refusing to play their game.",
                    ReflectionPrompt = "Pick one item from the list — anger, ill-will, greed, dishonesty — that " +
                        "showed up in you recently. What would its opposite have looked like in that moment?",
                    Practice = "Next time irritation rises today, try answering it (inwardly or outwardly) with one small act of kindness.",
                },
                new()
                {
                    DayNumber = 3,
                    Title = "By Oneself",
                    SourceReference = "Dhammapada 165",
                    SourceText =
                        "By oneself the evil is done, by oneself one suffers; by oneself evil is left undone, by " +
                        "oneself one is purified. Purity and impurity belong to oneself, no one can purify another.",
                    Context = "A bracing statement of responsibility. Buddhism offers a path and a teacher, but this " +
                        "verse insists the actual work is yours — no one can walk it for you, and no one else is " +
                        "to blame for whether you do.",
                    ReflectionPrompt = "Where have you been waiting for someone else to fix something only you can " +
                        "do? What is one step that is genuinely \"by oneself\" — yours to take?",
                },
                new()
                {
                    DayNumber = 4,
                    Title = "Victory Breeds Hatred",
                    SourceReference = "Dhammapada 201",
                    SourceText =
                        "Victory breeds hatred, for the conquered is unhappy. He who has given up both victory " +
                        "and defeat, he, the contented, is happy.",
                    Context = "A warning about winning. Every victory leaves a resentful loser, and the cycle " +
                        "continues. The verse points past the whole contest — the peace of someone who has " +
                        "stopped needing to win at all.",
                    ReflectionPrompt = "Think of a conflict where you wanted to \"win.\" What would it mean to set " +
                        "down both winning and losing here? What might that free up?",
                },
                new()
                {
                    DayNumber = 5,
                    Title = "You Yourself Must Make the Effort",
                    SourceReference = "Dhammapada 276",
                    SourceText =
                        "You yourself must make the effort. The Buddhas are only preachers. The thoughtful who " +
                        "enter the way are freed from the bondage of Mara (the tempter).",
                    Context = "A fitting close: the Buddha presents himself not as a savior but as someone pointing " +
                        "the way. The walking is left to you. \"Mara\" is the personification of temptation and " +
                        "distraction — the pull away from the path.",
                    ReflectionPrompt = "If the effort is genuinely yours to make, what is one concrete \"step on " +
                        "the way\" you could commit to this week — small enough that you'll actually do it?",
                    Practice = "Choose one tiny practice you can repeat daily this week, and do it once today to begin.",
                },
            },
        };
        trad.Tracks.Add(moreDhammapada);
        return trad;
    }
}
