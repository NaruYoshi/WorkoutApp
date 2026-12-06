# WorkoutApp

[![CI](https://github.com/NaruYoshi/WorkoutApp/actions/workflows/ci.yaml/badge.svg)](https://github.com/NaruYoshi/WorkoutApp/actions/workflows/ci.yaml)

筋トレの記録（種目・重量・回数・実施日）を管理する Web API です。
自分がジムで使うためのアプリとして、ASP.NET Core で開発しています。

> 現在は API のみ実装済みです。画面（Blazor）、ログイン機能、Azure へのデプロイを今後追加する予定です。

## 主な機能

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
- Entity Framework Core 10 / SQLite
- xUnit / WebApplicationFactory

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

### 入力チェック

DTO に属性（`[Required]`、`[Range]` など）をつけ、不正な値には 400 と項目ごとのエラーメッセージを返します。

### REST の決まりごとに沿ったレスポンス

- 登録時は 201 Created と、登録したデータの取得先 URL（Location ヘッダー）を返す
- 削除時は返すデータがないため 204 No Content を返す
- PUT は「記録を丸ごと置き換える」操作のため、実施日も必須にしている
  （省略時に今日の日付で上書きされてしまう問題に気づき、仕様を見直しました）

### 非同期処理

DB アクセスはすべて `async/await` で実装し、DB の応答を待つ間にスレッドがほかのリクエストを処理できるようにしています。

## テスト

```powershell
dotnet test
```

| 種類 | 内容 |
|---|---|
| サービスのテスト | メモリ上の SQLite を使い、登録・取得・更新・削除の動作を確認 |
| API のテスト | `WebApplicationFactory` でアプリを起動し、HTTP リクエストを送ってステータスコードや入力チェックを確認 |

どちらのテストもメモリ上の DB を使うため、開発用の DB ファイルには影響しません。

## 動かし方

### 必要なもの

- .NET 10 SDK
- EF Core のコマンドツール

```powershell
dotnet tool install --global dotnet-ef --version 10.0.15
```

### 起動

```powershell
cd WorkoutApp.Api
dotnet ef database update
dotnet run
```

起動後、`WorkoutApp.Api.http` から各 API を試せます（VS Code の場合は拡張機能「REST Client」が必要です）。

## 今後の予定

- [ ] GitHub Actions による自動テスト（CI）
- [ ] Blazor による画面（スマホのブラウザから使える PWA）
- [ ] ログイン機能とユーザーごとのデータ分離
- [ ] Azure へのデプロイ
- [ ] 種目の選択、前回の記録の表示、自己ベストやグラフの表示
