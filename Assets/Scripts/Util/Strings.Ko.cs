using System.Collections.Generic;

/// <summary>
/// Korean text, keyed by the English text it replaces (see <see cref="Loc.T"/>). Format strings keep their
/// {0} placeholders. Keys are matched trimmed and with \n line breaks.
/// LuckyNumber > Check Korean Text lists anything in the data assets that has no entry here.
/// The Korean font (Assets/Art/Fonts/Galmuri11.ttf) is a subset: Tools/Fonts/subset_galmuri.py adds every
/// character used here, so re-run it after adding text with uncommon Hangul.
/// </summary>
public static partial class Strings
{
    public static readonly Dictionary<string, string> Ko = new Dictionary<string, string>
    {
        // ---------- HUD ----------
        ["CLOVER  {0}"] = "클로버  {0}",
        ["LUCK  {0}%"] = "행운  {0}%",
        ["FEVER TIME!   {0}.{1}"] = "피버 타임!   {0}.{1}",

        // ---------- Title and rules ----------
        ["Keep your human lucky, all day long."] = "하루 종일, 나의 인간에게 행운을!",
        ["START THE DAY"] = "하루 시작하기",
        ["HOW TO PLAY"] = "게임 방법",
        ["JINX BOOK"] = "징크스 도감",
        ["GOT IT"] = "알겠어요",
        ["You are the luck fairy: the cursor. Your human has no idea you exist."] =
            "당신은 행운의 요정, 바로 마우스 커서예요.\n당신의 인간은 요정이 있는 줄도 몰라요.",
        ["A dotted line shows where they are about to look.\nBlock the JINX before the line gets there:"] =
            "점선은 인간이 곧 바라볼 곳을 보여 줘요.\n선이 닿기 전에 징크스를 막으세요:",
        ["Let LUCKY signs be seen - never block them.\nClick sparkles for clover and spend it at the Fairy's Rest."] =
            "행운의 징조는 보게 두세요. 절대 막으면 안 돼요!\n반짝이를 클릭해 모은 클로버는 요정의 쉼터에서 써요.",
        ["The luckier their day, the better tonight's lottery ticket."] =
            "하루가 운 좋을수록 오늘 밤 복권도 좋아져요.",
        ["CLICK"] = "클릭",
        ["HOLD"] = "홀드",
        ["DRAG"] = "드래그",
        ["MASH"] = "연타",

        // ---------- Days ----------
        ["DAY {0} OF {1}"] = "{1}일 중 {0}일째",
        ["MONDAY"] = "월요일",
        ["WEDNESDAY"] = "수요일",
        ["FRIDAY THE 13TH"] = "13일의 금요일",
        ["MON"] = "월요일",
        ["WED"] = "수요일",
        ["FRI 13"] = "13일 금요일",
        ["Just an ordinary Monday."] = "그냥 평범한 월요일.",
        ["Midweek. Everything moves a little faster,\nand new jinxes start turning up."] =
            "한 주의 한가운데. 모든 게 조금 빨라지고,\n새로운 징크스가 나타나기 시작해요.",
        ["The unluckiest day of the year.\nFaster gazes, more jinxes at once.\nTonight's ticket is the big one."] =
            "일 년 중 가장 불길한 날.\n시선은 더 빠르고, 징크스는 한꺼번에 몰려와요.\n오늘 밤 복권이 진짜 승부예요.",

        // ---------- Time slots and rooms ----------
        ["MORNING"] = "아침",
        ["COMMUTE"] = "출근길",
        ["DAYTIME"] = "낮",
        ["HOME"] = "집",
        ["STREET"] = "거리",
        ["OFFICE"] = "사무실",
        ["WAKE UP"] = "기상",
        ["BRUSH TEETH"] = "양치",
        ["BREAKFAST"] = "아침 식사",
        ["OFF TO WORK"] = "출근",
        ["ALLEY"] = "골목",
        ["SIDEWALK"] = "인도",
        ["BUS STOP"] = "버스 정류장",
        ["ELEVATOR"] = "엘리베이터",
        ["MY DESK"] = "내 자리",
        ["BREAK ROOM"] = "휴게실",
        ["MEETING"] = "회의",
        ["Hm. Slept surprisingly well."] = "음. 의외로 푹 잤네.",
        ["Weird... today's going strangely well."] = "이상하네... 오늘은 묘하게 잘 풀리는데.",
        ["Maybe I should buy a lottery ticket."] = "복권이나 한 장 사 볼까.",

        // ---------- Play ----------
        ["Lucky sign!"] = "행운의 징조!",
        ["Horseshoe! No harm done"] = "편자 덕분에 무사!",
        ["The Horseshoe caught that one!"] = "편자가 막아 줬어요!",
        ["Scared it off..."] = "놀라서 도망갔어...",
        ["That was LUCKY..."] = "그건 행운이었는데...",
        ["{0} saved the day!"] = "{0} 덕분에 살았어요!",
        ["BLOCKED! +{0}"] = "막았다! +{0}",
        ["JINXED!"] = "부정 탔다!",
        ["STREAK x{0}! +{1}"] = "연속 x{0}! +{1}",
        ["NEW in the jinx book!"] = "징크스 도감에 새로 등록!",
        ["KNOCK!"] = "똑똑!",
        ["COVERED"] = "가림",
        ["FEVER STAR!"] = "피버 스타!",
        ["FEVER TIME!  Time stops - grab every sparkle!"] = "피버 타임!  시간이 멈췄어요 - 반짝이를 모두 잡아요!",
        ["Fever over!  +{0} clover"] = "피버 끝!  클로버 +{0}",
        ["Fever over!"] = "피버 끝!",
        ["*yaaawn*"] = "*하아암*",
        ["nom"] = "냠",
        ["~ la ~"] = "~ 랄라 ~",
        ["clack"] = "타닥",
        ["ahh"] = "후아",

        // ---------- Fairy's Rest ----------
        ["FAIRY'S REST"] = "요정의 쉼터",
        ["Nothing for sale right now.\nEvery upgrade is yours and your items are still working."] =
            "지금은 살 수 있는 게 없어요.\n업그레이드는 모두 샀고, 아이템도 아직 효과가 남아 있어요.",
        ["Clover: {0}"] = "클로버: {0}",
        ["MAX"] = "최대",
        ["UPGRADED"] = "강화 완료",
        ["BOUGHT"] = "구매 완료",
        ["OWNED"] = "보유 중",
        ["CONTINUE"] = "계속",
        ["Big Hand"] = "큰 손",
        ["Swift Wings"] = "날쌘 날개",
        ["Lucky Eye"] = "행운의 눈",
        ["Clover Charm"] = "클로버 부적",
        ["Steady Palm"] = "든든한 손바닥",
        ["Lucky Streak"] = "행운의 연속",
        ["Fever Hourglass"] = "피버 모래시계",
        ["Star Magnet"] = "별 자석",
        ["Clover Pouch"] = "클로버 주머니",
        ["Morning Coffee"] = "모닝 커피",
        ["Spare Charm"] = "여분 부적",
        ["Lucky Ticket"] = "행운의 복권",
        ["Horseshoe"] = "편자",
        ["Click area on jinxes and handles +30%"] = "징크스와 손잡이의 클릭 범위 +30%",
        ["Lucky signs get a green outline today"] = "오늘 하루 행운의 징조에 초록 테두리",
        ["Auto-blocks 1 jinx per time slot"] = "시간대마다 징크스 1개 자동 차단",
        ["HOLD covered before the gaze = blocked at once"] = "미리 홀드로 가리면 즉시 차단",
        ["Auto-blocks 1 more jinx, kept until used"] = "자동 차단 1회 추가 (쓸 때까지 유지)",
        ["Forgives 1 covered lucky sign today"] = "오늘 가린 행운의 징조 1번 봐줌",
        ["Gaze takes +{0:0.##}s to arrive"] = "시선 도착 시간 +{0:0.##}초",
        ["Gaze {0:0}% slower for the rest of today"] = "오늘 하루 시선 {0:0}% 느리게",
        ["+{0:0.#}% luck in tonight's draw"] = "오늘 밤 추첨에 행운 +{0:0.#}%",
        ["Every {0} jinxes blocked in a row: +{1} clover"] = "{0}연속 차단마다 클로버 +{1}",
        ["Sparkles give +{0} -> +{1} clover"] = "반짝이 클로버 +{0} -> +{1}",
        ["Fever Time {0:0}s -> {1:0}s"] = "피버 타임 {0:0}초 -> {1:0}초",
        ["Fever Stars x{0:0.#} -> x{1:0.#} as often"] = "피버 스타 출현 x{0:0.#} -> x{1:0.#}",

        // ---------- Jinx book ----------
        ["JINX BOOK   {0} / {1}"] = "징크스 도감   {0} / {1}",
        ["CLOSE"] = "닫기",
        ["{0}  (LUCKY)"] = "{0}  (행운)",
        ["Not met yet."] = "아직 만나지 못했어요.",

        // ---------- Lottery night ----------
        ["NEW IN THE JINX BOOK  {0}"] = "징크스 도감에 새로 추가  {0}",
        ["Nothing new for the jinx book today."] = "오늘은 도감에 새로 추가된 게 없어요.",
        ["Today:"] = "오늘:",
        ["{0} lucky sign"] = "행운의 징조 {0}개",
        ["{0} lucky signs"] = "행운의 징조 {0}개",
        ["{0} jinx"] = "징크스 {0}개",
        ["{0} jinxes"] = "징크스 {0}개",
        ["more in the JINX BOOK"] = "도감에서 더 보기",
        ["Jinx book {0}/{1}"] = "징크스 도감 {0}/{1}",
        ["THE WEEK'S JACKPOT!!!"] = "이번 주 잭팟!!!",
        ["JACKPOT!!!"] = "잭팟!!!",
        ["A lucky week. \"Not bad at all.\""] = "운 좋은 한 주. \"꽤 괜찮았어.\"",
        ["A small win. \"Lucky day.\""] = "소소한 당첨. \"운 좋은 날이네.\"",
        ["Nothing. \"Still, I made it through Friday the 13th.\""] = "꽝. \"그래도 13일의 금요일을 무사히 넘겼어.\"",
        ["Nothing. \"Not a bad day, though.\""] = "꽝. \"그래도 나쁘지 않은 하루였어.\"",
        ["...what a week."] = "...무슨 한 주가 이래.",
        ["...oh no."] = "...이럴 수가.",
        ["(+{0:0} ticket)"] = "(+{0:0} 복권)",
        ["THIS WEEK'S BIG DRAW"] = "이번 주 대추첨",
        ["{0}   Week luck {1:0}%{2}"] = "{0}   주간 행운 {1:0}%{2}",
        ["PLAY AGAIN"] = "다시 하기",
        ["{0} NIGHT'S DRAW"] = "{0} 밤의 추첨",
        ["{0}   Grade {1}   Luck {2:0}%{3}   Blocked {4}   Missed {5}"] =
            "{0}   등급 {1}   행운 {2:0}%{3}   차단 {4}   놓침 {5}",
        ["ON TO WEDNESDAY"] = "수요일로",
        ["ON TO FRIDAY"] = "금요일로",

        // ---------- Where a superstition comes from ----------
        ["Western"] = "서양",
        ["East Asia"] = "동아시아",
        ["Folk"] = "민간 신앙",
        ["Irish"] = "아일랜드",
        ["Europe"] = "유럽",
        ["Japan"] = "일본",
        ["UK"] = "영국",
        ["Korea"] = "한국",
        ["China"] = "중국",

        // ---------- Jinxes and lucky signs: name, book line ----------
        ["Black Cat"] = "검은 고양이",
        ["Linked to witches in medieval Europe. (In parts of the UK it's actually lucky!)"] =
            "중세 유럽에선 마녀와 엮였다. (영국 일부에선 행운!)",
        ["Bus No. 44"] = "44번 버스",
        ["Double 4s - a number many in Korea, China and Japan would rather skip."] =
            "4가 두 개 - 한국, 중국, 일본에선 피하고 싶은 숫자.",
        ["Bus No. 77"] = "77번 버스",
        ["Double sevens - a lucky ride."] = "7이 두 개 - 운 좋은 버스.",
        ["Friday the 13th"] = "13일의 금요일",
        ["The unluckiest date on the Western calendar."] = "서양 달력에서 가장 불길한 날.",
        ["7:11 on the Clock"] = "시계의 7:11",
        ["7 and 11 are the winning first rolls in dice games."] = "주사위 게임에서 첫판에 7이나 11이 나오면 승리.",
        ["7:44 on the Clock"] = "시계의 7:44",
        ["Two 4s at once - double the bad luck in East Asia."] = "4가 두 번 - 동아시아에선 불운도 두 배.",
        ["Bubbles in Coffee"] = "커피 속 거품",
        ["Bubbles floating in your coffee mean money is on its way."] = "커피에 뜬 거품은 돈이 들어올 징조.",
        ["Heads-up Coin"] = "앞면 동전",
        ["Find a penny, pick it up, all day long you'll have good luck."] = "동전을 주우면 하루 종일 행운이 따른다.",
        ["Tails-up Coin"] = "뒷면 동전",
        ["Only pick up a penny if it's heads up."] = "동전은 앞면일 때만 주워야 한다.",
        ["Stepping on a Crack"] = "보도 틈 밟기",
        ["\"Step on a crack, break your mother's back.\""] = "\"틈을 밟으면 엄마 허리가 부러진대!\"",
        ["13th Floor"] = "13층",
        ["Many buildings skip the 13th floor entirely."] = "13층을 아예 건너뛰는 건물이 많다.",
        ["4th Floor"] = "4층",
        ["Many buildings in Korea, China and Japan label the 4th floor \"F\" instead."] =
            "4층 대신 \"F\"라고 쓰는 건물이 많다.",
        ["7th Floor"] = "7층",
        ["Lucky seven - a good floor to work on."] = "행운의 7 - 일하기 좋은 층.",
        ["Four-leaf Clover"] = "네잎클로버",
        ["Only about 1 in 5,000 clovers has four leaves - finding one is pure luck."] =
            "네 잎은 5,000개 중 하나꼴 - 찾는 것 자체가 행운.",
        ["Upside-down Horseshoe"] = "거꾸로 걸린 편자",
        ["Hung points-down, a horseshoe lets all its luck run out."] = "끝이 아래로 향하면 행운이 다 흘러나간다.",
        ["Upright Horseshoe"] = "바로 걸린 편자",
        ["Hung points-up, a horseshoe holds your luck in."] = "끝이 위로 향하면 행운을 담아 둔다.",
        ["Crossed Knives"] = "엇갈린 칼",
        ["Crossed knives on the table are said to bring a quarrel."] = "식탁 위에 엇갈린 칼은 다툼을 부른다고 한다.",
        ["\"Going great today\""] = "\"오늘 일 잘 풀리네\"",
        ["Said something too optimistic? Knock on wood so you don't jinx it."] =
            "섣불리 장담했다면? 부정 타지 않게 나무를 두드리자.",
        ["Walking Under a Ladder"] = "사다리 밑 지나가기",
        ["A leaning ladder forms a triangle - breaking it was said to tempt fate."] =
            "기댄 사다리의 삼각형을 깨면 운명을 시험하는 거라 했다.",
        ["Ladybug"] = "무당벌레",
        ["A ladybug crawling by is a sign of good luck - never shoo one away."] =
            "기어가는 무당벌레는 행운의 징조 - 절대 쫓아내지 말 것.",
        ["Beckoning Cat"] = "마네키네코",
        ["The maneki-neko's waving paw beckons good fortune and customers."] = "손짓하는 앞발로 복과 손님을 불러온다.",
        ["A Single Magpie"] = "까치 한 마리",
        ["From the rhyme: \"One for sorrow, two for joy.\""] = "영국 동요에서: \"하나는 슬픔, 둘은 기쁨.\"",
        ["Two Magpies"] = "까치 두 마리",
        ["\"...two for joy.\" A pair of magpies is a good sign."] = "\"...둘은 기쁨.\" 까치 한 쌍은 좋은 징조.",
        ["Broken Mirror"] = "깨진 거울",
        ["Breaking a mirror brings seven years of bad luck."] = "거울을 깨면 7년 동안 불운이 따른다.",
        ["6:44 on the Phone"] = "휴대폰의 6:44",
        ["4 sounds like the word for \"death\" in Korean, Chinese and Japanese."] =
            "4는 한국어, 중국어, 일본어에서 \"죽음\"과 발음이 같다.",
        ["7:07 on the Phone"] = "휴대폰의 7:07",
        ["Seven is the luckiest number in Western culture."] = "7은 서양에서 가장 운 좋은 숫자.",
        ["Name in Red Ink"] = "빨간 펜으로 쓴 이름",
        ["Writing a living person's name in red is unlucky in Korea - red ink was used for the dead."] =
            "산 사람 이름을 빨간색으로 쓰면 불길 - 죽은 이를 쓰던 색.",
        ["Sales of 888"] = "매출 888",
        ["8 sounds like \"prosper\" in Chinese - 888 is triple fortune."] =
            "8은 중국어로 \"번창\"과 발음이 비슷 - 888은 세 배의 복.",
        ["Spilled Salt"] = "쏟은 소금",
        ["Spilling salt is unlucky - toss a pinch over your left shoulder to blind the devil."] =
            "쏟았다면 한 줌을 왼쪽 어깨 너머로 던져 악마를 쫓자.",
        ["Thirteen at a Table"] = "식탁의 13명",
        ["Thirteen at the table recalls the Last Supper - the 13th guest is said to be doomed."] =
            "13명의 식탁은 최후의 만찬을 떠올리게 해 불길하다.",
        ["Unanswered Sneeze"] = "대꾸 없는 재채기",
        ["\"Bless you!\" was once said to keep the soul from escaping with the sneeze."] =
            "\"신의 축복을!\"은 재채기로 영혼이 빠져나가는 걸 막는 말.",
        ["Umbrella Opened Indoors"] = "실내에서 편 우산",
        ["Opening an umbrella indoors invites bad luck."] = "실내에서 우산을 펴면 불운을 부른다.",
        ["$6.66"] = "$6.66",
        ["666 is the Number of the Beast."] = "666은 짐승의 숫자.",
        ["$7.77"] = "$7.77",
        ["Triple sevens - the jackpot number."] = "7이 세 개 - 잭팟 숫자.",

        // ---------- Hints over the jinxes (the first word is coloured as the verb) ----------
        ["CLICK to flip"] = "클릭해서 뒤집기",
        ["CLICK to stir"] = "클릭해서 젓기",
        ["CLICK to pick"] = "클릭해서 따기",
        ["CLICK to uncross"] = "클릭해서 떼어 놓기",
        ["CLICK to shoo"] = "클릭해서 쫓기",
        ["CLICK to stop it"] = "클릭해서 멈추기",
        ["CLICK to call a friend"] = "클릭해서 친구 부르기",
        ["CLICK to catch"] = "클릭해서 잡기",
        ["CLICK to swap pens"] = "클릭해서 펜 바꾸기",
        ["CLICK to erase"] = "클릭해서 지우기",
        ["CLICK to add a chair"] = "클릭해서 의자 놓기",
        ["CLICK to say\n\"bless you\""] = "클릭해서\n\"신의 축복을!\"",
        ["HOLD to cover"] = "홀드해서 가리기",
        ["DRAG the yarn away"] = "드래그해서 털실 옮기기",
        ["DRAG the mat over it"] = "드래그해서 매트 덮기",
        ["DRAG the finger"] = "드래그해서 손가락 옮기기",
        ["DRAG it aside"] = "드래그해서 치우기",
        ["DRAG a pinch over\nhis left shoulder"] = "드래그해서 소금 한 줌을\n왼쪽 어깨 너머로",
        ["DRAG a coin in"] = "드래그해서 동전 넣기",
        ["MASH the desk"] = "연타해서 책상 두드리기",
        ["MASH to keep shut"] = "연타해서 접어 두기",

        // Drag handles (shown only without handle art) and drop zones
        ["YARN"] = "털실",
        ["MAT"] = "매트",
        ["FINGER"] = "손가락",
        ["PINCH"] = "한 줌",
        ["COIN"] = "동전",
        ["LURE\nHERE"] = "여기로\n유인",
        ["MOVE\nHERE"] = "여기로\n옮기기",
        ["LEFT\nSHOULDER"] = "왼쪽\n어깨",
        ["14"] = "14",
        ["5"] = "5",
        ["8"] = "8",
    };
}
