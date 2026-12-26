# 冒険の始め方とワールドマップ

[操作動画 約55秒](world.mp4) ・ [8街の紹介](towns.md) ・ [装備図鑑](catalog.md) ・ [画像と生成プロンプト](world-art.md)

## 最初の登録

[Battle.unity](../Assets/Farland/Battle.unity) を再生して「新しく始める」を選びます。名前を入力し、9人の中から顔を選びます。金色のチェックが現在の選択です。「次へ」で所属国と本人の属性をそれぞれ選び、「冒険を始める」で選んだ国の剣士として任命状と支度金50 Gを受け取ります。ハーレナから[剣士の手引き](tutorial.md)に沿って出撃することも、その場で案内をスキップすることもできます。

[<img src="world/home.png" alt="ホーム" width="180">](world/home.png) [<img src="world/portraits.png" alt="名前と9種類の顔" width="180">](world/portraits.png) [<img src="world/allegiance.png" alt="所属国と属性" width="180">](world/allegiance.png) [<img src="world/plaza.png" alt="ハーレナの広場" width="180">](world/plaza.png)

- 名前は日本語・英数字で1〜8文字です。文字の間には中黒、半角スペース、ハイフンも使えます。
- どの国でも、本人の属性を火・水・風・光・闇から選べます。所属国と街の支配国、街の属性はそれぞれ独立しています。
- 広場で自分の顔をタップすると、ステータス画面で名前・所属国・属性を確認できます。「アイコン変更」で別の顔を選び「変更する」を押すと保存します。キャンセルすれば元の顔のままです。
- 選んだ顔はホームの再開欄、街、能力や装備の画面、戦闘のステータス欄と[強打のカットイン](world/cutin.png)で使います。[戦闘で動く全身の姿](players.md)も同じ選択に合わせます。攻撃の動きは装備した武器種で変わります。

[<img src="world/status.png" alt="ステータス" width="180">](world/status.png) [<img src="world/icons.png" alt="アイコン変更" width="180">](world/icons.png) [<img src="world/change.png" alt="変更後" width="180">](world/change.png) [<img src="world/battle.png" alt="変更した顔で出撃" width="180">](world/battle.png)

## 本人と装備の属性

同じ属性なら武器の威力と防具の防御を各1.2倍、アクセサリの効果を1.5倍にします。無属性の装備には付きません。各品ごとに最も近い整数に丸め、ちょうど中間なら偶数にします。補正は装備品に一度だけ適用し、本人の基礎能力や重量は変えません。

例えば闇属性のフィオナが「夜番の小刀」を選ぶと、一覧では基礎威力4、詳細では補正後の威力5を確認できます。Lv.1の見習い戦士なら装備時の攻撃は14＋5で19です。攻撃と防御の属性は従来どおり装備から決まります。

[<img src="world/bonus.png" alt="購入前の属性補正" width="180">](world/bonus.png) [<img src="world/purchase.png" alt="支払先の表示" width="180">](world/purchase.png) [<img src="world/inn.png" alt="宿泊後" width="180">](world/inn.png) [<img src="world/treasuries.png" alt="国庫の残高" width="180">](world/treasuries.png)

## 街の属性による補正

出撃元の街の属性と本人の属性で、装備を含めた攻撃と防御が変わります。前作と同じ規則で、支配国や装備の属性は関係しません。

| 本人と街 | 攻撃と防御 |
| --- | ---: |
| 同じ属性 | +5% |
| 街の属性が本人の属性に強い | −10% |
| それ以外 | 変化なし |

