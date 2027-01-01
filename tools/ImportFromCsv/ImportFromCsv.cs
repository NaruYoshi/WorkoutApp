#:package Microsoft.Data.Sqlite@10.0.16
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;

// 使い方: dotnet run ImportFromCsv.cs -- <dbPath> <トレーニング記録.csv> <メニュー記録.csv> <email> [--dry-run]
if (args.Length < 4)
{
    Console.WriteLine("usage: <dbPath> <recordsCsv> <menuCsv> <email> [--dry-run]");
    return 1;
}
return CsvImporter.Run(args[0], args[1], args[2], args[3], args.Contains("--dry-run"));

/// <summary>
/// 他の筋トレ記録アプリから書き出したCSV（トレーニング記録・メニュー記録）を筋ログのDBへ取り込む
/// ※一度きりの移行用。API を止めてから実行する
/// </summary>
static class CsvImporter
{
    #region 定数

    /// <summary>
    /// 腕の種目のうち上腕三頭筋（Triceps）とみなす種目名
    /// ※CSVの部位は「腕」だけなので、それ以外の腕の種目は Biceps に割り当て
    /// </summary>
    static readonly HashSet<string> TricepsNames =
        ["トライセップス・エクステンション", "フレンチプレス", "キックバック", "スカルクラッシャー", "ケーブルプレスダウン"];

    /// <summary>
    /// メモの最大文字数（WorkoutLimits.MemoMaxLength と同じ）
    /// </summary>
    const int MemoMaxLength = 500;

    #endregion

    #region 公開メソッド

    /// <summary>
    /// 取り込みを実行
    /// </summary>
    /// <param name="dbPath">DBファイルのパス</param>
    /// <param name="recordsCsv">トレーニング記録CSVのパス</param>
    /// <param name="menuCsv">メニュー記録CSVのパス</param>
    /// <param name="email">取り込み先ユーザーのメールアドレス</param>
    /// <param name="dryRun">true なら集計だけして書き込まない</param>
    /// <returns>終了コード</returns>
    public static int Run(string dbPath, string recordsCsv, string menuCsv, string email, bool dryRun)
    {
        var warnings = new List<string>();

        // CSV を読み込み、アプリの形に変換
        List<MenuRow> menu = ReadMenu(menuCsv, warnings);
        List<RecordRow> records = ReadRecords(recordsCsv, warnings);

        using var conn = new SqliteConnection($"Data Source={dbPath}");
        conn.Open();
        using SqliteTransaction tx = conn.BeginTransaction();

        // 取り込み先ユーザーを取得
        string? userId = Scalar(conn, tx, "select Id from AspNetUsers where NormalizedEmail = $e", ("$e", email.ToUpperInvariant())) as string;
        if (userId is null)
        {
            Console.WriteLine($"ユーザーが見つかりません: {email}");
            return 1;
        }

        // ユーザーの既存の種目を (区分, 種目名) で引けるようにする
        var exerciseIds = new Dictionary<(string Category, string Name), long>();
        var exercisesWithoutMemo = new HashSet<long>();
        var exercisesWithoutUrl = new HashSet<long>();
        using (SqliteCommand cmd = Cmd(conn, tx, "select Id, Category, Name, Memo, Url from Exercises where UserId = $u and IsDeleted = 0 order by Id", ("$u", userId)))
        using (SqliteDataReader r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                exerciseIds.TryAdd((r.GetString(1), r.GetString(2)), r.GetInt64(0));
                if (r.IsDBNull(3)) exercisesWithoutMemo.Add(r.GetInt64(0));
                if (r.IsDBNull(4)) exercisesWithoutUrl.Add(r.GetInt64(0));
            }
        }
        int reused = 0;
        int created = 0;

        // 記録がある種目だけを対象に、メニューの並び順で種目を用意
        var recordKeys = records.Select(r => (r.Category, r.Name)).ToHashSet();
        var orderedKeys = menu.Where(m => recordKeys.Contains((m.Category, m.Name)))
            .Select(m => (m.Category, m.Name))
            .Concat(records.Select(r => (r.Category, r.Name)))
            .Distinct()
            .ToList();
        foreach (MenuRow skipped in menu.Where(m => !recordKeys.Contains((m.Category, m.Name))))
        {
            warnings.Add($"記録が0件のメニューは取り込まない: {skipped.Name}");
        }

