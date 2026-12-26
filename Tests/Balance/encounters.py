"""スタミナ・特殊エンカウント・鍛錬の試算(docs/encounters.md の数値の根拠)。

  python3 Tests/Balance/encounters.py

全戦勝利・坑道だけを周回する前提。負けや移動、宿代は含まないので、日数は最短側に出る。
"""
import argparse
from bisect import bisect_right
from concurrent.futures import ProcessPoolExecutor
from itertools import accumulate
import random

NATURAL, ADS = 86_400 // 200, 250  # 200秒で1回復(前作は240秒) / 広告50 x 5回(前作と同じ)
FREE = NATURAL + ADS  # Gold を使わずに回復できる1日の量
HERB_STAMINA, HERB_PRICE, HERB_STEP = 20, 1_000_000, 100_000  # その日の n 個目は HERB_PRICE + HERB_STEP x (n - 1)

PT_WIN, GOLD = 2, 673.5  # 坑道の1勝。Gold は通常10種の平均
FOREST_PITY = 300  # 神秘の森が確定する、出会わなかった戦闘数
ENTRANCES = {"森": 1 / 115, "塔": 1 / 134, "宮殿": 1 / 535, "古戦場": 1 / 525, "隕石の丘": 1 / 860, "円舞": 1 / 1600, "隠し蔵": 1 / 1050}
LAKE_DIRECT = 1 / 3000  # 星降る湖の直撃(前作と同じ程度)
CHANCE_AT = {"泉": "湖", "満月": "夜空"}  # チャンスラッシュ: 勝つと始まり、毎戦この行き先を抽選する
CHANCE_BATTLES, CHANCE_RATE = 10, {"湖": 1 / 28, "夜空": 1 / 40}  # 10戦で合計 約30% / 約22%。延長はなく、ほかの場所の確率は普段どおり
RUIN_AFTER = 1 / 9  # 夜空チャンスが外れて終わった後、次の1戦が輝石の廃都になる確率(満月から見て約8%)
CRIMSON, DESERT, DESERT_GOLD = 1 / 100_000, 1 / 80_000, 16_000_000  # 深紅の魔境 / 月下の砂漠都市(固定額。前作は2,000万)
# 1か所1役。ジョブPT を出すのは修行者の塔と飛竜の滝だけ(前作の半分。1勝の PT が墓所4に対し坑道2のため)
# 大当たりの4ルート: 泉(星降る。前作と同じく 泉 → 湖 → 満月 → 夜空と登る)、黄金竜(大量Gold)、滝(飛竜)、闘技場(深紅)
ROUTES = ("泉", "黄金竜", "滝", "闘技場")
HITS = ROUTES + ("湖", "満月", "夜空")  # 予兆で「大当たり」として扱う行き先
# 場所: (ジュエル, Gold の幅(最小, 最大)。0 はなし, {次の場所: %})。合計が100に足りない分は、そこで終わる
PLACES = {
    "森": (0, (120_000, 240_000), {"黄金竜": 0.5, "泉": 15, "隕石の丘": 10, "円舞": 3}),
    "宮殿": (0, (400_000, 1_200_000), {"黄金竜": 1, "女神像": 8, "宝物庫": 10}),
    "古戦場": (10, 0, {"闘技場": 3, "英霊の陣": 20}),
    "隕石の丘": (10, 0, {"泉": 10, "円舞": 20}),
    "円舞": (0, 0, {"泉": 5, "黄金竜": 5, "滝": 5, "闘技場": 5}),
    "隠し蔵": (0, (400_000, 800_000), {"黄金竜": 2, "宝物庫": 20}),
    "渓谷": (125, 0, {"滝": 15, "闘技場": 15, "泉": 5}),
    "英霊の陣": (30, 0, {"闘技場": 8, "渓谷": 16}),
    "宝物庫": (0, (800_000, 1_600_000), {"黄金竜": 5}),
    "泉": (0, 0, {}),
    "湖": (20, 0, {"満月": 30, "湖底": 20, "廃都": 1}),
    "湖底": (0, (800_000, 1_600_000), {"滝": 30, "黄金竜": 3}),
    "女神像": (0, 0, {"黄金竜": 5, "滝": 30, "泉": 5}),
    "満月": (0, 0, {}),
    "廃都": (0, 0, {}),
    "滝": (0, 0, {}),
    "闘技場": (30, 0, {}),
    "黄金竜": (0, (2_000_000, 4_000_000), {}),
    "夜空": (0, 0, {}),
    "十六夜": (0, 0, {}),  # 夜空の中身が SR 以上のときに入れ替わる。SR 確定、1/5 で UR
    "深紅の魔境": (600, 0, {}),
}
# ★7 幻の遭遇: (段, 種類数, 1種ごとの確率)。1種は極端にまれで、種類の多さで「初めて見た」を起こす
PHANTOMS = [("幻", 12, 1 / 200_000), ("伝説", 6, 1 / 900_000), ("神話", 2, 1 / 4_000_000)]
PHANTOM_GOLD = 2_000_000  # 1回の Gold
RUSH_AT = {"黄金竜": "黄金", "闘技場": "深紅", "深紅の魔境": "深紅"}
TOWER_PT = [5, 10, 15, 20, 50]  # 修行者の塔の階ごとのジョブPT(通常の2に代えて入る)
BRANCH = 1 / 3 + 2 / 3 / 2  # 分かれ道で次の階へ進める確率(1/3 で正解が見え、見えなければ 1/2)
FALL_PT = 150  # 飛竜の滝のジョブPT。ほかに鍛錬1回分の上限が無料で上がる
BOX_GOLD, BOX_STARS, KEYS = (1_600_000, 1_600_000), 20, ["夜空", "十六夜", "滝", "湖", "廃都", "黄金竜", "闘技場"]
SHIFTS = [(1 / 100, 10), (1 / 10, 3)]  # 場所の変化: 虹は10倍、金は3倍
MIMIC, MIMIC_GOLD, STAG = 1 / 25, (25_000, 50_000), 1 / 50  # ミミックは今のゲームと同じ額で、確率だけ 1/20 → 1/25
GOLDEN, GOLDEN_MULT = 1 / 40, 5  # 金色の個体(通常の敵の Gold が5倍)
GAUGE, GAUGE_GAIN = 100, {"森": 10, "湖": 30}  # 探索ゲージ。満タンでブースト(前作と同じ)
BOOST_BATTLES, BOOST_RATE = 10, 1.5
SUPER_IN, SUPER_BATTLES, SUPER_RATE = 15, 50, 5  # ゲージが100たまるたび、1/15で超ブースト
PROMOTE = 1 / 10  # ブースト最後の1戦に勝つとラッシュへ昇格する確率(種類は抽選)
BLESS_BATTLES = 5  # 妖精の祝福: 次に始まるラッシュ(4種類のどれでも)がこの戦数だけ延びる。始まるまで消えない
JEWEL_GOLD = 50_000  # 1ジュエル = 5万 G 相当(報酬の釣り合いを見る換算。換金はできない)
RUSH_BATTLES = 10  # 黄金・深紅ラッシュ。10戦のあいだ、勝つたびに必ずもらえる
RUSHES = {  # (確率, 最小, 最大)。残りの確率は先頭の通常
    "黄金": [(None, 20_000, 60_000), (1 / 10, 100_000, 300_000), (1 / 50, 800_000, 1_200_000)],
    "深紅": [(None, 1, 5), (1 / 10, 8, 12), (1 / 50, 20, 40)],
}
EXTEND = 5  # 広告でラッシュを1回だけ延長する戦数
# 予兆: 結果を先に決め、結果ごとの比率で選ぶ。期待度はこの比率と PLACES から逆算する
SKY = {"白": (5, 20, 60), "青": (20, 45, 32), "金": (45, 35, 8), "虹": (30, 0, 0)}  # (大当たりルート, 途中の場所, 終わり) %
GUIDE_OWN, GUIDE_NONE = (60, 25), 70  # 大当たりなら (そのルートの導き手, 兎) %、残りはほかのルートに等分。それ以外で兎 %
NO_GUIDE = {("森", "黄金竜")}  # 導き手を置かず、兎のまま突然着く
STAR = ("泉", "満月")  # 星降るルート。白鹿のほかに、強い予兆の「金の角の白鹿」(金角)が出る
GOLD_HORN = (35 / 75, 1 / 10)  # 星降るルートの導き手のうち金角の割合(本物のとき, それ以外)

