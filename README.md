# Farland History II

花送りの街ハーレナを出発し、三国が治める8街を巡って装備を整える、一対一のターン制 RPG の試作です。

[国王の任命から街巡り、強打の発動、黒角獣の討伐と坑道解放までの動画](docs/tutorial.mp4) ・ [チュートリアルの進め方とスキップ](docs/tutorial.md)

[オート戦闘の動画](docs/auto.mp4) ・ [連戦の操作と解除](#オート戦闘) ・ [武器の買い替えから黒角獣討伐までの動画](docs/preparation.mp4)

[黒角獣に挑むための装備と回復](docs/mine.md#酒場で準備を見直す) ・ [転職の条件とLv.1の引き継ぎ](docs/career.md) ・ [転職動画](docs/career.mp4) ・ [4職のスキル動画](docs/techniques.mp4)

[9人の戦闘動画](docs/players.mp4) ・ [選択したキャラの初戦と武器ごとの動き](docs/players.md) ・ [9人を同じ縮尺で比較](docs/players/lineup.png)

[登録から戦闘・宿泊・再開までの動画（約55秒）](docs/world.mp4) ・ [所属国、属性、顔の選び方と街道一覧](docs/world.md) ・ [ホームと地図の作画記録](docs/world-art.md)

[<img src="docs/world/home.png" alt="ホーム" width="172">](docs/world/home.png) [<img src="docs/world/portraits.png" alt="9種類のアイコン" width="172">](docs/world/portraits.png) [<img src="docs/world/allegiance.png" alt="所属国と属性" width="172">](docs/world/allegiance.png) [<img src="docs/world/map.png" alt="ワールドマップ" width="172">](docs/world/map.png)

[8街の朝・昼・夕方・夜を巡る動画](docs/daylight.mp4) ・ [8街と限定品を巡る動画](docs/markets.mp4) ・ [ワールドマップ](docs/towns/routes.png) ・ [街の詳細](docs/towns/Haarlen-guide.png) ・ [装備図鑑 全119品](docs/catalog.md)

[<img src="docs/towns/Haarlen.png" alt="ハーレナ" width="172">](docs/towns/Haarlen.png) [<img src="docs/towns/Galdobel.png" alt="ガルドベル" width="172">](docs/towns/Galdobel.png) [<img src="docs/towns/Miolca.png" alt="ミオルカ" width="172">](docs/towns/Miolca.png) [<img src="docs/towns/Rievel.png" alt="リーヴェル" width="172">](docs/towns/Rievel.png)

[<img src="docs/towns/Nemris.png" alt="ネムリス" width="172">](docs/towns/Nemris.png) [<img src="docs/towns/Lusena.png" alt="ルセナ" width="172">](docs/towns/Lusena.png) [<img src="docs/towns/Solvane.png" alt="ソルヴァン" width="172">](docs/towns/Solvane.png) [<img src="docs/towns/Safra.png" alt="サフラ" width="172">](docs/towns/Safra.png)

[草原での8戦、宿泊、再出撃の3戦（音声付き、約1分42秒）](docs/field.mp4) ・ [出撃先の選択](docs/departure.png) ・ [スライム戦](docs/field/Slime.png) ・ [草原の魔物12種と報酬](docs/grassland.md)

[蒼晶の坑道での10戦と宿泊（約1分37秒）](docs/mine.mp4) ・ [装備別の攻略目安と坑道の敵](docs/mine.md) ・ [酒場の討伐依頼](docs/hunts/offer.png) ・ [討伐報酬](docs/hunts/win.png)

[暁鐘の神殿の攻略と報酬](docs/sanctuary.md) ・ [鎮鐘の獅子](docs/sanctuary/BellLion.png) ・ [暁光竜との戦闘](docs/sanctuary/SolarDragon.png) ・ [神殿の図鑑](docs/sanctuary/book.png)

[ジョブLvアップ・習得・再出撃の動画](docs/jobs.mp4) ・ [ジョブPTと全18アビリティ](docs/jobs.md) ・ [ミミックと星冠の霊鹿の動画](docs/rare.mp4) ・ [槌と杖の戦闘動画](docs/weapons.mp4)

[特殊遭遇5か所の動画（音声付き、約53秒）](docs/exploration/encounters.mp4) ・ [修行者の塔の分かれ道](docs/exploration/fork.png) ・ [大量のGold](docs/exploration/treasure.png) ・ [ジュエル](docs/exploration/jewels.png)

## 遊び方

Unity 6000.4.9f1 でプロジェクトを開き、[Battle.unity](Assets/Farland/Battle.unity) を再生します。Game ビューは縦向きの 9:16 を推奨します。

[ハーレナから鍛冶屋の街へ（BGM付き）](docs/town.mp4) ・ [広場](docs/town.png) ・ [ステータス](docs/status.png) ・ [武具店](docs/starter-shop.png) ・ [持ち物](docs/inventory.png) ・ [住民との会話](docs/dialogue.png)

- **新しく始める** を選び、1〜8文字の名前と9種類の顔から1つを選びます。「次へ」で火の国グレンザ、水の国リュネリア、風の国セフィルから所属国を選び、本人の属性を火・水・風・光・闇から自由に選びます。「冒険を始める」で所属国の剣士に任命され、支度金50 Gを受け取ります。
- **[剣士の手引き](docs/tutorial.md)** では所属国の[国王](docs/world-art.md#三国の国王)から任命を受けます。「旅立つ」を押すと、案内役が革鎧（30 G）と木の指輪（20 G）の購入・装備、草原での戦闘、[武器種の比較](docs/tutorial/weapons.png)、装備の購入、隣の街の限定品探し、強打の習得と実戦を手伝います。案内役は[若葉竜に苦戦しそうなとき](docs/tutorial/drake.png)に逃走を勧め、[星冠の霊鹿と出会ったとき](docs/tutorial/stag.png)に大量の経験値を獲得できることを知らせます。任命状で全体をスキップできます。途中の「スキップ」では、今の説明だけ飛ばすか、以降すべての案内を終了するかを選べます。
- **ゲームを再開** で最後に訪れた街に戻ります。記録のないときは選べません。旧セーブは初回に名前・顔・所属国・属性を登録して引き継げます。広場上部の「ホーム」でタイトルへ戻れます。記録がある状態で新しく始める場合は最後に上書き確認があり、確定後も三国の国庫は残ります。
- 街の景色と住民・店主の挨拶は端末の現地時刻に従います。朝は5時、昼は10時、夕方は16時、夜は19時からです。[全32景と17人の立ち絵](docs/towns.md)を見比べられます。
- **左上の街名・本の印・紹介文** のどこをタップしても、街の詳細が開きます。街の絵と規模、背景・特徴・住民・名物・特産品を確認できます。下までスクロールすると限定装備の例があり、武具店を見てから読んでいた位置に戻れます。
- **右上の「ワールドマップ」** で街をタップし、金色の街道で隣接する街に無料で移動します。遠い街を選ぶと経由地が表示されます。各街で住民、背景とBGMが切り替わります。
- 宿代と装備代金は、街を治める国の国庫に全額入ります。街の詳細と[地図の国庫欄](docs/world/treasuries.png)で確認できます。野宿や売却では国庫は変わりません。
- 広場の下部に名前、レベル、職業、HP・MP・EXPが表示されます。**左下のキャラ画像をタップ**すると、所属国、本人の属性、能力値、装備、草原の「若葉竜」に対する戦闘予測を確認できます。[アイコン変更](docs/world/icons.png)で顔と戦闘中の姿をまとめて選び直せます。「持ち物・装備」で付け替えた後は「ステータスに戻る」で変更後の数値を確認できます。
- 左の店先か「武具店」をタップしたら、[一覧](docs/starter-shop.png)から商品を選びます。「購入する」で持ち物に追加します。装備は自分で変更するまでそのままです。「持ち物で見る」か広場の「持ち物」から品を選び、「装備する」で切り替えます。最初は50 Gとショートソードを持っています。
- **持ち物 → 品を選択 → 売却 → 売却する** で、購入時に支払った額の半分が戻ります。1G未満は切り捨てます。装備中の品を売るときは変更後の装備と所持金が表示されます。最後の武器1本は残ります。[売却画面](docs/sale-confirm.png) ・ [購入から売却までの動画](docs/sales.mp4)
- 花売り、鍛冶屋、腰掛けた旅人は、その場で呼吸やまばたきをし、ときどき手を振ったり遠くを眺めたりします。住民か頭上の吹き出しを直接タップして会話します。縦長の画面では広場の空いた場所を左右にドラッグして両側の通りを見られます。
- **そよ風の草原（目安 Lv.1〜20）** は全8街の「出撃」から選べます。通常の報酬は16〜60 G、10〜30 EXP、ジョブPT +1です。
- **酒場の討伐依頼** で「坑口を塞ぐ黒角獣」を受注し、討伐すると[蒼晶の坑道](docs/mine.md)が全街で解放されます。依頼報酬は3,000 Gのみで、戦闘分の45 EXPとジョブPT +1も入ります。所持金が20,000 Gに達すると[武器の買い替え](docs/hunts/weapon-advice.png)や防具の新調を案内し、戦力に応じて[宿泊](docs/tutorial/hunt-rest.png)や草原での育成を勧めます。先に挑むこともできます。
- **蒼晶の坑道** は通常戦で435〜890 G、30〜45 EXP、特殊な魔物も含めて1勝ごとに **ジョブPT +2** です。初期装備では坑道はLv.20、黒角獣はLv.25が目安です。白花の剣と歩兵の胸甲を装備し、強打を使うならどちらもLv.10が目安です。
- **[暁鐘の神殿](docs/sanctuary.md)** は坑道解放後に、酒場の「暁を閉ざす獅子」を達成すると全街から出撃できます。通常戦は2,600〜4,300 G、45〜60 EXP、ジョブPT +3です。残り火の剣と歩兵の胸甲で強打を使うならLv.35、初期装備なら通常戦はLv.45、獅子はLv.55が目安です。
- 通常の敵抽選では、草原・坑道・神殿の各10種がそれぞれ9.4%、[ミミック](docs/field/mimic-intro.png)が4%、[星冠の霊鹿](docs/field/stag-intro.png)が2%です。ミミックは25,000〜50,000G・100EXP、霊鹿は各地の通常敵の平均Goldの5倍（草原140G、坑道3,368G、神殿17,350G）・1,000EXPです。
- **[モンスター図鑑](docs/bestiary.md)** は街の「探索録」とステータス画面から開けます。各フィールド固有の10種を倒して図鑑で報酬を受け取ると、所属国の王から草原では滋養草（スタミナ＋20）、坑道では霊気の丹1個、神殿では霊気の丹2個（1個につき＋50）がもらえます。ミミックと星冠の霊鹿は共通の希少種です。
- **街の「探索録」** から[特殊な場所23か所と幻の遭遇20種](docs/encounters.md)の記録、出現率と予兆、レア装備の強化・奉納・交換、フリマ、オート設定を開けます。特殊な場所は草原・坑道・神殿での連戦中に現れます。酒場の討伐は対象外です。
- 特殊な場所に到着すると、[場所の全景、レア度、報酬の目安と連鎖先ごとの確率](docs/exploration/forest.png)を表示してから[現地での戦闘](docs/exploration/forest-fight.png)に移ります。[修行者の塔](docs/exploration/tower-arrival.png)では[塔内の修練場](docs/exploration/tower.png)で戦います。勝利後は[分かれ道の絵](docs/exploration/fork.png)の左半分か右半分をタップすると、[上り階段](docs/exploration/stairs.png)か[行き止まり](docs/exploration/dead-end.png)が分かります。
- [満月の夜空](docs/exploration/moon.png)ではラッシュ中の毎戦の確率と、最終戦で外れたときだけ行う抽選の確率を別々に表示します。金・虹の変化が起きても、ジュエルの倍率と連鎖確率を一緒に確認できます。
- [古戦場跡](docs/exploration/ruins.mp4)では亡霊が2体続けて現れます。敵名の横に「1/2」「2/2」が表示され、2体目を倒すと勝利です。
- [星降る夜空](docs/exploration/star-chest.mp4)と十六夜の滝では、勝利の精算時に装備が「探索録 → レア装備」に入ります。流星が落ちると[宝箱](docs/exploration/chest.png)が自動で開き、[装備名と性能](docs/exploration/star-item.png)が表示されます。開封を待たずに次の戦闘に進んだり、街に戻ったりできます。
- 戦闘上部にはプレイヤーと敵のHP・MP、剣の横に攻撃、盾の横に防御を表示します。[縦画面](docs/exploration/forest-fight.png)・[横画面](docs/exploration/wide.png)・[探索録](docs/exploration/journal.png)・[星図](docs/exploration/atlas.png)
- 草原・坑道・神殿で勝つと左の「戦闘を続ける」で次の相手を抽選します。通常戦では[オート](#オート戦闘)がオンなら3秒後に次の相手に進みます。ミミック・星冠の霊鹿に勝った後も同じく3秒で連戦します。特殊エリアでの戦闘後は一時停止します。同じ魔物が続けて出ることもあります。残りHP・MPは連戦と帰還のどちらでも引き継ぎます。レベルアップすると最大値が上がります。右の「街に戻る」で出撃元の街に戻り、連戦の合計を確認できます。途中で負けたり逃げたりしても、それまでの勝利報酬は残ります。
- **[スタミナ不足](docs/stamina/exhausted.png)** のときは「戦闘を続ける」を押せません。ボタンに次の回復までの時間を表示し、オートを一時停止します。スタミナが1回復したら[「戦闘を続ける」で再開できます](docs/stamina/restored.png)。回復を待たずに「街に戻る」こともできます。[横画面の表示](docs/stamina/wide.png)
- 探索ゲージが100たまるたび、[通常ブースト](docs/boost/normal.png)（特殊エリアの対象入口が10戦、1.5倍）か、1/15の確率で[超ブースト](docs/boost/super.png)（50戦、2倍）が始まります。戦闘画面の帯に倍率と残り戦数を表示します。街では[探索録](docs/boost/journal.png)で確認できます。神秘の森で勝つと基本15%で精霊の泉に進みます。連鎖の確率はブースト中も変わりません。
- 街のBGMは出撃先を選ぶまで流れ、草原や坑道では各地の曲に切り替わります。超ブースト中は[画面上部の金色の帯だけに稲妻が走り](docs/boost/forest.png)、前作の通常戦闘BGM 2が流れます。次の5か所以外では、特殊エリアの予告や戦闘、報酬、ラッシュを挟んでも曲が続きます。帰還すると街のBGMに戻ります。[発動から神秘の森での戦闘と帰還まで（音声付き、約35秒）](docs/super-boost.mp4)
- 前作で専用曲のあった5か所では、[同じ曲](Assets/Farland/Presentation/BattleMusic.cs)が流れます。星降る夜空と十六夜の滝は `star`、輝石の廃都は `stone`、深紅の魔境は `kokushi`、月下の砂漠都市は `desert`。魔境と砂漠都市は「空気が変わった…」の間だけ無音になります。超ブースト中も戦闘結果の画面までは固有曲を優先します。次の戦闘で超ブーストが残っていれば通常戦闘BGM 2の続きに、切れていればフィールドの曲に戻ります。次もこの5か所のいずれかなら、移動先の固有曲を優先します。[超ブースト → 輝石の廃都 → 超ブースト（音声付き、約20秒）](docs/site-music.mp4)

## 宿屋

[宿泊前](docs/inn.png) ・ [宿泊後](docs/rested.png) ・ [所持金不足のとき](docs/camp.png) ・ [野宿後](docs/camped.png) ・ [料金の計算方法](docs/towns.md#宿泊料金)

- 下部の「宿屋」か、広場右側の宿の看板・建物をタップすると、表示された宿代を支払ってHP・MPが全回復します。全快時に料金はかかりません。
- ハーレナの発展度は150です。HPとMPの不足合計が1〜100なら5G、101以上は超過分と街の発展度から決まります。たとえばHP 1 / 90、MP 0 / 50なら11Gです。
- 敗北したときはHP 1で帰還します。所持金が足りないときは「野宿」でHPだけを無料で回復できます。MPはそのままです。

## 戦闘画面

[スライム戦の表示](docs/field/Slime.png) ・ [逃走失敗](docs/flee-failed.png) ・ [逃走成功](docs/fled.png) ・ [レベルアップと上昇値](docs/field/promotion.png)

- 上段に味方、下段に敵を表示します。各段は左から画像、HPとMPのバー（2行）、攻撃と防御（2行）の順で、名前・属性・レベルはバーの上に並びます（味方の属性はステータス画面に出る本人の属性です）。両者のHPバーは同じ位置・同じ長さで左から減るため、どちらが削れているか一目で比べられます。項目名と数値はバーの外側に並びます。金色のEXPバーで現在のレベルで得た経験値と、次のレベルまでの残りを確認できます。
- [緑のジョブ欄](docs/jobs/round-100.png)には **ジョブLv、所持ジョブPT、次のジョブLvまでの残り勝利数** が表示されます。特殊エリアでは残りPT、Lv.5では「ジョブLv上限」が表示されます。縦画面ではEXPの下、横に広い画面では右隣にあります。
- **「攻撃」** は全武器共通です。ボタンには予測ダメージを表示しません。命中時に実際のダメージが相手の上に出ます。見習い戦士が「強打」を習得すると、使用後は1ターンごとに宝石が1つ点灯し、[1段階目](docs/charging.png)から主人公に青い光が集まります。
- [強打を習得](docs/jobs/book.png)すると、戦闘開始時から宝石が3つ点灯した状態で始まり、必要なMPがあれば **「強打　発動可能」** と表示されます。使用後は3ターンで宝石がそろい、再び使えます。[足元の魔法陣と武器の光](docs/danger.png)が強まり、強打ボタンが金色に光ります。[横画面](docs/ready-wide.png)でも敵の強攻撃の予兆と同時に確認できます。[MP不足](docs/low-mana.png)のときはボタンを押せません。
- 強打を使うと宝石3個と最大MPの25%（端数切り捨て）を消費します。全武器で物理攻撃です。基本倍率は130%で、武器種のスキル倍率を掛けます。命中すると **20%の確率で[二連強打](docs/jobs.md#二連強打)** に派生し、追加のMP消費なしで同じダメージをもう一度与えます。攻撃もスキルも、速さの差や武器によって命中率が変わり、会心が発生します。命中率や会心率は街のステータス画面で確認できます。詳しくは[ダメージの計算方法](docs/equipment.md#計算する順序)を参照してください。
- **「逃げる」の成功率は50%です。** 成功するとその戦闘は報酬なしで終了し、街に戻れます。失敗すると敵が反撃します。逃走を試みても自分のMPは変わりません。失敗したターンもチャージは進みます。
- 敵は3ターンごとに10MPを使って強攻撃を繰り出します。MPが足りないときは通常の攻撃に切り替えます。強打と敵の強攻撃が命中して相手が生き残ると、一定の確率で与ダメージを3ターン20%下げます。神秘が高いほど相手に弱体を付与しやすく、自分は受けにくくなります。
- スキルゲージ右の「× 1」「× 2」で1倍速と2倍速を切り替えます。戦闘の演出はスキップできません。ターンの演出中はボタンが表示されず、最後まで再生してから次の行動を選べます。

敵を倒した一撃は、残りHPを超えた分も含めて[実際のダメージ](docs/finishing-hit.png)を表示します。[撃破音](Assets/Farland/Presentation/Resources/Victory.wav)とともにコインが跳ね、敵の頭上に[獲得したGold・EXP・ジョブPT](docs/coins.png)が表示されます。大きな報酬には[宝箱とジュエルの演出](docs/exploration/prize.png)が加わります。戦闘前の[テロップ](docs/encounters.md#戦闘前のテロップ)には報酬の目安だけが出ます。

レベルアップ時には金管とティンパニにベルを重ねた[2.3秒のファンファーレ](Assets/Farland/Presentation/Resources/lvup.wav)が鳴り、主人公の上に[レベルと上昇した能力値](docs/field/promotion.png)が表示されます。キャラLvとジョブLvが同時に上がっても1回だけ鳴ります。[草原の動画](docs/field.mp4)の約62秒にあるレベルアップの場面は音源変更前のものです。

### オート戦闘

スキルゲージ左の **「オート」** を押すと、緑色の「オート中」に切り替わります。草原・坑道・神殿の通常戦では、勝利後に **「戦闘を続ける」の残り時間を3秒から数え、次の敵と戦います。** 倍速設定を変えても待ち時間は3秒です。

[<img src="docs/auto/on.png" alt="オート中" width="203">](docs/auto/on.png) [<img src="docs/auto/wait.png" alt="勝利後の3秒待機" width="203">](docs/auto/wait.png) [<img src="docs/auto/last.png" alt="倍速でも残り1秒まで表示" width="203">](docs/auto/last.png)

- [ミミック](docs/auto/stopped.png)と[星冠の霊鹿](docs/auto/stag.png)に勝った場合も、ゴングは鳴らず3秒後に次の戦闘へ進みます。どちらも通常フィールド限定です。
- **特殊エリアでの戦闘後は、設定をオンにしたまま一時停止します。** [神秘の森](docs/auto/forest.png)などで勝つと、一時停止マーク付きの「オートON」が表示されます。カウントダウンは始まりません。**「戦闘を続ける」** を押すと、次の敵から自動で戦います。
- 遭遇時の予兆や幻の遭遇で操作を待つときはゴングを鳴らしません。戦闘後にオートが止まると[前作のゴング](Assets/Farland/Presentation/Resources/battle_end.mp3)が1回鳴ります。勝利音やレベルアップ音があるときは、その音が終わってから鳴らします。[動画](docs/auto.mp4)の約57秒、神秘の森での勝利後に聞けます。
- 自動で攻撃し、チャージとMPが足りれば習得済みの[強打](docs/auto/skill.png)や職業の攻撃スキルを使います。魔術師は敵との属性相性を考慮し、僧侶はHPが半分以下のときヒールを使います。自動で逃げることはありません。
- 待ち時間中に「戦闘を続ける」を押すと、すぐに次の戦闘へ進みます。「街に戻る」を押すと自動進行を止めて帰還します。オートの設定は街に戻っても残り、次の出撃では最初から「オート中」で戦います。残りHP・MPは手動での連戦と同じように引き継ぎます。
- **「オート中」または一時停止中の「オートON」を押すと[オフ](docs/auto/off.png)** になります。進行中のターンは最後まで再生します。「攻撃」「逃げる」やスキルを手動で選んでも解除します。
- **戦闘後のチュートリアルでも一時停止します。** 説明を閉じた後も「戦闘を続ける」を押すまで待ちます。初めて[二連強打に派生したとき](docs/jobs/double-blow.mp4)は戦闘中でも一時停止します。
- 敗北・逃走時と、討伐依頼の決着時にも自動進行は止まります。自動で停止した場合は設定が残ります。アプリを離れた間やチュートリアルのスキップ選択中は待ち時間も止まります。アプリを再起動するかホーム画面に戻ると、オートは解除されます。

[ミミック撃破後も自動で連戦し、神秘の森で一時停止する様子（約63秒）](docs/auto.mp4) ・ [横向きの表示](docs/auto/wide.png) ・ [手動の初期状態](docs/auto/off.png) ・ [倍速でのカウントダウン](docs/auto/double.png)

## 街と品ぞろえ

[<img src="docs/towns/light-Haarlen-Morning.png" alt="ハーレナの朝" width="182">](docs/towns/light-Haarlen-Morning.png) [<img src="docs/towns/light-Haarlen-Day.png" alt="ハーレナの昼" width="182">](docs/towns/light-Haarlen-Day.png) [<img src="docs/towns/light-Haarlen-Evening.png" alt="ハーレナの夕方" width="182">](docs/towns/light-Haarlen-Evening.png) [<img src="docs/towns/light-Haarlen-Night.png" alt="ハーレナの夜" width="182">](docs/towns/light-Haarlen-Night.png)

| 街と説明 | 属性 | 得意な武器 | その街の住民 |
| --- | --- | --- | --- |
| [ハーレナ](docs/towns/Haarlen-guide.png)　旅立つ人に、泉の白花を二輪贈る街。 | 光 | 剣とナイフ | ミナ・ガル・ルカ |
| [ガルドベル](docs/towns/Galdobel-guide.png)　炉番の交替を告げる大鐘が、朱の峡谷に響く。 | 火 | 槌と剣 | ベリト・イーダ |
| [ミオルカ](docs/towns/Miolca-guide.png)　潮が引くと、沖の灯台へ白い道が現れる。 | 水 | 槍と杖 | ネレア・オルソ |
| [リーヴェル](docs/towns/Rievel-guide.png)　丘を渡る追い風に乗り、帆車が集まる宿場。 | 風 | ナイフと槍 | フィン・ティル |
| [ネムリス](docs/towns/Nemris-guide.png)　満月の夜、月樹の下に薬師の市が立つ。 | 闇 | 杖とナイフ | セレン・ユアン |
| [ルセナ](docs/towns/Lusena-guide.png)　雪明かりに青く輝く、氷彫師と渡し守の湖畔。 | 水 | 槌とナイフ | ノエラ・ヴァル |
| [ソルヴァン](docs/towns/Solvane-guide.png)　雲海の上の天球儀が、各地に季節を告げる。 | 光 | 槍と杖 | ラウル・エルナ |
| [サフラ](docs/towns/Safra-guide.png)　赤砂の峠を越え、隊商が井戸を囲む街。 | 火 | 槍と剣 | サディア・カイム |

各街の武具店は **武器・防具・アクセサリをそれぞれ6〜12品** 扱います。現在の8街では武器6〜9本、防具6〜10点、アクセサリ6〜10点です。ハーレナでは[剣3本とナイフ3本](docs/starter-shop.png)、[防具6点](docs/towns/Haarlen-Armor-all.png)、[アクセサリ7点](docs/towns/Haarlen-Accessory-all.png)が並びます。草原で資金を貯めたら、槌を買うならガルドベル、槍ならソルヴァン、杖ならミオルカへ移動できます。

各タブには全店共通品と街の限定品を合わせた品数が表示されます。武器はその街で扱う武器種で絞り込めます。「限定」を選ぶと街の限定品だけが並びます。持ち物ではどの街で買った品も装備・売却できます。[8街の品ぞろえと価格](docs/catalog.md)

## 装備

本人と同じ属性の装備は、武器の威力と防具の防御が1.2倍、アクセサリの効果が1.5倍になります。一覧は基礎値、[購入前の詳細](docs/world/bonus.png)とステータスは補正後の値を表示します。

[武器54本・防具32点・アクセサリ33点の一覧](docs/catalog.md) ・ [戦闘計算と調整方法](docs/equipment.md) ・ [装備後のステータス](docs/status-equipped.png) ・ [防具](docs/armor.png) ・ [アクセサリ](docs/accessory.png) ・ [会心](docs/critical.png) ・ [ミス](docs/miss.png)

[槌の構え](docs/field/hammer-idle.png) ・ [振り下ろし](docs/field/hammer-strike.png) ・ [杖での打撃](docs/field/staff-strike.png) ・ [杖の強打](docs/field/staff-skill.png)

武器、防具、アクセサリを1点ずつ装備できます。武器の威力は基礎攻撃に足す固定値です。杖は知力を基準に攻撃力を計算し、通常攻撃と強打は物理扱いです。武具店の「比較表」で5種の[基礎命中、会心率、会心倍率、スキル倍率](docs/tutorial/weapons.png)と戦い方の違いを確認できます。ショートソードの威力10・重さ5を基準に、重さ1の差を威力2に換算して武器種ごとの強さと価格を調整しています。基礎速さから3枠の総重量を引くと戦闘時の速さになります。武具店では装備を変えたときの速さ、命中率、自動回避率、会心倍率、スキル倍率、属性相性を比較できます。

## ジョブとアビリティ

1勝の基本ジョブPTは **暁鐘の神殿で3、蒼晶の坑道で2、草原・討伐依頼で1** です。職業ごとの累計が **100、500、3,000、15,000 PT** に達するとジョブLv.2〜5に進み、見習い戦士以外は[職業名も進化](docs/jobs.md#職業名の進化)します。熟練度としてPTを使っても、累計PTとジョブLvは維持されます。

- **メイン** は職業とジョブLvで自動的に決まります。見習い戦士のEXPアップは＋5%から始まり、ジョブLv.5で＋25%です。
- **習得** は街のキャラ画像 →「アビリティ」から。各系統をLv.1から順に習得し、スキルは最上位の技を使えます。見習い戦士の強打は10 PT、パリィは100 PTです。
- **[鍛錬](docs/jobs.md#鍛錬と能力の上限)** は、ステータス画面下の「アビリティ」の右隣から開きます。8つの基礎能力と現在の上限を確認し、ジョブPTで職業ごとに得意な能力の上限を上げられます。
- **サブ設定** では習得済みのアビリティを1つ選べます。メインも熟練度で習得すると転職後にサブで使えます。現在のメインと同系統の効果は重複しません。

[<img src="docs/jobs/mastery-status.png" alt="メインとサブの確認" width="210">](docs/jobs/mastery-status.png)
[<img src="docs/jobs/mastery-locked.png" alt="前提となるスキルと習得費用" width="210">](docs/jobs/mastery-locked.png)
[<img src="docs/jobs/bonus-preview.png" alt="最上位職の転職ボーナス" width="210">](docs/jobs/bonus-preview.png)

[職業別の習得費用と効果](docs/jobs.md) ・ [見習い戦士のジョブLvアップと習得動画](docs/jobs.mp4) ・ [4職の進化演出（0:45から）](docs/jobs.mp4#t=45)

**[転職](docs/career.md)** はキャラLv.50以上で、街のキャラ画像から選べます。ジョブLv.1・累計0 PTでも、見習い戦士・剣士・シーフ・僧侶・魔術師の5職を選べます。[見習い戦士に戻る](docs/career.md#見習い戦士に戻る)ときや、同じ職で鍛え直すときも条件は共通です。序盤はLv.50での転職がおすすめです。能力を重視するなら、Lv.100まで鍛えると引き継ぎに有利です。

転職先のジョブLvが上がると[職業補正](docs/career.md#ジョブlvと転職ボーナス)が増え、ジョブLv.5では前作の天上職と同じ値になります。見習い戦士の職業補正は剣士系と共通です。

[転職前の引き継ぎ幅](docs/jobs/bonus-preview.png) ・ [抽選後の結果](docs/jobs/bonus-result.png) ・ [開戦時から使える職業スキル](docs/jobs/mastery-battle.png)

スキルの条件は全職業で共通です。戦闘開始時（1ターン目）から使え、使用後は3ターンで再び選択できます。消費は最大MP・技の段階・詠唱集中の効果に応じて決まり、回復なしで満タンから2〜4回使えます。剣士の闘気充填はMPを回復します。

## プレイヤーの成長

[勝利後の経験値](docs/town-reward.png) ・ [レベルアップ](docs/level-up.png) ・ [能力値の上昇](docs/status-level-up.png) ・ [強打とMP消費](docs/nova.png)

初期職業は見習い戦士です。100EXPごとにレベルが上がり、Lv.100で上限になります。勝利するとEXPが更新され、レベルが上がった場合は主人公の頭上にレベルの変化と伸びた能力が表示されます。帰還時には広場にレベルの変化が表示されます。キャラ画像をタップすると、ステータス画面の「成長」で各能力の増加量を確認できます。

敵もプレイヤーと同じ8つの能力を持ちます。以下は初期の剣を持った見習い戦士の値です。敵ごとの値は[草原の一覧](docs/grassland.md#魔物12種)にまとめています。

| 能力 | Lv.1 | 効果 |
| --- | ---: | --- |
| HP | 90 | 0になると敗北 |
| MP | 50 | 強打は初期値で12消費。レベルや転職による成長に応じて変化 |
| 攻撃 | 24 | 基礎攻撃14と剣の威力10の合計。物理スキルにも使用 |
| 防御 | 10 | 物理ダメージを軽減。魔法に対しては防御の半分を使用 |
| 速さ | 12 | 基礎速さ17から剣の重さ5を引いた値。敵との差で命中率と自動回避率が変化 |
| 知力 | 15 | 杖の攻撃力と強打の計算に使用 |
| 信仰 | 10 | 物理・魔法の被ダメージを軽減 |
| 神秘 | 10 | 敵への弱体成功率を上げ、自分が弱体を受ける確率を下げる |

[弱体の付与率と耐性](docs/equipment.md#神秘と弱体) ・ [強攻撃の予兆](docs/danger.png) ・ [双方が弱体化した例](docs/both-weakened.png)

見習い戦士を基準に、剣士はHP・攻撃・防御、シーフは速さ・神秘、魔術師はMP・知力、僧侶はMP・信仰が伸びやすくなります。転職するときは**各基礎能力の38%〜2/3を個別に抽選**し、最低値を保証してから転職先の職業補正を加えます。装備・アビリティは抽選から除きます。新しい職業でLv.1、EXP 0、HP・MP全快となり、前職の習得状況は残ります。

セーブデータの正本はSupabaseです。起動時に `public.load()` を読み、購入・装備・移動などは操作ごとのRPCで確定します。通常の戦闘は最大10戦ごとにサーバーで再計算し、特殊な場所や帰還時には区切って精算します。未精算の連戦が残った場合は、次の起動でHP1、予約したスタミナの返却なしで終了します。端末に保存するのは認証情報と操作・表示の設定です。詳しくは[データの保存と検証手順](docs/player-data.md)を参照してください。

## 街を追加する

Unity の **Farland → ハーレナから新しい街を作成** で [Haarlen.asset](Assets/Farland/Presentation/Resources/Towns/Haarlen.asset) を複製します。街ごとに背景、BGM、施設、品揃え、住民、会話、仕草、出撃先のフィールド、酒場の依頼を設定できます。シーンの `Battle` を選ぶと、再生中に `Battle Screen → Preview Town Time` で4つの時間帯を確認できます。`Battle Screen → Starting Town` で新規プレイヤーの最初の街を指定します。街を複製すると、住民と店主の画像、会話、街の説明が空になります。新しい街の住民を登録し、Inspector で「ワールドマップと販売台帳に登録」を選びます。支配国・位置・街の絵柄を設定し、既存の街へつながる街道を登録します。

[街の作成と接続の手順](docs/towns.md) ・ [ハーレナの素材](docs/town-art.md) ・ [4街と住民8人の画像・生成記録](docs/markets-art.md) ・ [ルセナ・ソルヴァン・サフラの画像と生成記録](docs/routes-art.md)

## 戦闘画面の構成

| ファイル | 役割 |
|---|---|
| [Inn.cs](Assets/Farland/Core/Inn.cs) | 街の発展度とHP・MPの不足量による宿代計算 |
| [JobChange.cs](Assets/Farland/Core/JobChange.cs) ・ [TownJobChange.cs](Assets/Farland/Presentation/TownJobChange.cs) | 転職条件、基礎能力の割合抽選、転職先の比較と結果表示 |
| [JobSkill.cs](Assets/Farland/Core/JobSkill.cs) ・ [BattleSkills.cs](Assets/Farland/Presentation/BattleSkills.cs) | 職業スキルの効果、最大MPに連動する消費量、戦闘時の技選択 |
| [RecruitGuide.cs](Assets/Farland/Presentation/RecruitGuide.cs) と [RecruitLessons.cs](Assets/Farland/Presentation/RecruitLessons.cs) | 任命状、[案内役の表情](Assets/Farland/Presentation/Resources/Art/RecruitAdvisor.png)、戦力に応じた逃走の助言、習得とスキップ |
| [HomeScreen.cs](Assets/Farland/Presentation/HomeScreen.cs) と [PlayerPortrait.cs](Assets/Farland/Presentation/PlayerPortrait.cs) | 再開、新規登録、アイコンと戦闘用キャラの選択 |
| [Country.cs](Assets/Farland/Core/Country.cs) と [TownTravel.cs](Assets/Farland/Presentation/TownTravel.cs) | 国名、地図、隣接街への移動と国庫表示 |
| [TownInventory.cs](Assets/Farland/Presentation/TownInventory.cs) | 戦闘結果と残りHP・MPの記録、宿泊、野宿、購入品、プロフィールと国庫の管理 |
| [Equipment.cs](Assets/Farland/Core/Equipment.cs) | 装備マスタ、武器種別の補正、3枠の組み合わせ |
| [CombatStats.cs](Assets/Farland/Core/CombatStats.cs) | 敵味方共通の8能力、装備・重量・属性相性を反映した戦闘計算 |
| [TownStatus.cs](Assets/Farland/Presentation/TownStatus.cs) | キャラ画像から開くステータス画面、基礎値・上限・装備補正と戦闘予測 |
| [TownClock.cs](Assets/Farland/Presentation/TownClock.cs) と [TownStage.cs](Assets/Farland/Presentation/TownStage.cs) | 時間の区切り、街の背景や光の切り替え、住民の影と仕草 |
| [TownGuide.cs](Assets/Farland/Presentation/TownGuide.cs) | 街名から開く街の説明 |
| [TownTravel.cs](Assets/Farland/Presentation/TownTravel.cs) | 行き先、得意な武器、限定品の案内 |
| [MarketCatalog.asset](Assets/Farland/Presentation/Resources/MarketCatalog.asset) | 全街共通品、街別の限定品、価格、領地、地図座標、街道 |
| [TownEquipment.cs](Assets/Farland/Presentation/TownEquipment.cs) | 武器種の絞り込み、購入前の比較、装備の着脱と売却確認 |
| [FieldScreen.cs](Assets/Farland/Presentation/FieldScreen.cs) | 出撃先の選択とキャンセル |
| [QuestCatalog.asset](Assets/Farland/Presentation/Resources/QuestCatalog.asset) と [TownTavern.cs](Assets/Farland/Presentation/TownTavern.cs) | 酒場の依頼一覧・受注、討伐対象、Goldと装備報酬 |
| [TownHunts.cs](Assets/Farland/Presentation/TownHunts.cs) | 受注と達成、出撃先の解放、武器・防具・回復の提案 |
| [WeaponGuide.cs](Assets/Farland/Presentation/WeaponGuide.cs) | 武器5種の選び方と補正の比較 |
| [FieldLayout.cs](Assets/Farland/Presentation/FieldLayout.cs) | 出撃先ごとの背景・BGM、通常敵の照合、レベル目安、装備例、必要な依頼とジョブPT |
| [BattleCloud.cs](Assets/Farland/Presentation/BattleCloud.cs) ・ [BattleExploration.cs](Assets/Farland/Presentation/BattleExploration.cs) | サーバーが決定した敵・予兆・報酬の表示、出撃と精算、分岐の選択 |
| [BattleBestiary.cs](Assets/Farland/Presentation/BattleBestiary.cs) ・ [TownStamina.cs](Assets/Farland/Presentation/TownStamina.cs) | モンスター図鑑、国王からの報酬、スタミナ回復 |
| [BattleJournal.cs](Assets/Farland/Presentation/BattleJournal.cs) ・ [BattleAtlas.cs](Assets/Farland/Presentation/BattleAtlas.cs) ・ [BattleRelics.cs](Assets/Farland/Presentation/BattleRelics.cs) | 探索録、星図、幻の回想、レア装備、フリマ |
| [Opponent.cs](Assets/Farland/Core/Opponent.cs) | 草原・坑道・神殿の通常30種、特殊2種、黒角獣、鎮鐘の獅子の能力、技名、報酬 |
| [FieldStage.cs](Assets/Farland/Presentation/FieldStage.cs) と [MonsterArt.cs](Assets/Farland/Presentation/Combat/MonsterArt.cs) | 草原・坑道・神殿の描画、魔物の姿勢・移動・攻撃演出 |
| [BattleRolls.cs](Assets/Farland/Core/BattleRolls.cs) | 前作の乱数、物理・魔法のダメージ、命中と会心の判定 |
| [Duel.cs](Assets/Farland/Core/Duel.cs) | オート時の行動選択と各ターンの処理、実ダメージと残りHPの記録、MP・弱体・勝敗の管理 |
| [JobProgress.cs](Assets/Farland/Core/JobProgress.cs) ・ [JobAbility.cs](Assets/Farland/Core/JobAbility.cs) ・ [TownAbilities.cs](Assets/Farland/Presentation/TownAbilities.cs) | ジョブ成長とアビリティの効果、習得画面 |
| [Arena.Arrival.cs](Assets/Farland/Presentation/Arena.Arrival.cs) | ミミックと星冠の霊鹿の登場演出 |
| [BattleScreen.cs](Assets/Farland/Presentation/BattleScreen.cs) | コマンド、HP・MP・EXP、ジョブLv・ジョブPT、レベルアップ表示、ターン進行、効果音 |
| [BattleAuto.cs](Assets/Farland/Presentation/BattleAuto.cs) | オート切り替え、勝利後3秒の連戦、スタミナ不足と回復の表示、手動操作・一時停止・帰還時の制御 |
| [BattleStage.cs](Assets/Farland/Presentation/Combat/BattleStage.cs) | 透視投影カメラ、移動、ポーズ、光の制御 |
| [EncounterScenery.cs](Assets/Farland/Presentation/EncounterScenery.cs) | 場所ごとの登場画面と戦闘用の背景、足元の位置 |
| [EncounterIntro.cs](Assets/Farland/Presentation/EncounterIntro.cs) | 地名、星、報酬、分岐候補と再訪時のスキップ |
| [Knight.cs](Assets/Farland/Presentation/Combat/Knight.cs) | 2D原画の各コマの切り出し、足位置の調整、左右の反転 |
| [Arena.cs](Assets/Farland/Presentation/Arena.cs) | ワールド座標と同期した攻撃演出、顔絵、カットイン |
| [Arena.Charge.cs](Assets/Farland/Presentation/Arena.Charge.cs) と [Charge.shader](Assets/Farland/Presentation/Resources/Charge.shader) | 強打の発動表示、キャラと武器の発光、足元の魔法陣 |
| [Arena.Rewards.cs](Assets/Farland/Presentation/Arena.Rewards.cs) | 敵の頭上の報酬位置とコインの回転・跳ね返り |
| [Resources](Assets/Farland/Presentation/Resources) | UI Toolkit の UXML と USS、シェーダー、画像、音、フォント |

[設計案](docs/architecture.md) と [画像素材の生成記録](docs/art-direction.md) も参照してください。フォントのライセンスは Assets/Farland/Presentation 内の各 OFL.txt にあります。

## 再生テスト

**普段は検証したい画面のオプションをまとめて指定**します。例として `-checkAuto -checkWorld -checkField -checkTutorial` は1回の起動で4本を実行します。各画面の前にシーンと検証用データを初期化し、各所要時間をログに残します。`-checkAll` はすべての画面を検証し、`-checkRules` 単独ならプレイモードに入らず共通ルールのみ検証します。

戦闘ロジックの変更時は `-checkRules -exportSample` で全119品・全職業・草原12種を含む代表例を出力できます。使い捨ての空のテストDBで `psql -X -v sample=1 -v training=1 -f Tests/PlayerData/verify.sql` を実行すると、UnityとDBの計44,220例を照合します。通常プレイ用のDBにはテストを流さないでください。全組み合わせの検証は引き続き `-exportDuels` と `-v duels=1 -v fields=1` で行えます。

探索画面は `-checkEncounters` で確認できます。テスト用の空のPostgreSQLで `psql -X -v fixtures=1 -f Tests/PlayerData/verify.sql` を実行すると、架空のプレイヤーで取得した応答を `Logs/encounters.json` に出力します。Unityに `-checkEncounters -withEncounterFixtures` を指定すると、43か所の応答と2,842件の戦闘計算を照合し、星降る夜空で自動開封を待つ場合と開封前に帰還する場合の両方で装備が1個だけ増えることを検証します。古戦場跡での2連戦と、次の遭遇時にゴングが鳴らないことも確認します。実プレイヤーのデータや認証トークンは使用しません。

同じ `-v fixtures=1` で `Logs/bestiary.json`、`Logs/sanctuary.json`、`Logs/settings.json`、`Logs/super-boost.json` も作成されます。`-checkBestiary -checkSanctuary -withEncounterFixtures` で図鑑、3フィールドの報酬受け取り、アイテム回復、[戦闘・遭遇・連鎖のデバッグ倍率](docs/player-data.md#デバッグ用の倍率)の表示と戦闘精算、超ブーストの発動・持ち越し・BGMを検証できます。`-captureBoost -withEncounterFixtures` で通常ブーストから超ブーストへの切り替え、草原での連戦、神秘の森の予告と戦闘、帰還までを録画します。

`-checkSiteMusic -withEncounterFixtures` で5か所の固有曲、予告の無音、超レアエリア間の移動、超ブーストの残り戦数に応じた次戦の曲を検証します。`-captureSiteMusic -withEncounterFixtures` で草原から輝石の廃都を経て草原に戻る連戦を録画します。

戦闘前のテロップと連鎖確率、戦闘用の背景、出現から戦闘開始までの時間は `-checkEncounterArt -withEncounterFixtures -screenshots` で43か所すべてを検査します。`-captureRuins` または `-captureStarChest` に `-withEncounterFixtures` を付けると、それぞれ古戦場跡から星降る湖への移動、星降る夜空の自動開封までを録画できます。`-captureEncounters -withEncounterFixtures` では森、塔、夜空、魔境、前作の勇者の順に録画します。`-checkStamina` では最後の1戦、連戦の停止と回復、帰還までを検査します。

通常はPNG保存を省きます。画面とボタンの操作、描画の検査は実行します。画像を確認するときは `-screenshots`、録画時は従来の `-capture…` を1つ指定してください。バランスの簡易試算は `python3 Tests/Balance/encounters.py --quick` で各30万戦、通常版は各600万戦です。

macOS でこのプロジェクトを開いている Unity を閉じ、リポジトリ直下で実行します。描画のためグラフィックス環境が必要です。

```sh
mkdir -p Logs
/Applications/Unity/Hub/Editor/6000.4.9f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath "$PWD" -executeMethod BattleCheck.Run \
  -logFile "$PWD/Logs/check.log"
```

テストは初回のバッチ起動時に UserSettings/Search.index が存在しなければ初期化します。既存の設定は保持します。完了すると Logs/check.log に `Battle checks passed` が残ります。広場のフォーカス表示、キャラ画像からのステータス表示、装備変更後の数値、住民の動き、買い物、会話、宿泊・野宿、旧セーブ移行、レベルアップ・敗北・宿泊・野宿後のセーブデータ復元、登録された各街への切り替え、武器5種の戦闘、強打の発動可否、MP不足、とどめのダメージ、敵の頭上の報酬を検証します。`-screenshots` の指定時は Logs/ 以下に各画面比率の確認画像を出力します。バッチ実行中はプレイヤーの保存データを読み書きしません。

街の詳細・移動の再生テストは `-checkMarkets` を追加して実行します。8街を巡り、街の説明とスクロール、武具店からの復帰、住民17人の会話と4画面サイズでの立ち絵、武器種と限定品の絞り込みを確認します。全24タブで品数と価格順を照合し、延べ182品を選んで商品詳細を確認します。ガルドベルで購入した炉番の槌をミオルカで装備して、ハーレナから出撃するまでを検証します。販売・装備と戦闘結果をSQLと照合する手順は[プレイヤーデータ](docs/player-data.md)にあります。

時間帯の再生テストは `-checkTime` を追加します。24時間の区切り、32景の切り替え、住民17人と各店の挨拶、店や会話を開いたまま時間が変わる場合を確認します。

草原の再生テストは上記に `-checkField` を追加して実行します。通常10種の遭遇と報酬、同じ相手への連続遭遇、敗北、逃走、4画面サイズでのHP・MPとレベルアップ表示、実際の乱数による20戦、地上と空中への武器5種の攻撃、各街からの出撃と帰還を検証します。手順と結果は[草原の記録](docs/grassland.md)にまとめています。

ジョブ・特殊戦・武器モーションも個別に検証できます。録画先は `Logs/` 以下です。

| 再生テスト | 録画 | 内容 | 保存先 |
| --- | --- | --- | --- |
| `-checkAuto` | `-captureAuto` | 自動行動、草原と坑道の報酬、同じ敵への連戦、等速・倍速・速度変更中も3秒待機（30・60・120fps）、希少戦後の連戦、特殊エリアでの一時停止とゴング、「戦闘を続ける」での再開、手動への切り替え | `auto-replay/` |
| `-checkTutorial` | `-captureTutorial` | 三国の国王と案内役、50 Gでの初期装備購入、若葉竜からの逃走、草原10勝、武器種比較、隣の街の限定品、強打、レア遭遇、防具、酒場、討伐と坑道解放、スキップと再開 | `tutorial-replay/` |
| `-checkHunts` | `-capturePreparation` | 400条件での討伐準備、武器と防具の購入・装備、回復と再戦、複数依頼、報酬の重複防止。録画は初期武器から討伐まで | `preparation-replay/` |
| `-checkMine` | `-captureMine` | レベル別の勝率、通常10種の戦闘、特殊2種、ジョブPT +2、装備・宿泊・帰還、SQL照合用の出力 | `mine-replay/` |
| `-checkSanctuary` | — | 8街からの出撃、依頼の順序、獅子の討伐、解放案内、装備別勝率、神殿10連戦、ジョブPT +3、SQL照合用の出力。`-withEncounterFixtures` で霊気の丹2個の受け取りも確認 | — |
| `-checkResume` | — | 旧セーブの読み込み、広場の描画と操作、ホームへの往復 | — |
| `-checkPlayers` | `-capturePlayers` | 9人それぞれの初戦、5武器で地上と空中の敵に攻撃、変更の保存と草原での再開確認 | `players-replay/` |
| `-checkWorld` | `-captureWorld` | 登録、9種の顔、属性の補正、三国の国庫、8街の経路、再開と引き継ぎ | `world-replay/` |
| `-checkMastery` | — | 5段階の習得、サブの変更、EXP、4,620戦をSQLと照合するための出力。`-withEncounterFixtures` で購入・変更・再転職のDB応答も検証 | — |
| `-checkJobs` | `-captureJobs` | 1勝目、10 PTと100 PTの判定、100勝目、110勝目、習得と再出撃、習得状態別のSQL照合用データ | `jobs-replay/` |
| `-checkDrill` | — | 鍛錬の入口と上限の更新、装備補正、街の属性が有利・不利なときの表示 | — |
| `-checkCareer` | `-captureCareer` | 坑道から転職へ、ジョブLv.1でのキャラLv.50到達、割合抽選と再転職 | `career-replay/` |
| `-checkTechniques` | `-captureTechniques` | 4職の技とアビリティ、最大MPに対する使用回数、戦闘のSQL照合用データ | `techniques-replay/` |
| `-checkSales` | `-captureSales` | 購入、売却の確認とキャンセル、装備中の売却拒否と変更後の売却。テストでは全119品を所持した状態も確認 | `sales-replay/` |
| `-checkRare` | `-captureRare` | 特殊2種の演出と報酬、即時逃走 | `rare-replay/` |
| `-checkWeapons` | `-captureWeapons` | 槌と杖の購入・装備・通常攻撃・強打 | `weapons-replay/` |

録画には用途に応じてオプションを1つ追加します。時間帯の変化は `-captureTime`、街の巡回は `-captureMarkets`、ハーレナは `-captureTown`、草原は `-captureField`、固定相手との検証戦は `-captureReplay` を追加します。それぞれ Logs/daylight-replay/、Logs/markets-replay/、Logs/town-replay/、Logs/field-replay/、Logs/replay/ に30 fpsの連番 JPEG とステレオの battle.wav を出力します。ログの Recorded 行で今回のフレーム数を確認してください。街の録画中はフォーカスと画面サイズの検査を省くため、通常の検証は録画オプションを外して行います。

## キャラと装備を変更する

Battle シーンで BattleScreen の Hero Character / Rival Character にキャラ定義を指定する。空欄の初期値は Azure / Crimson。Use Character Weapons を外すと Hero Weapon / Rival Weapon で戦闘中に武器の見た目とモーションをプレビューできる。プレイヤーの戦闘能力は出撃時の装備で固定し、実際の装備変更は街で行う。Sword、Knife、Hammer、Spear、Staff はそれぞれ剣、ナイフ、槌、槍、杖。剣は斬撃、ナイフは短い踏み込み、槌は跳躍からの振り下ろし、槍は長い突き、杖は踏み込んで杖先を当てる。見習い戦士の強打も全武器で物理攻撃を行う。既存の13ポーズを組み替え、移動と攻撃演出を変えている。「攻撃」の命中・会心の補正と強打の倍率は武器種ごとに変わる。

新規作成時や街で選んだアイコンIDで、顔、カットイン、[戦闘中の全身](docs/players.md)が決まります。0はシーンの Hero Character、1〜8は出撃時に `Resources/Heroes/Face{ID}.asset` を読み込みます。既存のセーブにも反映されます。

### 新しいキャラを追加する

1. Assets/Farland/Presentation/Resources/Azure.asset を複製し、新しい名前を付ける。直接参照する新キャラは Resources 外にも置ける。
2. Actions、Idle、Portrait に画像を指定する。顔が単独なら Portrait UV は (0, 0, 1, 1)。既存と同じ配置ならフレーム座標を再利用できる。画像の縮小インポートを避ける。
3. 新規素材は手に武器を持たせず、Baked Sword を外す。柄・鍔・刃は武器種に合わせて描画する。既存の剣入り画像ではオンにする。剣以外では元の刀身をマスクするため、重なり部分で体や服も一部消える場合がある。
4. Frames の順序は Guard、Low、Raise、Dash、Thrust、Slash、Hurt、Evade、Fallen、Ready0〜3。最後の4枚だけ Idle を使う。左上原点のピクセル単位で Pivot は足元、Guard は鍔、Tip は標準の剣先。Rows は上から順に (高さ位置, 左端, 右端)。矩形は上下の2行で指定する。槍・杖の下向きの突きは、Thrust の Grip Offset に鍔から手の中心までの距離を刀身長に対する比率で指定する。
5. Inspector の Preview Pose と Preview Weapon で確認し、Default Weapon を設定する。プレビュー選択は保存されない。
6. 新規登録で選べるキャラを増やす場合は[アイコンと全身の対応](docs/players.md#キャラを追加するとき)も設定する。

BattleCheck.Run に `-checkWeaponPoses` を追加すると Logs/weapon1.png から weapon4.png に装備の確認画像を保存する。
