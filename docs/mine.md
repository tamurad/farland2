# 蒼晶の坑道と黒角獣の討伐

このページのEXPは基本値です。[EXPアップ](jobs.md#アビリティの効果)が有効な場合は、戦闘ごとに加算して四捨五入します。

[酒場の依頼と最初の出撃を動画で見る](tutorial.mp4) ・ [坑道の通常10種と連戦する動画](mine.mp4) ・ [草原の魔物と報酬](grassland.md) ・ [背景と魔物の原画](mine-art.md)

## 坑道を開く

1. **武器と防具を整える**　[そよ風の草原](grassland.md)で資金を貯めます。ハーレナでは白銀の長剣（1,200 G）、どの街でも歩兵の胸甲（7,500 G）が買えます。「持ち物」で装備し、出発前に宿屋で回復しましょう。所持金が一度でも20,000 Gに達すると[案内役](tutorial/outfit.png)が装備と体調を確認します。
2. **酒場で「坑口を塞ぐ黒角獣」を受注する**　広場の「酒場」か、出撃先の未解放の坑道をタップします。受注後に「討伐に出る」（準備不足なら「強敵に挑む」）を押すと黒角獣が現れます。闇属性のLv.12で、HP 230、攻撃46、防御17。「破岩突進」に備えてください。負けたり逃げたりしても受注状態は残るので、街を移って再挑戦できます。
3. **黒角獣を倒す**　依頼報酬は **3,000 Gのみ** で、装備品は付きません。戦闘の勝利分は45 EXP、ジョブPT +1です。報酬はその場で一度だけ加算され、全8街から「出撃」→「蒼晶の坑道」を選べます。[達成済みの依頼](hunts/completed.png)からも出撃できます。

[<img src="hunts/locked.png" alt="未解放の坑道から酒場へ" width="203">](hunts/locked.png) [<img src="hunts/offer.png" alt="黒角獣の依頼と報酬" width="203">](hunts/offer.png) [<img src="hunts/taken.png" alt="受注後の討伐ボタン" width="203">](hunts/taken.png)

[<img src="hunts/fight.png" alt="坑口で黒角獣と対決" width="203">](hunts/fight.png) [<img src="hunts/win.png" alt="討伐報酬は3,000 G" width="203">](hunts/win.png) [<img src="hunts/unlocked.png" alt="全街で蒼晶の坑道を解放" width="203">](hunts/unlocked.png)

## 酒場で準備を見直す

[依頼画面](hunts/warning.png)には現在のHP、武器、防具と次の行動が表示されます。防具を買った後も、武器が弱ければ武具店か持ち物へ移れます。負けた後は回復してから、受注中の依頼に戻れます。手引きをスキップしても酒場の助言は残り、挑戦時期は自分で選べます。

[<img src="hunts/warning.png" alt="武器の候補を酒場で確認" width="203">](hunts/warning.png) [<img src="hunts/after-loss.png" alt="敗北後の案内" width="203">](hunts/after-loss.png) [<img src="hunts/train-more.png" alt="草原で準備" width="203">](hunts/train-more.png)

[初期武器のまま防具を購入したところから、武器も替えて討伐する動画](preparation.mp4)では、強打を覚える前に白銀の長剣と歩兵の胸甲で黒角獣に挑みます。

[<img src="hunts/recruit-fight.png" alt="武器と防具を替えて挑戦" width="203">](hunts/recruit-fight.png) [<img src="hunts/recruit-win.png" alt="黒角獣を倒して3,000 Gを獲得" width="203">](hunts/recruit-win.png) [<img src="hunts/recruit-return.png" alt="帰還して次の出撃へ" width="203">](hunts/recruit-return.png)

[案内の判定](../Assets/Farland/Presentation/TownHunts.cs)には装備中の武器・防具・アクセサリ、本人の属性、習得済みの強打、残りHP・MPを使います。実戦とは別の乱数で100戦を試し、95勝を目安にします。強打を使えるときは発動します。宿代を確保しつつ、装備変更や全回復で見込みが改善すれば、その操作を先に案内します。勝利の保証はありません。

## レベルと装備の目安

**初期装備のままなら坑道の通常戦はLv.20、黒角獣はLv.25が目安です。白花の剣と歩兵の胸甲ならどちらもLv.10が目安です。** レベル制限はなく、早めに武器や防具を替えて攻略することもできます。

| 装備 | Lv | 通常戦の勝率 | 黒角獣の勝率 |
| --- | ---: | ---: | ---: |
| ショートソードのみ | 8 | 33.9% | 0.0% |
| ショートソードのみ | 20 | 98.4% | 39.2% |
| ショートソードのみ | 25 | 99.98% | 96.2% |
| 白花の剣＋歩兵の胸甲 | 10 | 99.0% | 97.1% |

[Unityでの試算](../Assets/Farland/Editor/MineCheck.cs)では見習い戦士で毎回HP・MPを全回復し、攻撃後に強打が使えるたびに発動します。アクセサリとパリィは使わず、街の属性補正は入れません。各行で火・水・風・光・闇の5属性を均等に試し、通常10種を計50,000戦、黒角獣を5,000戦ずつ集計しました。Lv.8の0勝は試行結果です。連戦中はHP・MPを引き継ぐので、1戦ごとに残量を確かめてください。

## 敵と報酬

通常の魔物は各9.4%で、1戦ごとに抽選します。勝つと **30〜45 EXP、435〜890 G、ジョブPT +2** を獲得します。敵の名前から戦闘画面を開けます。技名に付けた「物」は物理、「魔」は魔法です。 [オート戦闘](../README.md#オート戦闘)ではミミックや霊鹿を含む通常戦の勝利後3秒で次の相手へ進みます。特殊エリアでの戦闘は決着時にオートが一時停止し、「戦闘を続ける」で再開します。酒場の討伐は1戦で止まります。

| 魔物 | Lv | 属性 | HP | MP | 攻撃 | 防御 | 速さ | 知力 | 信仰 | 神秘 | 強攻撃 | G | EXP |
| --- | ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | ---: | ---: |
| [灯羽蛾](mine/LanternMoth.png) | 6 | 火 | 126 | 20 | 29 | 9 | 23 | 20 | 7 | 15 | 焦熱の鱗粉（魔） | 435 | 30 |
| [黄鉄ヤドカリ](mine/OreCrab.png) | 6 | 水 | 148 | 10 | 31 | 15 | 11 | 12 | 6 | 8 | 金剛ばさみ（物） | 480 | 31 |
| [坑道ゴブリン](mine/MinerGoblin.png) | 7 | 無 | 140 | 20 | 34 | 11 | 18 | 13 | 5 | 10 | つるはし割り（物） | 550 | 33 |
| [雷爪の山猫](mine/VoltLynx.png) | 7 | 風 | 145 | 20 | 36 | 10 | 25 | 16 | 6 | 14 | 雷爪連牙（物） | 670 | 35 |
| [灯籠の亡霊](mine/Wisp.png) | 8 | 光 | 132 | 40 | 30 | 10 | 20 | 24 | 13 | 18 | 魂の灯火（魔） | 600 | 36 |
| [影縫い蛇](mine/ShadeCobra.png) | 8 | 闇 | 156 | 30 | 32 | 12 | 21 | 23 | 8 | 20 | 影縫いの霧（魔） | 635 | 38 |
| [溶岩サソリ](mine/MagmaScorpion.png) | 9 | 火 | 164 | 20 | 37 | 14 | 19 | 13 | 6 | 15 | 灼熱の毒針（物） | 745 | 40 |
| [氷晶の巨兵](mine/IceGolem.png) | 10 | 水 | 192 | 20 | 35 | 19 | 10 | 16 | 10 | 12 | 氷砕拳（物） | 855 | 42 |
| [黒鉄の番人](mine/IronWarden.png) | 11 | 闇 | 182 | 30 | 40 | 17 | 17 | 14 | 8 | 16 | 断罪の大斧（物） | 875 | 43 |
| [晶角竜](mine/CrystalWyrm.png) | 12 | 光 | 210 | 40 | 39 | 16 | 21 | 26 | 11 | 22 | 紫晶の咆哮（魔） | 890 | 45 |

[<img src="mine/LanternMoth.png" alt="灯羽蛾" width="203">](mine/LanternMoth.png) [<img src="mine/IceGolem.png" alt="氷晶の巨兵" width="203">](mine/IceGolem.png) [<img src="mine/CrystalWyrm-win.png" alt="晶角竜の撃破と2ジョブPT" width="203">](mine/CrystalWyrm-win.png)

通常の敵抽選の特殊枠は[ミミック](mine/Mimic.png)が4%で25,000〜50,000 G・100 EXP、[星冠の霊鹿](mine/StarStag.png)が2%で3,368 G・1,000 EXPです。どちらも坑道では **ジョブPT +2**、草原では+1です。逃走や敗北ではPTは増えません。戦闘画面の「次まで」は出撃先で得られるPTから計算し、残り3 PTなら坑道で2勝と表示します。

Goldは前作の `farland/supabase/seed.sql` と `farland/supabase/scripts/production_seed.sql` の `cave` の5種を参考にしました。ストームバットの435 G、雷狼の670 G、シャドウサーペントの635 G、アイスゴーレムの855 G、岩の巨人の890 Gが目安です。今作の通常10種を1体ずつ倒すと合計6,735 G、373 EXP、20ジョブPTです。

## 次の出撃先

黒角獣を倒すと酒場に「暁を閉ざす獅子」の依頼が加わります。鎮鐘の獅子を倒すと全街で[暁鐘の神殿](sanctuary.md)に出撃できます。通常の報酬は2,600〜4,300 G、45〜60 EXP、ジョブPT +3です。

## 依頼を追加する

- [QuestCatalog.asset](../Assets/Farland/Presentation/Resources/QuestCatalog.asset) の `hunts` に依頼を追加します。保存に使う `id` は重複や再利用を避け、`title`、`brief`、`completed`、討伐先の `routeId`、対象の `target` を設定します。前提の依頼がある場合は `prerequisite` にそのIDを設定します。任意の `starterLevel` は初期装備での目安です。受注できる依頼や達成済みの依頼が合わせて複数なら酒場に[一覧](hunts/test-board.png)が現れます。
- `gold` と `rewardItem` で報酬を指定します。Goldのみは `None`（−1）、[装備1点のみ](hunts/test-item.png)は0 G、[両方](hunts/test-both.png)も設定できます。装備は武器、防具、アクセサリから選べます。所持済みの品は重複しません。一覧の追加依頼と装備報酬は検証用です。
- 新しい出撃先を解放する場合は [CrystalMine.asset](../Assets/Farland/Presentation/Resources/Fields/CrystalMine.asset) のように `requiredQuest` に依頼IDを設定し、街の `additionalFields` と `quests` に割り当てます。通常戦のレベル目安、装備例、1勝分の `jobPoints` は出撃先ごとに変えられます。
- [再生テスト](../README.md#再生テスト)の `-checkHunts` は8街・5属性・5レベルと強打の有無を組み合わせた400条件、武器交換、回復、旧データでの再挑戦、未解放、受注、逃走、敗北、再開、複数依頼の報酬と再受注の防止を確認します。`-checkMine` は上の勝率と抽選、通常10種の連戦・宿泊、特殊2種、ジョブPT、[SQLとの比較用データ](player-data.md)を確認します。`-captureMine` の動画は全種を見られるように遭遇順だけを固定し、5戦後に一度宿泊しています。