SKY_PITY = 30_000  # 星降る夜空(レア装備が確定)に着かないまま、この戦闘数で必ず着く
IZAYOI = 0.08  # 夜空のうち十六夜の滝に変わる割合。鍵の直行と合わせて約8万戦に1回になる
KINDS = {"R": (0.83, 45), "SR": (0.135, 43), "UR": (0.035, 39)}  # 内訳と種類数(前作の実数)

BUY_CAP = 2  # フリマでレア装備を買える数(30日あたり)

HEAVY = 2_000  # 1日の回復の上限(自然回復・広告・品物の合計)
# 鍛錬(前作と同じく上限を上げる)。1回で HP/MP に重み26、能力に合計+4。重み200ごとに段階 L が1上がる
CAP_START, CAP_MAX, STATS = 200, 500, 6  # 前作の5能力 + 神秘
HPMP_WEIGHT, HPMP_MAX, STAT_POINTS, STAT_WEIGHT = 26, 6900, 4, 5
TRAIN_CURVE = 0.4  # 前作の式 100 + 50L に足す L の2乗の係数
COPIES = 11  # R 1種の仕上げに使う数(本体1 + 素材10)


def cost(times, curve=TRAIN_CURVE):
    """これまでに times 回鍛錬した人の、次の1回の費用"""
    weight = min(HPMP_WEIGHT * times, HPMP_MAX) + STAT_POINTS * STAT_WEIGHT * times
    level = weight // 200
    return 100 + 50 * level + int(curve * level * level)


