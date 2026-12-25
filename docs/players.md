# アイコンと戦闘時の姿

[9人の戦闘動画（約56秒）](players.mp4) ・ [新規作成と街での変更](world.md) ・ [チュートリアルで初戦から坑道まで進む動画](tutorial.mp4)

[新規作成](world/portraits.png)で選んだキャラが、戦闘中の顔、[強打のカットイン](world/cutin.png)、全身の動きに反映されます。以前のセーブも「再開」でそのまま遊べます。街で自分の顔をタップして「アイコン変更」→「変更する」を選ぶと、次の出撃から姿が変わります。名前、所属国、属性、能力値、装備はそのままです。

## 全身のバランス

[同じ構えで9人を比較](players/lineup.png) ・ [調整前](players/before.png)

[![同じ縮尺で立つ9人](players/lineup.png)](players/lineup.png)

追加した8人は足元を固定して脚を伸ばし、体幅を少し細くしています。顔の縦横比は保ち、武器の柄を握る位置は手に追従させます。最初の蒼の剣士と、ホームや街で使う顔画像はそのままです。

## 9人の初戦

選択画面と同じ並びです。9人をそれぞれ作成して案内をスキップし、Lv.1の初期装備でそよ風の草原に出撃しました。見比べやすいように検証時だけ相手をスライムに揃えています。

[<img src="players/face0.png" alt="0　蒼の剣士" width="203">](players/face0.png) [<img src="players/face1.png" alt="1　紺碧の騎士" width="203">](players/face1.png) [<img src="players/face2.png" alt="2　紅髪の剣士" width="203">](players/face2.png)

[<img src="players/face3.png" alt="3　森の狩人" width="203">](players/face3.png) [<img src="players/face4.png" alt="4　紫苑の星詠み" width="203">](players/face4.png) [<img src="players/face5.png" alt="5　白銀の将" width="203">](players/face5.png)

[<img src="players/face6.png" alt="6　翡翠の術士" width="203">](players/face6.png) [<img src="players/face7.png" alt="7　銀髪の傭兵" width="203">](players/face7.png) [<img src="players/face8.png" alt="8　金糸の騎士" width="203">](players/face8.png)

## 武器ごとの動き

同じ赤髪の剣士で、地上のスライムと飛んでいるコウモリへの「攻撃」を比べられます。武器を替えてもキャラは変わりません。槍と杖は低い敵を狙うとき、握った手を中心に穂先や杖先を下げます。

| 武器 | スライム | コウモリ |
| --- | --- | --- |
| 剣 | [<img src="players/Sword-Slime.png" alt="剣でスライムに攻撃" width="203">](players/Sword-Slime.png) | [<img src="players/Sword-Bat.png" alt="剣でコウモリに攻撃" width="203">](players/Sword-Bat.png) |
| ナイフ | [<img src="players/Knife-Slime.png" alt="ナイフでスライムに攻撃" width="203">](players/Knife-Slime.png) | [<img src="players/Knife-Bat.png" alt="ナイフでコウモリに攻撃" width="203">](players/Knife-Bat.png) |
| 槌 | [<img src="players/Hammer-Slime.png" alt="槌でスライムに攻撃" width="203">](players/Hammer-Slime.png) | [<img src="players/Hammer-Bat.png" alt="槌でコウモリに攻撃" width="203">](players/Hammer-Bat.png) |
| 槍 | [<img src="players/Spear-Slime.png" alt="槍でスライムに攻撃" width="203">](players/Spear-Slime.png) | [<img src="players/Spear-Bat.png" alt="槍でコウモリに攻撃" width="203">](players/Spear-Bat.png) |
| 杖 | [<img src="players/Staff-Slime.png" alt="杖でスライムに攻撃" width="203">](players/Staff-Slime.png) | [<img src="players/Staff-Bat.png" alt="杖でコウモリに攻撃" width="203">](players/Staff-Bat.png) |

[白ひげの騎士がスライムの反撃を受けたところ](players/counter.png) ・ [街で姿を変更してから再開し、杖を持って草原に出た例](players/resume.png) ・ [黒角獣の討伐](hunts/fight.png) ・ [坑道での戦闘](hunts/first.png)

## キャラを追加するとき

