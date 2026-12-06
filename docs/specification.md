# Browser PDF Viewer 0.1.0 仕様

## 起動と PDF の検証

`BrowserPdfViewer.exe` は Windows Forms の GUI アプリとして起動する。引数がなければ PDF 用のファイル選択ダイアログを表示し、選択を取り消すと終了コード `0` で終了する。コマンドラインではファイルを 1 つ受け付ける。相対パスの基準は、呼び出し元の作業ディレクトリとする。

パスを正規化し、拡張子とファイルの存在を検証する。`.pdf` の大文字・小文字は区別しない。PDF の内容と描画はブラウザが扱う。ローカルファイルは `file:///C:/...`、UNC パスは `file://サーバー/共有名/...` に変換する。パスの各区間を UTF-8 でエスケープし、`#` や `%` を含む名前も参照できる。

メッセージボックスにエラーを表示する場合は終了コード `1` を返す。ブラウザプロセスの起動要求が成功すると、終了コード `0` でランチャーを終了する。ブラウザによる描画の結果は、閲覧ウィンドウで確認する。

## 設定

有効なファイルを開く際に `%APPDATA%\BrowserPdfViewer\config.json` を読み込む。ファイルがなければ既定値を書き込む。読み込みには `System.Text.Json` を使用する。

| キー | 既定値 | 指定できる値 |
| --- | --- | --- |
| `browser` | `edge` | `edge` または `chrome` |
| `browserExecutable` | `null` | `null` または `.exe` の絶対パス |
| `isolatedProfile` | `true` | JSON の真偽値 |
| `browserArguments` | `[]` | ユーザーが追加する引数の配列。各要素は `--名前` または `--名前=値` |

省略されたキーには既定値を適用する。不正な JSON、未知のキー、重複キー、不正な値がある場合は、設定ファイルの場所とエラー内容を表示する。ユーザーが修正できるよう元のファイルを保持する。追加引数には、`--app`、`--app-id`、`--user-data-dir`、`--profile-directory` など、閲覧ウィンドウやプロファイルを変更するアプリ管理のオプションを指定できない。

## ブラウザの検出とプロファイル

明示された実行ファイルを優先し、見つからなければ設定エラーとする。自動検出では、選択したブラウザの App Paths を `HKEY_CURRENT_USER`、`HKEY_LOCAL_MACHINE` の順で参照する。64 ビット Windows では各ハイブの 64 ビットビューと 32 ビットビューを順に確認する。続いて Program Files、Program Files (x86)、LocalAppData の標準インストール先を検索する。

| ブラウザ | 標準インストール先の相対パス | 専用プロファイル |
| --- | --- | --- |
| Edge | `Microsoft\Edge\Application\msedge.exe` | `%LOCALAPPDATA%\BrowserPdfViewer\Profiles\Edge` |
| Chrome | `Google\Chrome\Application\chrome.exe` | `%LOCALAPPDATA%\BrowserPdfViewer\Profiles\Chrome` |

ブラウザには `--app=<ファイル URL>` を渡す。専用プロファイルを有効にすると `--user-data-dir=<専用ディレクトリ>` も渡す。各オプションは `ProcessStartInfo.ArgumentList` の別々の要素として渡す。ランチャーはブラウザの設定ファイルを直接編集しない。

### 専用プロファイルの起動引数

| 対象 | ランチャーが追加する引数 |
| --- | --- |
| Edge と Chrome | `--no-first-run`、`--no-default-browser-check`、`--disable-sync` |
| Edge | `--disable-features=msImplicitSignin` |
| Chrome | `--allow-browser-signin=false` |

追加引数のスイッチ名は大文字・小文字を区別せず、同名なら最後の値を採用する。専用プロファイルの起動では、表のアプリ管理の値を優先し、競合する `--force-first-run` を使わない。Edge の `--disable-features` では既存の有効な引数に `msImplicitSignin` を統合し、`--enable-features` で同じ機能を指定した場合はその項目を除く。他の機能は保持する。Edge で設定ファイルに `--allow-browser-signin` が明示されている場合は `false` を渡す。`--disable-signin-promo` は設定に明示された場合に渡す。