def trainings(cap, stats=STATS):
    """全能力の上限を cap まで上げるのに要る最少回数(職業を使い分けて無駄を出さない場合)"""
    return -(-(cap - CAP_START) * stats // STAT_POINTS)


def total(cap, curve=TRAIN_CURVE, stats=STATS):
    return sum(cost(k, curve) for k in range(trainings(cap, stats)))


# 通常とブースト時の累積確率を一度だけ用意する。1戦につき同じ乱数を1個だけ使う。
def entrance_table(rate):
    entries = [("深紅の魔境", CRIMSON), ("砂漠都市", DESERT),
               ("湖", LAKE_DIRECT * rate)]
    entries.extend((area, p * rate) for area, p in ENTRANCES.items())
    return tuple(accumulate(p for _, p in entries)), tuple(a for a, _ in entries) + (None,)


ENTRANCE_TABLES = {rate: entrance_table(rate) for rate in (1, BOOST_RATE, SUPER_RATE)}


class Player:
    def __init__(self, seed, floor_clear, extend=False):
        self.rng = random.Random(seed)
        self.clear, self.extend = floor_clear, extend
        self.rares = self.dry_sky = self.extended = 0
        self.stars = self.gold = self.normal_gold = self.special_gold = self.pt = self.fall_pt = 0.0
        self.dry = self.gauge = self.spent = self.floor = 0
        self.seen, self.kinds = {}, {}
        self.via = self.key = None
        self.blessed = 0
        self.chance, self.left = None, 0  # チャンスラッシュの行き先と残り
        self.boost = self.boosts = self.promoted = self.boost_hits = 0
        self.super_boost = self.super_boosts = 0
        self.chances, self.chance_hits = {}, {}
        self.won, self.best = {}, 0

    def draw(self, rate):
        """次の1戦の場所。None は通常の戦闘"""
        r = self.rng.random
        via, self.via = self.via, None
        self.dry_sky += 1
        if self.dry_sky >= SKY_PITY:
            return "夜空"
        if self.key:
            area, self.key = self.key, None
            return area
        if self.chance:
            target = self.chance
            self.left -= 1
            if r() < CHANCE_RATE[target]:
                self.chance = None
                self.chance_hits[target] = self.chance_hits.get(target, 0) + 1
                return target
            if not self.left:
                self.chance = None
                if target == "夜空" and r() < RUIN_AFTER:
                    self.key = "廃都"
        if via:
            roll = r() * 100
            for area, chance in PLACES[via][2].items():
                if roll < chance:
                    return area
                roll -= chance
        roll = r()
        thresholds, names = ENTRANCE_TABLES[rate]
        # ほとんどは通常戦。直撃と天井の優先順は変えない。
        slot = bisect_right(thresholds, roll) if roll < thresholds[-1] else len(thresholds)
        if slot < 3:
            return names[slot]
        self.dry += 1
        if self.dry >= FOREST_PITY or names[slot] == "森":
            self.dry = 0
            return "森"
        return names[slot]

    def earn(self, stars, gold, bonus):
        stars, gold = stars * bonus[0], gold * bonus[1]
        self.stars += stars
        self.gold += gold
        self.special_gold += gold
        self.best = max(self.best, stars)

    def climb(self):
        """塔の今の階に勝った。分かれ道に正解すれば次の階へ"""
        self.pt += TOWER_PT[self.floor] - PT_WIN
        self.floor += 1
        if self.floor == len(TOWER_PT):
            self.floor = 0
            if self.rng.random() < 0.03:
                self.key = "闘技場"
        elif self.rng.random() >= BRANCH:
            self.floor = 0

    def fight(self, rate=1, bonus=(1, 1)):
        """1戦。(場所, 始まるラッシュ)"""
        r = self.rng.random
        self.spent += 1
        if self.floor:  # 修行者の塔を登っている途中
            self.gauge += 1
            if r() >= self.clear:
                self.floor = 0
                return None, None
            self.climb()
            return None, None
        area = self.draw(rate)
        self.gauge += GAUGE_GAIN.get(area, 1)
        if area is None:
            roll = r()
            special = roll < MIMIC + STAG
            gain = self.rng.randint(*MIMIC_GOLD) if roll < MIMIC else GOLD * (5 if special else 1)
            if not special and r() < GOLDEN:
                gain *= GOLDEN_MULT
            self.gold += gain
            self.normal_gold += 0 if special else gain
            return None, None
        self.gold += GOLD
        self.seen[area] = self.seen.get(area, 0) + 1
        if area in CHANCE_AT:
            self.chance, self.left = CHANCE_AT[area], CHANCE_BATTLES + self.bless()
            self.chances[self.chance] = self.chances.get(self.chance, 0) + 1
        if area == "砂漠都市":
            self.gold += DESERT_GOLD
            self.special_gold += DESERT_GOLD
            return area, None
        if area == "塔":
            if r() < self.clear:
                self.climb()
            return area, None
        self.via = area
        stars, gold, _ = PLACES[area]
        if area == "深紅の魔境":
            self.stars += stars
            return area, RUSH_AT[area]
        if area == "円舞":
            self.blessed = min(2, self.blessed + 1)  # 2回分まで貯まる
            return area, None
        shift, roll = 1, r()
        for chance, mult in SHIFTS:
            if roll < chance:
                shift = mult
                break
            roll -= chance
        bonus = (bonus[0] * shift, bonus[1])  # 変化と祝福は Gold に掛けない
        if area == "女神像":
            pick = self.rng.randrange(4)
            if pick == 0:
                gold = BOX_GOLD
            elif pick == 1:
                stars = BOX_STARS
            elif pick == 2:
                self.key = self.rng.choice(KEYS)
        elif area == "滝":
            self.fall_pt += FALL_PT
        elif area in ("夜空", "十六夜"):
            if area == "夜空" and r() < IZAYOI:
                self.seen["夜空"] -= 1
                self.seen["十六夜"] = self.seen.get("十六夜", 0) + 1
            self.rares += 1
            self.dry_sky = 0
        self.earn(stars, self.rng.randint(*gold) if gold else 0, bonus)
        return area, RUSH_AT.get(area)

    def bless(self):
        """妖精の祝福があれば使い、延びる戦数を返す"""
        blessed, self.blessed = self.blessed, 0
        self.used = getattr(self, "used", 0) + blessed
        return BLESS_BATTLES * blessed

    def rush(self, kind):
        self.kinds[kind] = self.kinds.get(kind, 0) + 1
        left, extend, won, following = RUSH_BATTLES + self.bless(), self.extend, 0, []
        while left:
            paused = self.chance  # チャンスラッシュ中は止まる
            _, next_kind = self.fight()
            self.fill_boost()
            if next_kind:
                following.append(next_kind)  # 重なったら、終わった後に続けて始まる
            if not paused:
                left -= 1
                normal, big, huge = RUSHES[kind]
                roll = self.rng.random()
                _, low, high = huge if roll < huge[0] else big if roll < huge[0] + big[0] else normal
                won += self.rng.randint(low, high)
            if not left and extend:
                left, extend = EXTEND, False
                self.extended += 1
        if kind == "黄金":
            self.gold += won
            self.special_gold += won
        else:
            self.stars += won
        self.won.setdefault(kind, []).append(won)
        for next_kind in following:
            self.rush(next_kind)

    def fill_boost(self):
        """ラッシュ中も抽選する。残り戦数の合計のうち、超ブーストの分を先に使う。"""
        while self.gauge >= GAUGE:
            self.gauge -= GAUGE
            self.boosts += 1
            if self.rng.randrange(SUPER_IN) == 0:
                self.super_boosts += 1
                self.super_boost += SUPER_BATTLES
                self.boost += SUPER_BATTLES
            else:
                self.boost += BOOST_BATTLES

    def step(self):
        """通常の1戦と、そこから始まるラッシュ。ラッシュ中もスタミナを1ずつ使う"""
        climbing = self.floor > 0 or self.chance  # 塔の途中とチャンスラッシュ中はブーストの残りを減らさない(前作と同じ)
        rate = SUPER_RATE if self.super_boost else BOOST_RATE
        _, kind = self.fight(rate if self.boost and not climbing else 1)
        if self.boost and not climbing:
            self.boost -= 1
            if self.super_boost:
                self.super_boost -= 1
            if kind:
                self.boost_hits += 1
            elif not self.boost and self.rng.random() < PROMOTE:
                self.promoted += 1
                kind = self.rng.choice(list(RUSHES))
        self.fill_boost()
        if kind:
            self.rush(kind)


def rates(floor_clear, n=6_000_000, extend=False):
    p = Player(1, floor_clear, extend)
    while p.spent < n:
        p.step()
    return p, p.spent


def reach(place):
    """その場所から、途中の場所も含めて最後に着く大当たりルートの確率"""
    out = {}
    for area, chance in PLACES[place][2].items():
        for route, p in ({area: 1.0} if area in HITS else reach(area)).items():
            out[route] = out.get(route, 0) + p * chance / 100
    return out


def sky_trust(place):
    """空の色ごとの (出る頻度, 次の1戦で大当たりルート, 途中の場所へ進む)"""
    hit = sum(c for a, c in PLACES[place][2].items() if a in HITS) / 100
    step = sum(c for a, c in PLACES[place][2].items() if a not in HITS) / 100
    out = {}
    for color, (a, b, c) in SKY.items():
        shown = hit * a + step * b + (1 - hit - step) * c
        out[color] = (shown / 100, hit * a / shown, step * b / shown)
    return out


def guides(place, outcome):
    """結果(大当たりの行き先、またはそれ以外)ごとの、導き手の出る割合 %"""
    here = [a for a in PLACES[place][2] if a in HITS and (place, a) not in NO_GUIDE]
    if (place, outcome) in NO_GUIDE:
        return {"兎": 100}
    if outcome in here:
        own = GUIDE_OWN[0] if len(here) > 1 else 100 - GUIDE_OWN[1]
        out = {a: own if a == outcome else (100 - sum(GUIDE_OWN)) / (len(here) - 1) for a in here}
        out["兎"] = GUIDE_OWN[1]
    else:
        out = {a: (100 - GUIDE_NONE) / len(here) for a in here}
        out["兎"] = GUIDE_NONE
    for star in STAR:
        if star in out:
            out["金角"] = out[star] * GOLD_HORN[outcome != star]
            out[star] -= out["金角"]
    return out


def read(place, color, guide):
    """空の色と導き手が重なったときの、次の1戦で各ルートへ着く確率"""
    a, b, c = SKY[color]
    routes = PLACES[place][2]
    weights = {x: v * a * guides(place, x).get(guide, 0) for x, v in routes.items() if x in HITS}
    step = sum(v for x, v in routes.items() if x not in HITS)
    end = 100 - sum(routes.values())
    total_ = sum(weights.values()) + (step * b + end * c) * guides(place, None).get(guide, 0)
    return {k: v / total_ for k, v in weights.items()}


def collected(draws, kinds):
    """draws 個引いたときに揃う種類の割合(期待値)"""
    return 1 - (1 - 1 / kinds) ** draws


def saturation(label, per_day, one_in):
    line = []
    for days_ in (182, 365, 730):
        total = per_day * days_ / one_in
        parts = [f"{k} {total * share:.1f}個 {collected(total * share, n):.0%}" for k, (share, n) in KINDS.items()]
        line.append(f"{days_}日: 計{total:.0f} ({', '.join(parts)})")
    print(f"  {label}: " + " / ".join(line))


def market(per_day, one_in, cap):
    """自分の入手分に、持っていない R だけを上限まで買い足したときの揃い方"""
    share, kinds = KINDS["R"]
    line = []
    for days_ in (182, 365, 730):
        own = kinds * collected(per_day * days_ / one_in * share, kinds)
        line.append(f"{min(1, (own + cap * days_ / 30) / kinds):.0%}")
    return " / ".join(line)


def concentrated(one_in, copies=1):
    """購入上限なしで、全員の R が上位1割に集まる場合に全種類が揃う日数"""
    share, kinds = KINDS["R"]
    average = 0.6 * 100 + 0.3 * NATURAL + 0.1 * FREE  # 1人あたりのスタミナ/日
    return kinds * copies / (average / one_in * share / 0.1)


# R の使い道(累計の個数)。R強化 = 3枠 x (本体1 + 素材10)、図鑑 = 45種、SR強化 = 3枠 x 素材50
USES = [("3枠を埋める", 3), ("R強化", 30), ("図鑑", 45), ("SR強化", 150)]


def sated(per_day, one_in, need, cap):
    """R を need 個使い切るまでの日数。cap はフリマの購入数/30日"""
    return need / (per_day / one_in * KINDS["R"][0] + cap / 30)


def herb_cost(n, step=HERB_STEP):
    """その日に n 個買う代金の合計"""
    return HERB_PRICE * n + step * n * (n - 1) // 2


def herbs(gold_per_stamina, base, step=HERB_STEP):
    """1日の収入をすべて滋養草に使ったときに買える最大数"""
    n = 0
    most = (HEAVY - NATURAL - ADS) // HERB_STAMINA  # 1日の回復の上限で止まる
    while n < most and herb_cost(n + 1, step) <= gold_per_stamina * (base + HERB_STAMINA * (n + 1)):
        n += 1
    return n


def scenarios(count, serial):
    # 戦闘の順番を保つため、独立した2人の試算だけを並列化する。
    clears = (1.0, 0.8)
    if serial:
        for clear in clears:
            yield clear, rates(clear, count)
        return
    with ProcessPoolExecutor(max_workers=len(clears)) as pool:
        yield from zip(clears, pool.map(rates, clears, [count] * len(clears)))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--quick", action="store_true", help="動作確認用に各30万戦。設計値の更新には通常の各600万戦を使う")
    parser.add_argument("--serial", action="store_true", help="1プロセスで実行")
    args = parser.parse_args()
    if args.quick:
        print("短縮確認版（各30万戦、希少な遭遇の推定には通常版を使用）")
    for clear, (p, n) in scenarios(300_000 if args.quick else 6_000_000, args.serial):
        gold = (p.gold + p.normal_gold * 0.25) / n
        income = gold
        rare = n / p.rares
        rushes = sum(p.kinds.values())
        print(
            f"塔{clear:.0%}: スタミナ1あたり ジュエル {p.stars / n:.2f}, 強欲込み {gold:,.0f} G / 場所 {n / sum(p.seen.values()):.0f}ごと / "
            f"ラッシュ {n / rushes:.0f}ごと / 夜空 {n / max(1, p.rares):,.0f}ごと / 最高 {p.best:,.0f} ジュエル"
        )
        if clear == 0.8:
            print("  " + ", ".join(f"{k} {n / v:,.0f}" for k, v in sorted(p.seen.items(), key=lambda x: -x[1])))
            print(f"  ジョブPT は1戦あたり 通常 {PT_WIN} + 塔 {p.pt / n:.3f} + 滝 {p.fall_pt / n:.3f}。滝の鍛錬は {n / p.seen['滝']:,.0f}戦に1回")
            print(f"  レア装備 {n / p.rares:,.0f}戦に1個(夜空と十六夜の合計)")
            print(f"  特別な場所の Gold は1戦あたり {p.special_gold / p.spent:,.0f}")
            print(f"  ゲージ満タン {p.spent / p.boosts:.0f}ごと、超ブースト {p.spent / p.super_boosts:,.0f}ごと ({p.super_boosts / p.boosts:.2%})、昇格 {p.spent / p.promoted:.0f}ごと、ブースト中にルート到達 {p.boost_hits / p.boosts:.1%}")
            print("  チャンスラッシュ " + ", ".join(f"{k}: {p.spent / v:,.0f}ごとに始まり {p.chance_hits.get(k, 0) / v:.1%} で到達" for k, v in p.chances.items()))
            for kind, won in p.won.items():
                won.sort()
                m = len(won)
                print(f"  {kind}ラッシュ1回: 平均 {sum(won) / m:,.0f} 中央 {won[m // 2]:,} 上位10% {won[m * 9 // 10]:,} 最高 {won[-1]:,}")
            print(f"  妖精の祝福 {p.used} / 円舞 {p.seen['円舞']} = {p.used / p.seen['円舞']:.1%} が使われる")
            print(f"  ジュエル: 2,000周で1日 {p.stars / n * HEAVY:.0f}個、{NATURAL}周で {p.stars / n * NATURAL:.0f}個")
            print("  ラッシュの種類 " + ", ".join(f"{k} {n / v:,.0f}" for k, v in p.kinds.items()))
    print(f"滋養草1個目の回収率 {income * HERB_STAMINA / HERB_PRICE:.1%}")
    for g in (income, 11_000, 55_000, 100_000):
        print(f"  1戦 {g:,.0f} G なら1日最大 {herbs(g, NATURAL + ADS)} 個")
    print(f"レア装備は平均 {rare:,.0f} スタミナに1個")
    print("R を使い切るまでの日数(1/15,000、フリマ込み)")
    for amount in (NATURAL, FREE, 2000, 5000, 10000):
        need, line = 0, []
        for name, copies in USES:
            need += copies
            line.append(f"{name}まで({need}個) {sated(amount, 15000, need, BUY_CAP):.0f}日")
        print(f"  {amount:,}周: " + " / ".join(line))
    print(f"  前作(1/7,000、15個、自力) 2,000周 {sated(2000, 7000, 15, 0):.0f}日")
    print("最後に着く大当たりルート")
    for place in PLACES:
        if PLACES[place][2]:
            print(f"  {place}: " + " / ".join(f"{k} {v:.1%}" for k, v in sorted(reach(place).items(), key=lambda x: -x[1])))
    for place in ("森", "隕石の丘", "湖"):
        print(f"{place} 空の色(頻度・大当たり・途中へ): " + " / ".join(f"{k} {a:.0%}・{b:.0%}・{c:.0%}" for k, (a, b, c) in sky_trust(place).items()))
        for guide in guides(place, None):
            print(f"  導き手 {guide}: " + " / ".join(f"{c} " + " ".join(f"{k}{v:.0%}" for k, v in read(place, c, guide).items()) for c in SKY))
    any_ = sum(n * q for _, n, q in PHANTOMS)
    print(f"幻の遭遇: どれか1つに {1 / any_:,.0f}戦に1回。Gold は1戦あたり +{any_ * PHANTOM_GOLD:.0f}")
    for fights in (10_000, 50_000, 100_000, 360_000, 1_000_000):
        seen = [(name, n * (1 - (1 - q) ** fights), n) for name, n, q in PHANTOMS]
        print(f"  {fights:,}戦で見た種類: " + " / ".join(f"{k} {v:.1f}/{n}" for k, v, n in seen) + f" 計{sum(v for _, v, _ in seen):.1f}/20、1つも見ていない人 {(1 - any_) ** fights:.0%}")
    print("レア装備の揃い方(種類数は前作と同じと仮定)")
    saturation("前作 2万戦/日 1/7,000", 20000, 7000)
    saturation("旧案 610/日 1/733", 610, 733)
    for amount in (HEAVY, FREE, NATURAL):
        saturation(f"新案 {amount}/日", amount, rare)
    print(f"フリマ: 購入上限なしで上位1割に集まると {concentrated(rare):.0f}日で R 全種 / 重ね強化(本体1+素材10)まで {concentrated(rare, COPIES):.0f}日")
    print(f"  旧確率 1/4,854 なら {concentrated(4854):.0f}日")
    for amount in (HEAVY, FREE, NATURAL, 100):
        print(f"  {amount}/日 半年/1年/2年: 取引なし {market(amount, rare, 0)}、30日{BUY_CAP}個 {market(amount, rare, BUY_CAP)}、30日4個 {market(amount, rare, 4)}")
    daily = HEAVY / rare * KINDS["R"][0]
    print(f"{HEAVY:,}/日の人が R 45種をすべて仕上げるまで: 自力 {45 * COPIES / daily:.0f}日、フリマ込み {45 * COPIES / (daily + BUY_CAP / 30):.0f}日")
    print(f"{HEAVY:,}/日の収入 {income * HEAVY:,.0f} G/日")
    k = (HEAVY - NATURAL - ADS) // HERB_STAMINA
    print(f"{HEAVY:,}戦に必要な滋養草 {k}個 = {herb_cost(k):,} G/日")
    caps = (300, 400, 500)
    print("上限 ALL300 / 400 / 500 までの累計")
    for label, curve, stats in (("前作(5能力)", 0, 5), ("前作の式 + 神秘", 0, 6), ("今作の案", TRAIN_CURVE, 6)):
        row = " / ".join(f"{total(c, curve, stats):,} (最後の1回 {cost(trainings(c, stats) - 1, curve):,})" for c in caps)
        print(f"  {label}: {row}")
    for amount in (HEAVY, 1000, FREE, NATURAL):
        print(f"{amount:,}/日: " + ", ".join(f"ALL{c} {total(c) / (amount * PT_WIN):,.0f}日" for c in caps))
