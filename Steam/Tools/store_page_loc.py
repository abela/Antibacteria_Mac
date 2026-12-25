"""AntiBacteria store page texts in every Steam language the game supports (English set of 25 Dec 2026, ANTB-35).

Mode, companion and strain names are the ones the game itself uses (LocalizationFile.json).
Run: python3 Tools/store_page_loc.py [out dir]  -> store_page_loc.json (Steamworks > Localization > Upload) and StorePage.md
Georgian is not a Steam store language, so it is not here.
"""
import json
import os
import sys

ITEM = "1421727"
IMG = '[p align=&quot;center&quot;][img src=&quot;{STEAM_APP_IMAGE}/extras/%s&quot;][/img][/p]'

# short; h1, p1; h2, p2; h3, p3; h4, modes (name, text) x5; h5, features x6
T = {
"french": dict(
    short="Un roguelite bullet hell twin-stick sous l'œil du microscope. Vous êtes une petite cellule face à des nuées infinies de bactéries. Traversez 50 salles, cumulez les atouts, esquivez des murs de balles et terrassez cinq boss géants. Soyez le remède.",
    h1="Une seule cellule. Tout le reste veut votre peau.",
    p1="AntiBacteria est un twin-stick shooter en vue de dessus et en trois couleurs. Vous êtes une simple cellule sous l'objectif, et tout autour de vous, la lame se remplit. Un stick pour bouger, l'autre pour tirer : trouvez la faille entre les balles avant qu'elle ne se referme.",
    h2="Une aventure roguelike de 50 salles",
    p2="Nettoyez une salle, choisissez un atout parmi trois, allez plus loin. Les atouts se cumulent : un petit pistolet à bouchon peut finir par remplir tout l'écran. Un compagnon miniature, Microbe ami, se bat à vos côtés. Et quand les 50 salles vous paraissent trop tranquilles, dix niveaux de Mutation se chargent du contraire.",
    h3="Cinq boss géants",
    p3="Ils tiennent à peine sous l'objectif, et chacun remplit l'arène de ses propres motifs de balles. Apprenez le motif, faufilez-vous et continuez de tirer pendant qu'ils tombent en morceaux.",
    h4="D'autres façons de jouer",
    modes=[("Campagne :", "cinq mondes, niveau après niveau, avec des médailles de bronze, d'argent et d'or à décrocher."),
           ("Roguelike :", "50 salles et une combinaison d'atouts différente à chaque partie."),
           ("Défi du jour :", "une partie par jour, la même pour tout le monde, avec un twist quotidien et son propre classement."),
           ("Capture du drapeau :", "foncez d'anneau en anneau avant que la nuée ne vous rattrape."),
           ("Peace Walker :", "ramassez les drapeaux pendant que vos poursuivants se rapprochent.")],
    h5="Pour les parties courtes et les longues soirées",
    feats=["20 types de bactéries, chacun avec sa façon de bouger et d'attaquer", "Des souches à débloquer qui changent vos débuts de partie", "15 palettes de couleurs, dont une adaptée aux daltoniens", "Prise en charge complète de la manette", "Succès Steam, classements et sauvegardes Cloud", "15 langues"]),
"german": dict(
    short="Ein Twin-Stick-Bullet-Hell-Roguelite unter dem Mikroskop. Du bist eine kleine Zelle gegen endlose Bakterienschwärme. Kämpf dich durch 50 Räume, kombiniere Vorteile, weiche Wänden aus Kugeln aus und besiege fünf riesige Bosse. Sei das Heilmittel.",
    h1="Eine Zelle. Alles andere will dich loswerden.",
    p1="AntiBacteria ist ein Twin-Stick-Shooter in der Draufsicht und in drei Farben. Du bist eine einzelne Zelle unter der Linse, und um dich herum füllt sich der Objektträger. Mit einem Stick bewegst du dich, mit dem anderen schießt du: Finde die Lücke im Muster, bevor sie sich schließt.",
    h2="Ein Roguelike-Lauf durch 50 Räume",
    p2="Räum einen Raum leer, wähl einen von drei Vorteilen, dring tiefer vor. Vorteile addieren sich: Was als Erbsenpistole beginnt, füllt am Ende vielleicht den ganzen Bildschirm. Ein kleiner Begleiter, der Keimkumpel, kämpft an deiner Seite. Und wenn sich 50 Räume zu sicher anfühlen, sorgen zehn Mutationsstufen dafür, dass das nicht so bleibt.",
    h3="Fünf riesige Bosse",
    p3="Sie passen kaum unter die Linse, und jeder füllt die Arena mit eigenen Kugelmustern. Lerne das Muster, schlüpf hindurch und schieß weiter, während sie Stück für Stück zerfallen.",
    h4="Noch mehr Spielmodi",
    modes=[("Kampagne:", "fünf Welten, Level für Level, mit Medaillen in Bronze, Silber und Gold."),
           ("Roguelike:", "50 Räume und jedes Mal ein anderer Build."),
           ("Tageslauf:", "ein Lauf pro Tag, für alle derselbe, mit täglicher Wendung und eigener Bestenliste."),
           ("Flaggenjagd:", "rase von Ring zu Ring, bevor dich der Schwarm erwischt."),
           ("Peace Walker:", "sammle die Flaggen ein, während die Verfolger näher rücken.")],
    h5="Für kurze Läufe und lange Abende",
    feats=["20 Bakterienarten, jede mit eigener Bewegung und eigenem Angriff", "Freischaltbare Stämme, die deinen Start in einen Lauf verändern", "15 Farbpaletten, eine davon für Farbenblinde geeignet", "Volle Controller-Unterstützung", "Steam-Errungenschaften, Bestenlisten und Cloud-Speicherstände", "15 Sprachen"]),
"italian": dict(
    short="Un roguelite bullet hell twin-stick ambientato sotto un microscopio. Sei una piccola cellula contro sciami infiniti di batteri. Supera 50 stanze, accumula vantaggi, schiva muri di proiettili e abbatti cinque boss giganti. Sii la cura.",
    h1="Una cellula. Tutto il resto ti vuole fuori dai piedi.",
    p1="AntiBacteria è uno sparatutto twin-stick con visuale dall'alto e tre soli colori. Sei una singola cellula sotto la lente, e il vetrino intorno a te si sta riempiendo. Con una levetta ti muovi, con l'altra spari: trova il varco tra i proiettili prima che si chiuda.",
    h2="Una partita roguelike da 50 stanze",
    p2="Ripulisci una stanza, scegli un vantaggio su tre, vai più a fondo. I vantaggi si sommano: una pistoletta da nulla può finire per riempire tutto lo schermo. Un piccolo compagno, Germe amico, combatte al tuo fianco. E quando 50 stanze ti sembrano troppo tranquille, ci pensano dieci livelli di Mutazione.",
    h3="Cinque boss giganti",
    p3="Entrano a malapena sotto la lente, e ognuno riempie l'arena con i propri schemi di proiettili. Impara lo schema, passaci in mezzo e continua a sparare mentre cadono a pezzi.",
    h4="Altri modi di giocare",
    modes=[("Campagna:", "cinque mondi, livello dopo livello, con medaglie di bronzo, d'argento e d'oro da conquistare."),
           ("Roguelike:", "50 stanze e una build diversa ogni volta."),
           ("Sfida del giorno:", "una partita al giorno, uguale per tutti, con una variante quotidiana e una classifica dedicata."),
           ("Cattura la bandiera:", "corri di anello in anello prima che lo sciame ti raggiunga."),
           ("Pacifista:", "raccogli le bandiere mentre gli inseguitori si avvicinano.")],
    h5="Per partite brevi e serate lunghe",
    feats=["20 tipi di batteri, ognuno con il suo modo di muoversi e attaccare", "Ceppi da sbloccare che cambiano l'inizio della partita", "15 tavolozze di colori, una adatta ai daltonici", "Supporto completo per il controller", "Achievement di Steam, classifiche e salvataggi nel Cloud", "15 lingue"]),
"spanish": dict(
    short="Un roguelite bullet hell de doble stick bajo el microscopio. Eres una pequeña célula contra enjambres infinitos de bacterias. Supera 50 salas, acumula ventajas, esquiva muros de balas y derrota a cinco jefes gigantes. Sé la cura.",
    h1="Una célula. Todo lo demás quiere acabar contigo.",
    p1="AntiBacteria es un shooter de doble stick con vista cenital y solo tres colores. Eres una única célula bajo la lente, y el portaobjetos se va llenando a tu alrededor. Con un stick te mueves y con el otro disparas: encuentra el hueco entre las balas antes de que se cierre.",
    h2="Una partida roguelike de 50 salas",
    p2="Limpia una sala, elige una de tres ventajas y sigue adelante. Las ventajas se acumulan: lo que empieza como una pistolita de juguete puede acabar llenando toda la pantalla. Un pequeño compañero, Germen amigo, lucha a tu lado. Y cuando 50 salas te parezcan demasiado tranquilas, diez niveles de Mutación lo arreglarán.",
    h3="Cinco jefes gigantes",
    p3="Apenas caben bajo la lente, y cada uno llena la arena con sus propios patrones de balas. Aprende el patrón, cuélate por él y sigue disparando mientras se caen a pedazos.",
    h4="Más formas de jugar",
    modes=[("Campaña:", "cinco mundos, nivel a nivel, con medallas de bronce, plata y oro por ganar."),
           ("Roguelike:", "50 salas y una build distinta cada vez."),
           ("Reto diario:", "una partida al día, la misma para todos, con un giro diario y su propia clasificación."),
           ("Captura la bandera:", "corre de anillo en anillo antes de que te alcance el enjambre."),
           ("Peace Walker:", "recoge las banderas mientras tus perseguidores se acercan.")],
    h5="Para partidas cortas y noches largas",
    feats=["20 tipos de bacterias, cada uno con su forma de moverse y atacar", "Cepas desbloqueables que cambian el inicio de la partida", "15 paletas de colores, una de ellas apta para daltónicos", "Compatibilidad total con mando", "Logros de Steam, clasificaciones y guardado en la nube", "15 idiomas"]),
"portuguese": dict(
    short="Um roguelite bullet hell de dois analógicos, visto ao microscópio. És uma pequena célula contra enxames infinitos de bactérias. Atravessa 50 salas, acumula vantagens, esquiva-te de paredes de balas e derrota cinco chefes gigantes. Sê a cura.",
    h1="Uma célula. Tudo o resto quer acabar contigo.",
    p1="AntiBacteria é um twin-stick shooter visto de cima e a três cores. És uma única célula debaixo da lente, e a lâmina à tua volta está a encher-se. Com um analógico moves-te, com o outro disparas: encontra a abertura entre as balas antes que ela se feche.",
    h2="Uma partida roguelike de 50 salas",
    p2="Limpa uma sala, escolhe uma de três vantagens e vai mais fundo. As vantagens acumulam-se: o que começa como uma pistola de brincar pode acabar por encher o ecrã inteiro. Um pequeno companheiro, o Germe amigo, luta ao teu lado. E quando 50 salas te parecerem demasiado seguras, dez níveis de Mutação tratam do assunto.",
    h3="Cinco chefes gigantes",
    p3="Mal cabem debaixo da lente, e cada um enche a arena com os seus próprios padrões de balas. Aprende o padrão, passa por entre as balas e continua a disparar enquanto eles se desfazem pedaço a pedaço.",
    h4="Mais formas de jogar",
    modes=[("Campanha:", "cinco mundos, nível a nível, com medalhas de bronze, prata e ouro para conquistar."),
           ("Roguelike:", "50 salas e uma combinação de vantagens diferente de cada vez."),
           ("Desafio diário:", "uma partida por dia, igual para todos, com uma reviravolta diária e a sua própria classificação."),
           ("Captura a bandeira:", "corre de anel em anel antes que o enxame te apanhe."),
           ("Pacifista:", "apanha as bandeiras enquanto os perseguidores se aproximam.")],
    h5="Para partidas curtas e serões longos",
    feats=["20 tipos de bactérias, cada um com a sua forma de se mover e atacar", "Estirpes para desbloquear que mudam o início da partida", "15 paletas de cores, uma delas adequada a daltónicos", "Suporte total para comando", "Proezas do Steam, classificações e gravações na Cloud", "15 idiomas"]),
"czech": dict(
    short="Twin-stick bullet hell roguelite pod mikroskopem. Jsi jedna malá buňka proti nekonečným rojům bakterií. Prostřílej se 50 místnostmi, skládej perky, uhýbej stěnám střel a poraz pět obřích bossů. Buď lékem.",
    h1="Jedna buňka. Všechno ostatní se tě chce zbavit.",
    p1="AntiBacteria je twin-stick střílečka s pohledem shora a ve třech barvách. Jsi jediná buňka pod čočkou a sklíčko kolem tebe se plní. Jednou páčkou se hýbeš, druhou střílíš: najdi mezeru mezi střelami dřív, než se zavře.",
    h2="Roguelike běh na 50 místností",
    p2="Vyčisti místnost, vyber jeden ze tří perků a jdi hlouběji. Perky se sčítají, takže z obyčejné vzduchovky může být zbraň, která zaplní celou obrazovku. Po tvém boku bojuje malý společník, Bacil kámoš. A když ti 50 místností začne připadat bezpečných, postará se o to deset úrovní Mutace.",
    h3="Pět obřích bossů",
    p3="Pod čočku se sotva vejdou a každý zaplní arénu vlastními vzory střel. Nauč se vzor, prokličkuj jím a střílej dál, zatímco se rozpadají kus po kuse.",
    h4="Další způsoby, jak hrát",
    modes=[("Kampaň:", "pět světů, úroveň za úrovní, s bronzovými, stříbrnými a zlatými medailemi."),
           ("Roguelike:", "50 místností a pokaždé jiná kombinace perků."),
           ("Denní výzva:", "jeden běh denně, pro všechny stejný, s denním zvratem a vlastním žebříčkem."),
           ("Ukořisti vlajku:", "prolétávej z kruhu do kruhu, než tě roj dostihne."),
           ("Mírumilovný:", "sbírej vlajky, zatímco se pronásledovatelé blíží.")],
    h5="Na krátké běhy i dlouhé večery",
    feats=["20 druhů bakterií, každý se pohybuje a útočí po svém", "Kmeny k odemčení, které změní začátek běhu", "15 barevných palet včetně jedné vhodné pro barvoslepé", "Plná podpora ovladače", "Achievementy, žebříčky a ukládání do Steam Cloudu", "15 jazyků"]),
"dutch": dict(
    short="Een twin-stick bullet hell roguelite onder de microscoop. Je bent één kleine cel tegen eindeloze zwermen bacteriën. Vecht je door 50 kamers, stapel perks, ontwijk muren van kogels en versla vijf gigantische bazen. Wees het medicijn.",
    h1="Eén cel. Al het andere wil van je af.",
    p1="AntiBacteria is een twin-stick shooter van bovenaf, in drie kleuren. Je bent één cel onder de lens, en het glaasje om je heen loopt vol. Met de ene stick beweeg je, met de andere schiet je: vind het gat in het patroon voordat het dichtgaat.",
    h2="Een roguelike-run van 50 kamers",
    p2="Maak een kamer leeg, kies een van drie perks en ga dieper. Perks stapelen zich op, dus wat begint als een erwtenschieter kan uiteindelijk het hele scherm vullen. Een klein maatje, Bacillemaatje, vecht aan je zijde. En als 50 kamers te veilig aanvoelen, zorgen tien Mutatieniveaus dat dat niet zo blijft.",
    h3="Vijf gigantische bazen",
    p3="Ze passen amper onder de lens, en elke baas vult de arena met zijn eigen kogelpatronen. Leer het patroon, glip erdoorheen en blijf schieten terwijl ze stukje bij beetje uit elkaar vallen.",
    h4="Meer manieren om te spelen",
    modes=[("Campagne:", "vijf werelden, level voor level, met bronzen, zilveren en gouden medailles."),
           ("Roguelike:", "50 kamers en elke keer een andere build."),
           ("Dagelijkse run:", "één run per dag, voor iedereen dezelfde, met een dagelijkse twist en een eigen ranglijst."),
           ("Verover de vlag:", "race van ring naar ring voordat de zwerm je inhaalt."),
           ("Vredeswandelaar:", "verzamel de vlaggen terwijl je achtervolgers dichterbij komen.")],
    h5="Voor korte runs en lange avonden",
    feats=["20 soorten bacteriën, elk met een eigen manier van bewegen en aanvallen", "Stammen om te ontgrendelen die het begin van je run veranderen", "15 kleurenpaletten, waarvan één geschikt voor kleurenblinden", "Volledige controllerondersteuning", "Steam-prestaties, ranglijsten en Cloud-opslag", "15 talen"]),
"polish": dict(
    short="Twin-stickowy roguelite bullet hell pod mikroskopem. Jesteś jedną małą komórką przeciwko nieskończonym rojom bakterii. Przebij się przez 50 pokojów, łącz perki, unikaj ścian pocisków i pokonaj pięciu gigantycznych bossów. Bądź lekarstwem.",
    h1="Jedna komórka. Cała reszta chce się ciebie pozbyć.",
    p1="AntiBacteria to twin-stick shooter z widokiem z góry i w trzech kolorach. Jesteś pojedynczą komórką pod soczewką, a szkiełko wokół ciebie się zapełnia. Jedną gałką się poruszasz, drugą strzelasz: znajdź lukę między pociskami, zanim się zamknie.",
    h2="Roguelike'owa wyprawa przez 50 pokojów",
    p2="Wyczyść pokój, wybierz jeden z trzech perków i idź głębiej. Perki się kumulują, więc zwykła pukawka może w końcu zapełnić cały ekran. U twojego boku walczy mały towarzysz, Kumpel. A gdy 50 pokojów zacznie wydawać się bezpiecznych, zadba o to dziesięć poziomów Mutacji.",
    h3="Pięciu gigantycznych bossów",
    p3="Ledwo mieszczą się pod soczewką, a każdy zapełnia arenę własnymi wzorami pocisków. Poznaj wzór, prześlizgnij się przez niego i strzelaj dalej, gdy rozpadają się kawałek po kawałku.",
    h4="Więcej sposobów gry",
    modes=[("Kampania:", "pięć światów, poziom po poziomie, z brązowymi, srebrnymi i złotymi medalami do zdobycia."),
           ("Roguelike:", "50 pokojów i za każdym razem inny build."),
           ("Dzienne wyzwanie:", "jedna gra dziennie, taka sama dla wszystkich, z codziennym zwrotem akcji i własnym rankingiem."),
           ("Zdobądź flagę:", "pędź od pierścienia do pierścienia, zanim dopadnie cię rój."),
           ("Pacyfista:", "zbieraj flagi, gdy pościg jest coraz bliżej.")],
    h5="Na krótkie partie i długie wieczory",
    feats=["20 rodzajów bakterii, każdy porusza się i atakuje po swojemu", "Szczepy do odblokowania, które zmieniają początek gry", "15 palet kolorów, w tym jedna dla daltonistów", "Pełna obsługa kontrolera", "Osiągnięcia Steam, rankingi i zapisy w Cloud", "15 języków"]),
"russian": dict(
    short="Твин-стик рогалик в духе bullet hell, и всё это под микроскопом. Вы одна маленькая клетка против бесконечных роёв бактерий. Пробейтесь через 50 комнат, собирайте улучшения, уклоняйтесь от стен пуль и победите пятерых гигантских боссов. Станьте лекарством.",
    h1="Одна клетка. Всё остальное хочет от вас избавиться.",
    p1="AntiBacteria — твин-стик шутер с видом сверху и всего в трёх цветах. Вы одинокая клетка под линзой, а предметное стекло вокруг заполняется бактериями. Одним стиком двигайтесь, другим стреляйте и ищите просвет между пулями, пока он не закрылся.",
    h2="Рогалик-забег на 50 комнат",
    p2="Зачистите комнату, выберите одно из трёх улучшений и идите глубже. Улучшения складываются: то, что начиналось как пугач, может в итоге заполнить пулями весь экран. Рядом сражается маленький спутник, Микроб-друг. А когда 50 комнат покажутся безопасными, десять уровней Мутации это исправят.",
    h3="Пять гигантских боссов",
    p3="Они едва помещаются под линзой, и каждый заполняет арену собственными узорами пуль. Изучите узор, проскользните сквозь него и продолжайте стрелять, пока босс разваливается по кускам.",
    h4="Другие режимы",
    modes=[("Кампания:", "пять миров, уровень за уровнем, с бронзовыми, серебряными и золотыми медалями."),
           ("Рогалик:", "50 комнат и каждый раз новый набор улучшений."),
           ("Забег дня:", "один забег в день, одинаковый для всех, с особенностью дня и отдельной таблицей рекордов."),
           ("Захват флага:", "мчитесь от кольца к кольцу, пока вас не догнал рой."),
           ("Peace Walker:", "собирайте флаги, пока преследователи подбираются всё ближе.")],
    h5="Для коротких забегов и долгих вечеров",
    feats=["20 видов бактерий, и каждый движется и атакует по-своему", "Штаммы, которые открываются по ходу игры и меняют начало забега", "15 цветовых палитр, одна из них подходит дальтоникам", "Полная поддержка контроллеров", "Достижения Steam, таблицы рекордов и сохранения в Cloud", "15 языков"]),
"japanese": dict(
    short="顕微鏡の下が舞台のツインスティック弾幕ローグライト。君は、果てしなく押し寄せる細菌の大群に立ち向かう、たったひとつの小さな細胞。50のルームを突破し、パークを重ね、弾幕の壁をかいくぐり、5体の巨大ボスを倒せ。君こそが治療薬だ。",
    h1="細胞はひとつ。残りはすべて敵。",
    p1="AntiBacteriaは、たった3色で描かれた見下ろし型ツインスティックシューター。君はレンズの下のたったひとつの細胞で、まわりのスライドガラスは細菌で埋まっていく。片方のスティックで動き、もう片方で撃つ。弾の隙間が閉じる前に見つけ出せ。",
    h2="全50ルームのローグライク",
    p2="ルームを制圧し、3つのパークからひとつを選び、さらに奥へ。パークは重なっていくので、豆鉄砲で始まったビルドが画面を弾で埋め尽くすこともある。小さな相棒「ばい菌バディ」も一緒に戦ってくれる。50ルームに慣れてきたら、10段階の「変異」が待っている。",
    h3="5体の巨大ボス",
    p3="レンズの下にぎりぎり収まるほどの大きさで、それぞれが独自の弾幕でアリーナを埋め尽くす。パターンを覚え、すり抜け、相手がばらばらに崩れていくまで撃ち続けろ。",
    h4="ほかにも遊び方いろいろ",
    modes=[("キャンペーン：", "5つのワールドをレベルごとに攻略。銅・銀・金のメダルを集めよう。"),
           ("ローグライク：", "50ルーム、毎回違うビルド。"),
           ("デイリーラン：", "1日1回、全員が同じ条件で挑戦。日替わりの「ひねり」と専用ランキングつき。"),
           ("フラッグ奪取：", "大群に追いつかれる前に、リングからリングへ駆け抜けろ。"),
           ("ピースウォーカー：", "追っ手が迫るなか、フラッグを集めよう。")],
    h5="短いプレイにも、長い夜にも",
    feats=["動きも攻撃もそれぞれ違う20種類の細菌", "ランの始まり方が変わる、アンロック式の「株」", "色覚サポート対応を含む15種類のカラーパレット", "コントローラーに完全対応", "Steam実績、ランキング、クラウドセーブ", "15言語に対応"]),
"koreana": dict(
    short="현미경 아래에서 펼쳐지는 트윈스틱 탄막 로그라이트. 당신은 끝없이 몰려드는 세균 떼에 맞서는 작은 세포 하나입니다. 50개의 방을 돌파하고, 특성을 쌓고, 탄막의 벽을 피하고, 거대한 보스 다섯을 쓰러뜨리세요. 당신이 바로 치료제입니다.",
    h1="세포는 하나. 나머지는 전부 적.",
    p1="AntiBacteria는 단 세 가지 색으로 그려진 탑다운 트윈스틱 슈터입니다. 당신은 렌즈 아래 놓인 세포 하나이고, 주변의 슬라이드는 점점 세균으로 가득 찹니다. 한쪽 스틱으로 움직이고 다른 쪽으로 쏘면서, 탄막의 틈이 닫히기 전에 빠져나가세요.",
    h2="50개의 방, 로그라이크 한 판",
    p2="방을 정리하고, 세 가지 특성 중 하나를 고르고, 더 깊이 들어가세요. 특성은 계속 쌓이기 때문에 콩알탄으로 시작한 빌드가 화면 전체를 뒤덮을 수도 있습니다. 작은 동료 '세균 친구'도 곁에서 함께 싸웁니다. 50개의 방이 만만해질 때쯤이면 10단계의 변이가 기다립니다.",
    h3="거대한 보스 다섯",
    p3="렌즈 아래 겨우 들어올 만큼 크고, 저마다 고유한 탄막으로 전장을 채웁니다. 패턴을 익히고, 그 사이로 빠져나가고, 보스가 조각조각 부서질 때까지 계속 쏘세요.",
    h4="더 많은 플레이 방식",
    modes=[("캠페인:", "다섯 개의 월드를 레벨별로 공략하며 동, 은, 금 메달을 모으세요."),
           ("로그라이크:", "50개의 방, 매번 다른 빌드."),
           ("데일리 런:", "하루 한 판, 모두가 같은 조건. 매일 바뀌는 변수와 전용 순위표가 있습니다."),
           ("깃발 뺏기:", "세균 떼에 따라잡히기 전에 고리에서 고리로 달리세요."),
           ("피스 워커:", "추격자들이 다가오는 동안 깃발을 모으세요.")],
    h5="짧은 한 판에도, 긴 저녁에도",
    feats=["움직임과 공격이 저마다 다른 세균 20종", "시작 방식을 바꿔 주는 해금형 균주", "색각 보정용을 포함한 15가지 색상 팔레트", "컨트롤러 완벽 지원", "Steam 도전 과제, 순위표, 클라우드 저장", "15개 언어 지원"]),
"schinese": dict(
    short="一款发生在显微镜下的双摇杆弹幕肉鸽游戏。你是一颗小小的细胞，面对无穷无尽的细菌大军。闯过50个房间，叠加天赋，躲开一道道弹幕之墙，击败五大巨型首领。你就是解药。",
    h1="一颗细胞，其余全是敌人。",
    p1="AntiBacteria 是一款只用三种颜色绘制的俯视角双摇杆射击游戏。你是镜头下孤零零的一颗细胞，周围的载玻片正被细菌逐渐填满。一个摇杆移动，另一个摇杆射击，在弹幕的缝隙合拢之前钻过去。",
    h2="50个房间的肉鸽之旅",
    p2="清空房间，从三个天赋中选一个，继续深入。天赋可以不断叠加，开局的小豆枪最后可能会让子弹铺满整个屏幕。小小的“细菌伙伴”会与你并肩作战。等你觉得50个房间已经不在话下，还有十级变异在等着你。",
    h3="五大巨型首领",
    p3="它们大到镜头几乎装不下，每一个都会用独有的弹幕填满整个场地。摸清规律，穿梭其中，不停开火，直到它们一块一块地崩解。",
    h4="更多玩法",
    modes=[("战役：", "五个世界，逐关挑战，赢取铜牌、银牌和金牌。"),
           ("肉鸽模式：", "50个房间，每一局都是不同的构筑。"),
           ("每日挑战：", "每天一局，所有人条件相同，每日变化各异，还有专属排行榜。"),
           ("夺旗：", "赶在细菌大军追上之前，从一个圆环冲向下一个圆环。"),
           ("和平行者：", "在追兵逼近时收集旗帜。")],
    h5="短短一局，或是漫漫长夜",
    feats=["20种细菌，移动和攻击方式各不相同", "可解锁的菌株，改变每一局的开局方式", "15种配色，包含色盲友好配色", "完全支持控制器", "Steam 成就、排行榜和云存档", "支持15种语言"]),
"tchinese": dict(
    short="一款發生在顯微鏡下的雙搖桿彈幕肉鴿遊戲。你是一顆小小的細胞，面對無窮無盡的細菌大軍。闖過50個房間，疊加天賦，躲開一道道彈幕之牆，擊敗五大巨型首領。你就是解藥。",
    h1="一顆細胞，其餘全是敵人。",
    p1="AntiBacteria 是一款只用三種顏色繪製的俯視角雙搖桿射擊遊戲。你是鏡頭下孤零零的一顆細胞，周圍的載玻片正被細菌逐漸填滿。一支搖桿移動，另一支搖桿射擊，在彈幕的縫隙合攏之前鑽過去。",
    h2="50個房間的肉鴿之旅",
    p2="清空房間，從三個天賦中選一個，繼續深入。天賦可以不斷疊加，開局的小豆槍最後可能會讓子彈鋪滿整個螢幕。小小的「細菌夥伴」會與你並肩作戰。等你覺得50個房間已經不在話下，還有十級變異在等著你。",
    h3="五大巨型首領",
    p3="牠們大到鏡頭幾乎裝不下，每一隻都會用獨有的彈幕填滿整個場地。摸清規律，穿梭其中，不停開火，直到牠們一塊一塊地崩解。",
    h4="更多玩法",
    modes=[("戰役：", "五個世界，逐關挑戰，贏取銅牌、銀牌和金牌。"),
           ("肉鴿模式：", "50個房間，每一局都是不同的構築。"),
           ("每日挑戰：", "每天一局，所有人條件相同，每日變化各異，還有專屬排行榜。"),
           ("奪旗：", "趕在細菌大軍追上之前，從一個圓環衝向下一個圓環。"),
           ("和平行者：", "在追兵逼近時收集旗幟。")],
    h5="短短一局，或是漫漫長夜",
    feats=["20種細菌，移動和攻擊方式各不相同", "可解鎖的菌株，改變每一局的開局方式", "15種配色，包含色盲友善配色", "完全支援控制器", "Steam 成就、排行榜和雲端存檔", "支援15種語言"]),
}