[PlayerPortrait.cs](../Assets/Farland/Presentation/PlayerPortrait.cs) はセーブの `iconId` で顔と全身を対応させます。0はシーンの Hero Character です。1〜4は [FacesDawn](../Assets/Farland/Presentation/Resources/Art/FacesDawn.png)、5〜8は [FacesDusk](../Assets/Farland/Presentation/Resources/Art/FacesDusk.png) の左上、右上、左下、右下の順です。全身は出撃時に選択中の定義を読み込みます。下の呼び名は絵の区別用で、職業や名前を指定するものではありません。

| ID | 外見 | キャラ定義 | 動作原画 |
| ---: | --- | --- | --- |
| 0 | 蒼の剣士 | [Azure](../Assets/Farland/Presentation/Resources/Azure.asset) | [Azure](../Assets/Farland/Presentation/Resources/Art/Azure.png) |
| 1 | 紺碧の騎士 | [Face1](../Assets/Farland/Presentation/Resources/Heroes/Face1.asset) | [Cobalt](../Assets/Farland/Presentation/Resources/Art/Heroes/Cobalt.png) |
| 2 | 紅髪の剣士 | [Face2](../Assets/Farland/Presentation/Resources/Heroes/Face2.asset) | [Rowan](../Assets/Farland/Presentation/Resources/Art/Heroes/Rowan.png) |
| 3 | 森の狩人 | [Face3](../Assets/Farland/Presentation/Resources/Heroes/Face3.asset) | [Sylvan](../Assets/Farland/Presentation/Resources/Art/Heroes/Sylvan.png) |
| 4 | 紫苑の星詠み | [Face4](../Assets/Farland/Presentation/Resources/Heroes/Face4.asset) | [Vesper](../Assets/Farland/Presentation/Resources/Art/Heroes/Vesper.png) |
| 5 | 白銀の将 | [Face5](../Assets/Farland/Presentation/Resources/Heroes/Face5.asset) | [Fjord](../Assets/Farland/Presentation/Resources/Art/Heroes/Fjord.png) |
| 6 | 翡翠の術士 | [Face6](../Assets/Farland/Presentation/Resources/Heroes/Face6.asset) | [Maris](../Assets/Farland/Presentation/Resources/Art/Heroes/Maris.png) |
| 7 | 銀髪の傭兵 | [Face7](../Assets/Farland/Presentation/Resources/Heroes/Face7.asset) | [Cinder](../Assets/Farland/Presentation/Resources/Art/Heroes/Cinder.png) |
| 8 | 金糸の騎士 | [Face8](../Assets/Farland/Presentation/Resources/Heroes/Face8.asset) | [Dawn](../Assets/Farland/Presentation/Resources/Art/Heroes/Dawn.png) |

1. 既存の番号と配置を保ち、4人分の顔を並べた画像を `Sheets` の末尾に追加します。人数を増やすときは[選択画面](../Assets/Farland/Presentation/Resources/PortraitPicker.uss)の行数やスクロール、[検証用のDB](../supabase/migrations/20261225000000_initial_schema.sql)のID範囲も更新してください。
2. `Resources/Heroes/Face{ID}.asset` に[13ポーズの定義](../README.md#新しいキャラを追加する)を置き、顔画像と切り出し範囲を登録します。新しい8人は武器を含めずに描き、9つの動作を個別の画像に、待機4コマを2人ずつ [1・2](../Assets/Farland/Presentation/Resources/Art/Heroes/Ready12.png)、[3・4](../Assets/Farland/Presentation/Resources/Art/Heroes/Ready34.png)、[5・6](../Assets/Farland/Presentation/Resources/Art/Heroes/Ready56.png)、[7・8](../Assets/Farland/Presentation/Resources/Art/Heroes/Ready78.png) の上下段に収録しています。 [CharacterDefinition](../Assets/Farland/Presentation/Combat/CharacterDefinition.cs) の `proportions` は体幅と脚の長さ、各ポーズの `landmarks` は腰と首の位置です。補正が不要なら倍率は両方1を使います。
3. [Unityの再生テスト](../README.md#再生テスト)の `-checkPlayers` で、新規登録からの初戦と敵の反撃、街での変更、9人×5武器×地上・空中の90通りの攻撃、再開後の草原への出撃を確認します。[PlayerCheck.cs](../Assets/Farland/Editor/PlayerCheck.cs) は戦闘中の全身に描画された画像、待機絵の段、攻撃と被弾のポーズ、武器種を調べます。`-capturePlayers` は検証用セーブの所持金と経験値を増やし、購入した5武器を順に装備して1人1戦ずつ撮影します。通常のセーブには書き込みません。
