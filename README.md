# WorkoutApp（筋ログ）

[![CI](https://github.com/NaruYoshi/WorkoutApp/actions/workflows/ci.yaml/badge.svg)](https://github.com/NaruYoshi/WorkoutApp/actions/workflows/ci.yaml)

筋トレの記録をカレンダーで管理する Web アプリです。
自分がジムで使うためのアプリとして、ASP.NET Core の Web API と Blazor WebAssembly（PWA）の画面で開発しています。

- カレンダーの日付に、その日に鍛えた部位がマーク（色＋文字）で表示される
- 種目を登録しておけば、タップ1回でその日の記録が追加される（セット数・重量・回数は前回の記録を引き継ぎ、初めての種目なら種目の初期値）
- 記録ごとにセット数・回数・重量・メモを編集できる
- メールアドレスとパスワードでログインし、自分の記録だけを見られる（ASP.NET Core Identity）

> 現在は自分の PC 上で動かす段階です。Azure へのデプロイを今後追加する予定です。

## 構成

```text
WorkoutApp.Web（Blazor WebAssembly / PWA）  … ブラウザで動く画面（スマホ縦画面向け）
   ↓ HTTP（JSON）
WorkoutApp.Api（ASP.NET Core Web API）       … 業務ルールと DB の読み書き
   ↓ EF Core
SQLite（workout.db）

WorkoutApp.Shared（クラスライブラリ）       … 画面と API が共通で使う enum・DTO・入力チェック・表示ルール
WorkoutApp.Tests（xUnit）                    … サービス・API・表示ルールのテスト
tools/ImportFromCsv                          … 他の筋トレ記録アプリの CSV を取り込む移行ツール（一度きりの実行用）
```

画面と API は別々のアプリで、HTTP と JSON だけでつながっています。
DTO と入力チェックは WorkoutApp.Shared にまとめ、画面と API で同じルールが動くようにしています。

## 主な機能

### 画面

| 画面 | URL | 内容 |
|---|---|---|
| ① カレンダー | `/`、`/?date=2026-12-28` | 月のトレーニング日数、日ごとの部位マーク、選んだ日の記録一覧。「今日」で今月に戻る。記録を左にスワイプすると削除 |
| ② 種目選択 | `/records/new?date=…&category=…` | 区分（マシン／フリー／自重）のタブ。種目をタップすると記録を追加 |
| ③ 種目登録・編集 | `/exercises/new`、`/exercises/{id}/edit` | 区分・名前・部位・セット数・セットごとの回数と重量・URL・メモ。部位とセット数は、項目名の右をタップして開くホイールで選ぶ |
| ④ 記録詳細 | `/records/{id}` | セット数とセットごとの回数・重量、メモ、URL を編集。「戻る」は保存せずに戻る |
| ⑤ 設定 | `/settings` | ログイン中のメールアドレス、ログアウト、使い方、バージョン |
| ⑦ ログイン | `/login?returnUrl=…` | メールアドレスとパスワードでログイン。ログイン後は元の画面に戻る |
| ⑧ 新規登録 | `/register` | メールアドレス・パスワード（8文字以上、英字と数字を含む）・確認用パスワード |

ログインしていないときは、どの画面を開いてもログイン画面に移ります。

部位マークは、体の場所で色の系統を分け、四角の中に部位の文字（胸・肩・背・二・三・脚・腹）を入れています。
色の見え方が違う人にも、文字で部位が伝わるようにするためです。

### API

| 機能 | メソッド | URL |
|---|---|---|
| 種目の一覧（区分で絞り込み） | GET | `/api/exercises?category=Free` |
| 種目の取得 | GET | `/api/exercises/{id}` |
| 種目の登録 | POST | `/api/exercises` |
| 種目の更新 | PUT | `/api/exercises/{id}` |
| 種目の削除（論理削除） | DELETE | `/api/exercises/{id}` |
| その日の記録一覧 | GET | `/api/records?date=2026-12-28` |
| 記録の取得（セット付き） | GET | `/api/records/{id}` |
| 種目から記録を追加 | POST | `/api/records` |
| 記録とセットをまとめて更新 | PUT | `/api/records/{id}` |
| 記録の削除 | DELETE | `/api/records/{id}` |
| 月のトレーニング日数と日ごとの部位 | GET | `/api/calendar?year=2026&month=12` |

リクエストの例は [WorkoutApp.Api.http](WorkoutApp.Api/WorkoutApp.Api.http) にまとめています。

## 使用技術

- C# / .NET 10
- ASP.NET Core Web API（コントローラー方式、ProblemDetails）
- Blazor WebAssembly（PWA）
- Entity Framework Core 10 / SQLite
- xUnit / WebApplicationFactory
- GitHub Actions（CI・デプロイ）
- Azure App Service / Azure Static Web Apps

## 設計で意識したこと

### 役割ごとにクラスを分け、DI でつなぐ

```text
Controllers（HTTPの受け付けとステータスコードの返却）
   ↓
Services（業務ルール：記録追加時のセット作成、論理削除、カレンダーの集計）
   ↓
Data（EF Core の DbContext）
```

コントローラーはインターフェース（`IExerciseService` など）だけに依存し、業務ルールはサービスに集めています。

### 記録は種目をたどる（種目名・部位をコピーしない）

記録（WorkoutRecord）は `ExerciseId` だけを持ち、種目名・区分・部位は種目（Exercise）の値を使います。
「同じ種目なのに記録ごとに部位が違う」状態ができず、種目名の打ち間違いを直すと過去の記録の表示も直ります。

### 種目は論理削除、削除済みの除外は Where で明示

種目は過去の記録からたどられるため、削除しても行は残し、`IsDeleted` の印だけを付けます。
EF Core の `HasQueryFilter` を使うと、記録から種目をたどるときにも削除済みの種目が隠れ、過去の記録まで消えて見えるため使っていません。
種目の一覧では `Where(e => !e.IsDeleted)` で除き、記録の一覧・カレンダーでは除かないよう、場所ごとに選んでいます。

### セットは別テーブル、更新はまとめて送る

セット数は 1〜10 で変わるため、記録のセット（WorkoutRecordSet）も種目の初期値のセット（ExerciseDefaultSet）も別テーブルにしています。
記録を追加するときは、その種目で最後に登録した記録のセットを引き継ぎ、初めての種目なら種目の初期値を使います。
記録詳細の画面では編集用のコピーを持ち、「保存」のときだけ全セットを PUT で送ります。
API は `SetNumber` で突き合わせて更新・追加・削除を行い、1 回の `SaveChangesAsync`（1 トランザクション）で保存します。
これで「保存せずに戻ると変更が消える」動きが、何もしないだけで実現できます。

### 入力チェックを画面と API で共通にする

DTO（`SaveExerciseRequest` など）に属性（`[Required]`、`[Range]` など）と `IValidatableObject` を付け、WorkoutApp.Shared に置いています。
画面のフォームも API も同じ DTO を使うため、同じルールでチェックされます。
画面のチェックは使いやすさのため、API のチェックはデータを守るためです。

### enum と日付の扱い

- 区分・部位の enum は、DB にも JSON にも数字ではなく文字列（`"Chest"` など）で保存する
  （DB や JSON を見て意味がわかり、enum の順番を変えてもデータが壊れない）
- 日付は `DateOnly`。「今日」は画面（ブラウザの現地時刻）で決め、API では「今日」を使わない
  （Azure のサーバーは UTC のため、サーバーで今日を決めると日付がずれる）

### 表示ルールを画面の外に出してテストする

「1日の枠にマークは 4 つまで、5 つ以上は 3 つと『+残りの数』」のような表示ルールは、WorkoutApp.Shared の `CalendarDisplay` に置き、xUnit でテストしています。

### ログインとユーザーごとのデータ分離

ログインは ASP.NET Core Identity の `MapIdentityApi` を使い、画面は API が発行したトークンを付けて呼び出します。
アクセストークンは 1 時間、更新用トークンは 14 日で切れ、画面はアクセストークンが切れると更新用トークンで自動的に取り直します（使い続ければログインし直しは不要）。

種目（Exercise）に持ち主の `UserId` を持たせ、記録・セットは種目をたどって持ち主を決めます。
サービスのメソッドは最初の引数でユーザー ID を受け取り、ほかのユーザーのデータは「ないもの」（404）として扱います。
パスワードのルールとエラーメッセージは WorkoutApp.Shared の `AccountRules` にまとめ、画面の入力チェックと Identity の設定で共通にしています。

### エラー時の表示とログを分ける

画面には利用者向けの短いメッセージだけを表示し、詳しい内容はログ（ブラウザの開発者ツール）に出力しています。
API の想定外のエラーは、詳細を返さずに 500 と ProblemDetails を返します。

## テスト

```powershell
dotnet test
```

| 種類 | 内容 |
|---|---|
| サービスのテスト | メモリ上の SQLite を使い、記録追加時のセット作成・セットの増減・論理削除・カレンダーの集計などを確認 |
| API のテスト | `WebApplicationFactory` でアプリを起動し、HTTP リクエストを送ってステータスコード・入力チェック・ログイン・ユーザーごとの分離を確認 |
| 表示ルール・DTO のテスト | 部位マークの表示ルール、月の日付の並び、DTO の入力チェック |

どのテストもメモリ上の DB を使うため、開発用の DB ファイルには影響しません。
`main` ブランチへの push とプルリクエストのたびに、GitHub Actions でビルドとテストを自動実行しています。
`main` への push（マージ）でテストが通ると、API は Azure App Service、画面は Azure Static Web Apps へ自動でデプロイされます。

## 動かし方

### 必要なもの

- .NET 10 SDK
- EF Core のコマンドツール

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
```

### 起動

API と画面を、それぞれ別のターミナルで起動します。

```powershell
# ターミナル1：API（http://localhost:5296）
cd WorkoutApp.Api
dotnet ef database update
dotnet run
```

```powershell
# ターミナル2：画面（http://localhost:5187）
cd WorkoutApp.Web
dotnet run
```

ブラウザで `http://localhost:5187` を開くと、ログイン画面が表示されます。
「新規登録」でアカウントを作ると、カレンダーが表示されます。
まず「記録」→「追加」で種目を登録し、種目をタップすると記録が追加されます。

API の URL は `WorkoutApp.Web/wwwroot/appsettings.json` の `ApiBaseUrl`、画面からの呼び出しを許可するオリジンは `WorkoutApp.Api/appsettings.json` の `Cors:AllowedOrigins` で設定します。

### 他アプリの記録を取り込む（CSV）

他の筋トレ記録アプリから書き出した CSV（トレーニング記録・メニュー記録）を、登録済みユーザーの記録として取り込めます。
取り込む前に API を止め、DB のバックアップを取ってください。

```powershell
cd tools/ImportFromCsv
# まず --dry-run で件数と注意点だけ確認（書き込みはしない）
dotnet run ImportFromCsv.cs -- ..\..\WorkoutApp.Api\workout.db トレーニング記録.csv メニュー記録.csv あなたのメールアドレス --dry-run
# 問題なければ --dry-run を外して実行
```

- 区分「有酸素」と、記録が 0 件のメニューは取り込みません
- 部位「腕」は種目名で二頭・三頭に振り分け、重量 0 は「重量なし」として登録します
- 同じ内容の記録がすでにあれば飛ばすため、2 回実行しても二重にはなりません
- CSV は個人の記録なので、リポジトリには入れません（`.gitignore` で除外）

## 今後の予定

- [x] GitHub Actions による自動テスト（CI）
- [x] Blazor による画面
- [x] カレンダー表示、種目の登録、記録の追加・編集・削除
- [x] ログイン機能とユーザーごとのデータ分離
- [ ] Azure へのデプロイ
- [ ] 前回の記録の表示、自己ベストやグラフの表示
