# WorkoutApp（筋ログ）

[![CI](https://github.com/NaruYoshi/WorkoutApp/actions/workflows/ci.yaml/badge.svg)](https://github.com/NaruYoshi/WorkoutApp/actions/workflows/ci.yaml)

筋トレの記録（種目・重量・回数・実施日）を管理する Web アプリです。
自分がジムで使うためのアプリとして、ASP.NET Core の Web API と Blazor WebAssembly の画面で開発しています。

> 現在は自分の PC 上で動かす段階です。画面からの編集・削除、ログイン機能、Azure へのデプロイを今後追加する予定です。

## 構成

```
WorkoutApp.Web（Blazor WebAssembly / PWA）  … ブラウザで動く画面
   ↓ HTTP（JSON）
WorkoutApp.Api（ASP.NET Core Web API）       … 記録の登録・取得・更新・削除
   ↓ EF Core
SQLite（workout.db）

WorkoutApp.Tests（xUnit）                    … サービスと API のテスト
```

画面と API は別々のアプリで、HTTP と JSON だけでつながっています。

## 主な機能

### 画面

| 画面 | URL | 内容 |
|---|---|---|
| 記録の一覧 | `/workoutsets` | 記録を実施日の新しい順に表で表示 |
| 記録の追加 | `/workoutsets/new` | 種目・重量・回数・実施日を入力して登録（入力チェックあり） |

### API

| 機能 | メソッド | URL |
|---|---|---|
| 記録の一覧取得 | GET | `/api/workoutsets` |
| 記録の取得 | GET | `/api/workoutsets/{id}` |
| 記録の登録 | POST | `/api/workoutsets` |
| 記録の更新 | PUT | `/api/workoutsets/{id}` |
| 記録の削除 | DELETE | `/api/workoutsets/{id}` |

リクエストの例は [WorkoutApp.Api.http](WorkoutApp.Api/WorkoutApp.Api.http) にまとめています。

## 使用技術

- C# / .NET 10
- ASP.NET Core Web API（コントローラー方式）
- Blazor WebAssembly（PWA）
- Entity Framework Core 10 / SQLite
- xUnit / WebApplicationFactory
- GitHub Actions（CI）

## 設計で意識したこと

### 役割ごとにクラスを分け、DI でつなぐ

```
WorkoutSetsController（HTTPの受け付けとステータスコードの返却）
   ↓
IWorkoutSetService（記録管理の機能を定義したインターフェース）
   ↑
DbWorkoutSetService（EF Core を使ったDBへの保存・検索）
```

コントローラーはインターフェースだけに依存しているため、保存先を変えるときも `Program.cs` の登録を1行変えるだけで済みます。
実際に、メモリ上のリストで管理していた実装から DB を使う実装へ、コントローラーを変更せずに切り替えました。

### 受け取る型と返す型を分ける（DTO）

登録・更新では、ID を含まない専用の型（`CreateWorkoutSetRequest` / `UpdateWorkoutSetRequest`）で受け取ります。
ID はサーバー側で採番するため、利用者が任意の ID を指定できないようにしています。

### 入力チェックを画面と API の両方で行う

- 画面では、入力欄ごとにエラーメッセージを表示し、不正な値は送信しない
- API でも DTO に属性（`[Required]`、`[Range]` など）をつけ、不正な値には 400 と項目ごとのエラーメッセージを返す

画面のチェックは使いやすさのため、API のチェックはデータを守るためです。画面を通さずに API を直接呼ばれても、不正なデータは保存されません。

### REST の決まりごとに沿ったレスポンス

- 登録時は 201 Created と、登録したデータの取得先 URL（Location ヘッダー）を返す
- 削除時は返すデータがないため 204 No Content を返す
- PUT は「記録を丸ごと置き換える」操作のため、実施日も必須にしている
  （省略時に今日の日付で上書きされてしまう問題に気づき、仕様を見直しました）

### 非同期処理

DB アクセスはすべて `async/await` で実装し、DB の応答を待つ間にスレッドがほかのリクエストを処理できるようにしています。

### 画面から API を呼ぶための CORS 設定

画面（`http://localhost:5187`）と API（`http://localhost:5296`）はポートが違うため、ブラウザからは別のオリジンとして扱われます。
API 側で画面のオリジンだけを許可する CORS ポリシーを設定しています。

### エラー時の表示とログを分ける

API に接続できないときなどは、画面には利用者向けの短いメッセージだけを表示し、詳しい内容はログ（ブラウザの開発者ツール）に出力しています。

## テスト

```powershell
dotnet test
```

| 種類 | 内容 |
|---|---|
| サービスのテスト | メモリ上の SQLite を使い、登録・取得・更新・削除の動作を確認 |
| API のテスト | `WebApplicationFactory` でアプリを起動し、HTTP リクエストを送ってステータスコードや入力チェックを確認 |

どちらのテストもメモリ上の DB を使うため、開発用の DB ファイルには影響しません。
`main` ブランチへの push とプルリクエストのたびに、GitHub Actions でビルドとテストを自動実行しています。

## 動かし方

### 必要なもの

- .NET 10 SDK
- EF Core のコマンドツール

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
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

ブラウザで `http://localhost:5187` を開き、メニューの「トレーニング記録」から使えます。
API だけを試す場合は、`WorkoutApp.Api.http` から各リクエストを送れます（VS Code の場合は拡張機能「REST Client」が必要です）。

## 今後の予定

- [x] GitHub Actions による自動テスト（CI）
- [x] Blazor による画面（一覧・登録）
- [ ] 画面からの編集・削除
- [ ] ログイン機能とユーザーごとのデータ分離
- [ ] Azure へのデプロイ
- [ ] 種目の選択、前回の記録の表示、自己ベストやグラフの表示