        foreach ((string category, string name) in orderedKeys)
        {
            MenuRow? m = menu.FirstOrDefault(x => x.Category == category && x.Name == name);
            RecordRow latest = records.Where(r => r.Category == category && r.Name == name).MaxBy(r => r.PerformedAt)!;

            if (exerciseIds.TryGetValue((category, name), out long existingId))
            {
                // 既存の種目はそのまま使い、空のメモ・URLだけメニューの値で補う
                reused++;
                if (m?.Memo is not null && exercisesWithoutMemo.Contains(existingId))
                    Exec(conn, tx, "update Exercises set Memo = $m where Id = $id", ("$m", m.Memo), ("$id", existingId));
                if (m?.Url is not null && exercisesWithoutUrl.Contains(existingId))
                    Exec(conn, tx, "update Exercises set Url = $url where Id = $id", ("$url", m.Url), ("$id", existingId));
                continue;
            }

            // 新しい種目を作成（部位は最新の記録の部位、初期値のセットは最新の記録のセット）
            long id = (long)Scalar(conn, tx,
                "insert into Exercises (UserId, Name, Category, BodyPart, Url, Memo, IsDeleted) values ($u, $n, $c, $b, $url, $m, 0) returning Id",
                ("$u", userId), ("$n", name), ("$c", category), ("$b", latest.BodyPart), ("$url", m?.Url), ("$m", m?.Memo))!;
            foreach (SetRow s in latest.Sets)
            {
                Exec(conn, tx, "insert into ExerciseDefaultSets (ExerciseId, SetNumber, Reps, Weight) values ($e, $no, $r, $w)",
                    ("$e", id), ("$no", s.SetNumber), ("$r", s.Reps), ("$w", s.Weight));
            }
            exerciseIds[(category, name)] = id;
            created++;
        }