def about(t):
    img = lambda *n: [IMG % x for x in n]
    li = lambda rows: ["[list]"] + [f"[*]{r}[/*]" for r in rows] + ["[/list]"]
    L = [f"[h2]{t['h1']}[/h2]", f"[p]{t['p1']}[/p]", *img("headline_swarms", "weapons"),
         f"[h2]{t['h2']}[/h2]", f"[p]{t['p2']}[/p]", *img("headline_perks", "roguelike"),
         f"[h2]{t['h3']}[/h2]", f"[p]{t['p3']}[/p]", *img("headline_bosses", "boss"),
         f"[h2]{t['h4']}[/h2]", *li(f"[b]{n}[/b]{'' if n[-1] == '：' else ' '}{x}" for n, x in t["modes"]), *img("headline_weapons", "water_petri"),
         f"[h2]{t['h5']}[/h2]", *li(t["feats"]), *img("headline_cure")]
    return "\r\n".join(L)


if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Localization")
    os.makedirs(out, exist_ok=True)
    data = {"itemid": ITEM, "languages": {}}
    md = ["# AntiBacteria: Steam store page texts\n\nMade by `Tools/store_page_loc.py`. English is edited in Steamworks.\n"]
    for lang, t in T.items():
        assert len(t["short"]) <= 300, (lang, len(t["short"]))
        assert len(t["modes"]) == 5 and len(t["feats"]) == 6, lang
        data["languages"][lang] = {"app[content][about]": about(t), "app[content][short_description]": t["short"]}
        plain = about(t).replace("\r", "")
        md.append(f"## {lang}\n\nShort description ({len(t['short'])} characters): {t['short']}\n\n```\n{plain}\n```\n")
        print(lang, len(t["short"]), len(about(t)))
    json.dump(data, open(f"{out}/store_page_loc.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    open(f"{out}/StorePage.md", "w", encoding="utf-8").write("\n".join(md))