`isolatedProfile: false` の起動では、ユーザーが明示した追加引数を使用し、表の抑制引数は自動で追加しない。既存の設定ファイルや専用プロファイルは移行せずに利用できる。適用には専用プロファイルの新しいブラウザプロセスが必要で、すでに開いているプロセスには起動引数が反映されない場合がある。Edge の `msImplicitSignin` は公開ポリシーと異なり、ブラウザの更新によって挙動が変わり得る。 [Selenium の Edge 起動処理](https://github.com/SeleniumHQ/selenium/blob/trunk/cpp/iedriver/BrowserFactory.cpp#L2848-L2859) · [Chromium のサインイン処理](https://chromium.googlesource.com/chromium/src/+/refs/heads/main/chrome/browser/signin/account_consistency_mode_manager.cc#59)

Edge・Chrome の管理ポリシーが起動引数より優先される環境では、専用プロファイルの分離やサインイン・同期の抑制が保証されない。ランチャーは管理ポリシーを検出・変更しない。

## ファイル関連付けとアイコン

登録スクリプトは現在のユーザーの `Software\RegisteredApplications`、アプリの `Capabilities`、`Software\Classes` の ProgID と `.pdf\OpenWithProgids` に登録する。既定アプリはユーザーが Windows の設定で選択する。解除スクリプトは本アプリの登録値を削除し、設定ファイルと閲覧用プロファイルは保持する。関連付けの仕組みは [Microsoft の既定アプリのドキュメント](https://learn.microsoft.com/windows/apps/develop/windows-integration/default-apps-platform)を参照。

登録先の EXE は `-ExecutablePath`、スクリプトと同じフォルダー、開発用の発行先の順に決定する。明示指定が不正ならエラーとする。登録値は `REG_SZ` を使い、`OpenWithProgids` の値は空文字とする。専用キーの所有者マーカーと共有キー内の値の型・内容を確認し、競合があれば書き込み前にエラーとする。書き込みが途中で失敗したときは、今回の変更を逆順で復元する。解除時は所有する登録値を対象にし、他の値やサブキーを保持する。既定の PDF アプリとして使用中の場合は、解除前に Windows の設定で別のアプリを選択する。 [Microsoft の OpenWithProgids 仕様](https://learn.microsoft.com/en-us/windows/win32/shell/how-to-include-an-application-in-the-open-with-dialog-box)

登録と解除はユーザー単位の名前付きミューテックスで直列化する。別の操作が15秒以内に終わらない場合は、レジストリの処理を開始せず終了する。

| 表示箇所 | アイコン |
| --- | --- |
| ランチャーの EXE | `assets\BrowserPdfViewer.ico` を埋め込む |
| PDF の関連付け | `assets\PdfFile.ico` など、登録時に指定した ICO。指定がなければ EXE のアイコン |
| 閲覧ウィンドウとタスクバー | ブラウザが決定するため、ランチャーのアイコンが使用される保証はない |

## 配布と検証

初期配布は `win-x64` の自己完結型単一 EXE とし、トリミングは無効とする。`publish.ps1` は EXE を発行し、実際に解決されたランタイムパックの情報と EXE の SHA-256 を記録する。`package.ps1` は EXE の版とハッシュを照合して配布フォルダーと ZIP を生成する。ZIP には EXE、`PdfFile.ico`、関連付け用スクリプト3本、`README.txt`、本アプリの `LICENSE`、実際に使った .NET Runtime と Windows Desktop Runtime のライセンス・第三者通知を格納する。必要な通知が不足している場合は梱包を中止する。

ユニットテストはファイルパス、設定、起動引数、注入した検出候補を対象とする。Windows の設定画面、ブラウザによる PDF 描画、アイコン表示は手動確認の対象とする。