        // 既に同じ内容の記録があるものは取り込まない（再実行しても二重にならないように）
        // ※重量の文字列表現（32 と 32.0）がずれないよう、比較用の文字列は C# 側で組み立て
        var existingSets = new Dictionary<long, (long ExerciseId, string Date, string Memo, List<SetRow> Sets)>();
        using (SqliteCommand cmd = Cmd(conn, tx, """
            select r.Id, r.ExerciseId, r.Date, coalesce(r.Memo, ''), s.SetNumber, s.Reps, s.Weight
            from WorkoutRecords r join WorkoutRecordSets s on s.WorkoutRecordId = r.Id
            join Exercises e on e.Id = r.ExerciseId
            where e.UserId = $u
            order by r.Id, s.SetNumber
            """, ("$u", userId)))
        using (SqliteDataReader r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                long recordId = r.GetInt64(0);
                if (!existingSets.TryGetValue(recordId, out var entry))
                {
                    entry = (r.GetInt64(1), r.GetString(2), r.GetString(3), []);
                    existingSets[recordId] = entry;
                }
                entry.Sets.Add(new SetRow(r.GetInt32(4), r.GetInt32(5), r.IsDBNull(6) ? null : r.GetDouble(6)));
            }
        }
        var existingSignatures = existingSets.Values
            .Select(e => Signature(e.ExerciseId, e.Date, e.Memo, e.Sets))
            .ToHashSet();

        // 記録を日時の古い順に追加（同じ日の並び順 = 記録ID順 = 実施時刻順になる）
        int inserted = 0;
        int duplicates = 0;
        foreach (RecordRow rec in records.OrderBy(r => r.PerformedAt))
        {
            long exerciseId = exerciseIds[(rec.Category, rec.Name)];
            string date = DateOnly.FromDateTime(rec.PerformedAt).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            // ※DBに元からある記録とだけ比べる（CSVの中で同じ内容が2回あるのは本当に2回やった記録として残す）
            if (existingSignatures.Contains(Signature(exerciseId, date, rec.Memo ?? "", rec.Sets)))
            {
                duplicates++;
                continue;
            }

            long recordId = (long)Scalar(conn, tx,
                "insert into WorkoutRecords (Date, ExerciseId, Url, Memo) values ($d, $e, null, $m) returning Id",
                ("$d", date), ("$e", exerciseId), ("$m", rec.Memo))!;
            foreach (SetRow s in rec.Sets)
            {
                Exec(conn, tx, "insert into WorkoutRecordSets (WorkoutRecordId, SetNumber, Reps, Weight) values ($r, $no, $reps, $w)",
                    ("$r", recordId), ("$no", s.SetNumber), ("$reps", s.Reps), ("$w", s.Weight));
            }
            inserted++;
        }

        // 結果を表示
        foreach (string w in warnings) Console.WriteLine($"[注意] {w}");
        Console.WriteLine($"既存の種目を使用: {reused} / 新しく作った種目: {created}");
        Console.WriteLine($"追加した記録: {inserted} / 既にあったので飛ばした記録: {duplicates}");

        if (dryRun)
        {
            tx.Rollback();
            Console.WriteLine("(--dry-run のため書き込みは取り消しました)");
        }
        else
        {
            tx.Commit();
            Console.WriteLine("書き込みました。");
        }
        return 0;
    }

    /// <summary>
    /// 同じ記録かどうかを比べるための文字列を作成（種目・日付・メモ・セットが同じなら同じ文字列）
    /// </summary>
    static string Signature(long exerciseId, string date, string memo, List<SetRow> sets) =>
        $"{exerciseId}|{date}|{memo}|" + string.Join(",", sets.Select(s => $"{s.Reps}x{s.Weight?.ToString("R", CultureInfo.InvariantCulture)}"));

    #endregion

    #region CSV の変換

    /// <summary>
    /// メニュー記録CSVを読み込み（種目のメモ・URL・並び順に使用）
    /// </summary>
    /// <param name="path">CSVのパス</param>
    /// <param name="warnings">注意メッセージの追加先</param>
    /// <returns>メニューの一覧</returns>
    static List<MenuRow> ReadMenu(string path, List<string> warnings)
    {
        var result = new List<MenuRow>();
        List<string[]> rows = ParseCsv(File.ReadAllText(path, Encoding.UTF8));
        string[] header = rows[0];
        int Col(string name) => Array.IndexOf(header, name);

        foreach (string[] row in rows.Skip(1))
        {
            string? category = MapCategory(row[Col("category")]);
            if (category is null) continue; // 有酸素は対象外
            result.Add(new MenuRow(
                category,
                row[Col("workout_name")].Trim(),
                int.Parse(row[Col("primary")], CultureInfo.InvariantCulture),
                ToNullable(row[Col("url")]),
                TrimMemo(row[Col("memo")], row[Col("workout_name")], warnings)));
        }

        // 区分ごとに並び順（primary）→ ファイル順で並べ替え
        return result.Select((m, i) => (m, i))
            .OrderBy(x => x.m.Category == "Machine" ? 0 : x.m.Category == "Free" ? 1 : 2)
            .ThenBy(x => x.m.Order).ThenBy(x => x.i)
            .Select(x => x.m).ToList();
    }

    /// <summary>
    /// トレーニング記録CSVを読み込み
    /// </summary>
    /// <param name="path">CSVのパス</param>
    /// <param name="warnings">注意メッセージの追加先</param>
    /// <returns>記録の一覧</returns>
    static List<RecordRow> ReadRecords(string path, List<string> warnings)
    {
        var result = new List<RecordRow>();
        List<string[]> rows = ParseCsv(File.ReadAllText(path, Encoding.UTF8));
        string[] header = rows[0];
        int Col(string name) => Array.IndexOf(header, name);

        foreach (string[] row in rows.Skip(1))
        {
            string name = row[Col("workout_name")].Trim();
            string when = row[Col("workout_date")];
            string? category = MapCategory(row[Col("category")]);
            if (category is null)
            {
                warnings.Add($"有酸素の記録は取り込まない: {name} {when}");
                continue;
            }

            // 部位を変換（腕は種目名で二頭・三頭に振り分け）
            string bodyPart = row[Col("muscle_part")] switch
            {
                "work_out_type_chest" => "Chest",
                "work_out_type_shoulder" => "Shoulders",
                "work_out_type_back" => "Back",
                "work_out_type_arm" => TricepsNames.Contains(name) ? "Triceps" : "Biceps",
                "work_out_type_abd" => "Abs",
                "work_out_type_foot" or "work_out_type_lower_body" => "Legs",
                "work_out_type_upper_body" => "Chest",
                var other => throw new InvalidDataException($"未対応の部位: {other}"),
            };

            // セットを変換（セット数の分だけ。回数0のセットは飛ばし、重量0は「重量なし」）
            int setCount = int.Parse(row[Col("set_count")], CultureInfo.InvariantCulture);
            var sets = new List<SetRow>();
            for (int i = 1; i <= setCount; i++)
            {
                int reps = int.Parse(row[Col($"rep_count_{i}")], CultureInfo.InvariantCulture);
                double weight = double.Parse(row[Col($"weight_{i}")], CultureInfo.InvariantCulture);
                if (reps < 1 || reps > 1000)
                {
                    warnings.Add($"回数が範囲外のセットを飛ばす: {name} {when} {i}セット目 {reps}回");
                    continue;
                }
                sets.Add(new SetRow(sets.Count + 1, reps, weight > 0 ? weight : null));
            }
            if (sets.Count == 0)
            {
                warnings.Add($"セットが0件の記録は取り込まない: {name} {when}");
                continue;
            }

            DateTime performedAt = DateTime.ParseExact(when, "yyyy-MM-dd-HH:mm", CultureInfo.InvariantCulture);
            result.Add(new RecordRow(category, name, bodyPart, performedAt, TrimMemo(row[Col("memo")], name, warnings), sets));
        }
        return result;
    }

    /// <summary>
    /// 区分の数字を変換（4:有酸素 は null）
    /// </summary>
    /// <param name="value">CSVの区分</param>
    /// <returns>DBに保存する区分の文字列</returns>
    static string? MapCategory(string value) => value switch
    {
        "1" => "Machine",
        "2" => "Free",
        "3" => "Bodyweight",
        "4" => null,
        _ => throw new InvalidDataException($"未対応の区分: {value}"),
    };

    /// <summary>
    /// メモを整形（前後の空白を除き、空なら null、上限を超える分は切り捨て）
    /// </summary>
    /// <param name="memo">CSVのメモ</param>
    /// <param name="name">種目名（注意メッセージ用）</param>
    /// <param name="warnings">注意メッセージの追加先</param>
    /// <returns>整形後のメモ</returns>
    static string? TrimMemo(string memo, string name, List<string> warnings)
    {
        string? text = ToNullable(memo);
        if (text is not null && text.Length > MemoMaxLength)
        {
            warnings.Add($"メモが{MemoMaxLength}文字を超えるので切り捨て: {name}");
            text = text[..MemoMaxLength];
        }
        return text;
    }

    /// <summary>
    /// 空白だけの文字列を null に変換し、それ以外は前後の空白を除く
    /// </summary>
    /// <param name="text">元の文字列</param>
    /// <returns>変換後の文字列</returns>
    static string? ToNullable(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>
    /// CSVを行・列に分解（ダブルクォート内の改行・カンマに対応）
    /// </summary>
    /// <param name="text">CSV全体の文字列</param>
    /// <returns>行ごとの列の配列</returns>
    static List<string[]> ParseCsv(string text)
    {
        var rows = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') inQuotes = false;
                else field.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { fields.Add(field.ToString()); field.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n')
            {
                fields.Add(field.ToString()); field.Clear();
                rows.Add([.. fields]); fields.Clear();
            }
            else field.Append(c);
        }

        // 最終行（末尾に改行がない場合）
        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            rows.Add([.. fields]);
        }

        // 先頭の BOM を除去
        if (rows.Count > 0 && rows[0].Length > 0) rows[0][0] = rows[0][0].TrimStart('\uFEFF');
        return rows;
    }

    #endregion

    #region DB 操作

    /// <summary>
    /// パラメーター付きのコマンドを作成
    /// </summary>
    static SqliteCommand Cmd(SqliteConnection conn, SqliteTransaction tx, string sql, params (string Name, object? Value)[] ps)
    {
        SqliteCommand cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach ((string n, object? v) in ps) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        return cmd;
    }

    /// <summary>
    /// 更新系のSQLを実行
    /// </summary>
    /// <returns>更新した行数</returns>
    static int Exec(SqliteConnection conn, SqliteTransaction tx, string sql, params (string, object?)[] ps)
    {
        using SqliteCommand cmd = Cmd(conn, tx, sql, ps);
        return cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// 1つの値を返すSQLを実行
    /// </summary>
    /// <returns>先頭行の先頭列の値</returns>
    static object? Scalar(SqliteConnection conn, SqliteTransaction tx, string sql, params (string, object?)[] ps)
    {
        using SqliteCommand cmd = Cmd(conn, tx, sql, ps);
        return cmd.ExecuteScalar();
    }

    #endregion
}

/// <summary>
/// メニュー記録CSVの1行（変換後）
/// </summary>
record MenuRow(string Category, string Name, int Order, string? Url, string? Memo);

/// <summary>
/// トレーニング記録CSVの1行（変換後）
/// </summary>
record RecordRow(string Category, string Name, string BodyPart, DateTime PerformedAt, string? Memo, List<SetRow> Sets);

/// <summary>
/// 1セット（変換後）
/// </summary>
record SetRow(int SetNumber, int Reps, double? Weight);