火は風に、風は水に、水は火に強く、光と闇は互いに強い関係です。例えば風属性の人が火の街ガルドベルから出撃すると−10%です。小数は最も近い整数に丸め、ちょうど中間なら偶数にします。知力・信仰と敵の能力は変わりません。街の属性補正は戦闘時に適用します。[ステータスや武具店・持ち物の比較](equipment.md#ステータスと装備補正)では、どの街でも同じ装備と能力で同じ数値を確認できます。

## 領地と国庫

装備の購入代金と宿代は、実際に支払った額がその街の支配国の国庫に入ります。野宿・移動・売却で国庫は変わりません。街の詳細で支配国とその国の残高、ワールドマップで三国の残高を確認できます。

[動画](world.mp4)の買い物の場面は、残高300 Gのセーブを使った移動と納税の例です。グレンザのフィオナがハーレナで80 Gの小刀を買い、セフィルに80 Gが入ります。次にガルドベルで5 Gの宿代と180 Gの大槌代を支払い、グレンザの残高が185 Gになります。所持金は300 Gから35 Gになります。

## 街道をたどる

広場右上の「ワールドマップ」で街を選ぶと、支配国・属性・得意な武器・限定品が表示されます。現在地から金色の街道でつながる街だけ、右下の移動ボタンで進めます。8街を結ぶ街道は12本で、どれも双方向です。移動は無料です。

[<img src="world/map.png" alt="現在地と街道" width="180">](world/map.png) [<img src="world/route.png" alt="ルセナへの経由地" width="180">](world/route.png) [<img src="world/adjacent.png" alt="ガルドベルへ移動" width="180">](world/adjacent.png) [横画面で見る](world/map-wide.png)

ハーレナからルセナに行く例では、ミオルカを選んで「ミオルカへ移動」を押します。到着したら地図を開き直し、ルセナを選んで移動します。ソルヴァンを経由する道もあります。

| 街 | 支配国 | 街の属性 | 1回で移動できる街 |
| --- | --- | --- | --- |
| [ハーレナ](towns/Haarlen-guide.png) | 風の国 セフィル | 光 | ガルドベル・ミオルカ・リーヴェル・ソルヴァン・ネムリス |
| [ガルドベル](towns/Galdobel-guide.png) | 火の国 グレンザ | 火 | ハーレナ・リーヴェル・サフラ |
| [ミオルカ](towns/Miolca-guide.png) | 水の国 リュネリア | 水 | ハーレナ・ルセナ・ネムリス |
| [リーヴェル](towns/Rievel-guide.png) | 風の国 セフィル | 風 | ハーレナ・ソルヴァン・ガルドベル |
| [ネムリス](towns/Nemris-guide.png) | 水の国 リュネリア | 闇 | サフラ・ミオルカ・ハーレナ |
| [ルセナ](towns/Lusena-guide.png) | 水の国 リュネリア | 水 | ミオルカ・ソルヴァン |
| [ソルヴァン](towns/Solvane-guide.png) | 風の国 セフィル | 光 | ハーレナ・ルセナ・リーヴェル |
| [サフラ](towns/Safra-guide.png) | 火の国 グレンザ | 火 | ガルドベル・ネムリス |

## 再開と引き継ぎ

広場上部の「ホーム」でタイトルに戻ります。セーブがあれば顔、名前、レベルと現在の街が「ゲームを再開」に表示され、そこから冒険を続けられます。旧セーブの初回再開時には登録画面が開き、所持金、持ち物、成長、HP・MP、現在の街を引き継いでプロフィールを追加します。再開やプロフィールの追加で支度金が重ねて加算されることはありません。手引きの導入前に登録したセーブでは、街の案内や任命状を出さず、初めての[危険な若葉竜や星冠の霊鹿との遭遇](tutorial.md#草原の特別な出会い)だけを案内します。すべてスキップした記録ではこれらの案内も出ません。

[<img src="world/resume.png" alt="再開" width="180">](world/resume.png) [<img src="world/migration.png" alt="旧セーブへのプロフィール追加" width="180">](world/migration.png) [<img src="world/overwrite.png" alt="上書き確認" width="180">](world/overwrite.png) [横画面のアイコン選択](world/portraits-wide.png)

保存枠は端末の1件です。記録がある状態で「新しく始める」を選んだときは、最後に「上書きして始める」を押すまで記録は残ります。確定するとキャラは初期状態に戻り、三国の国庫は引き継ぎます。初期設定はハーレナ、見習い戦士Lv.1、50 G、ショートソードです。

## 実装と再生テスト

- [HomeScreen.cs](../Assets/Farland/Presentation/HomeScreen.cs) が登録と再開、[PlayerPortrait.cs](../Assets/Farland/Presentation/PlayerPortrait.cs) が顔の選択を担当します。0はシーンの主人公、1〜8は2枚の顔画像の各4枠と、同じ番号の戦闘用キャラ定義に対応します。
- [MarketCatalog.asset](../Assets/Farland/Presentation/Resources/MarketCatalog.asset) で街の所属・位置・絵柄と街道を編集します。[TownTravel.cs](../Assets/Farland/Presentation/TownTravel.cs) が地図を表示し、[BattleScreen.cs](../Assets/Farland/Presentation/BattleScreen.cs) でも移動前に隣接関係を確認します。
- Unityの試作では [TownInventory.cs](../Assets/Farland/Presentation/TownInventory.cs) が支出と国庫を同じ保存データに記録します。プレイヤー間の共有や本番のSupabase接続はありません。[ローカルのSQL検証](player-data.md) では複数人の国庫を共通化し、支払先と金額をDB内で確定します。
- [再生テスト](../README.md#再生テスト) の `-checkWorld` では登録・変更・再開・引き継ぎ・全経路・支払いを確認し、`Logs/world-cases.tsv` と `Logs/element-cases.tsv` を出力します。録画は `-captureWorld`、検証本体は [WorldCheck.cs](../Assets/Farland/Editor/WorldCheck.cs) です。
