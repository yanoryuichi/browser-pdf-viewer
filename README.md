# Browser PDF Viewer

A lightweight PDF viewer for Windows powered by Microsoft Edge and Google Chrome.

**PDF をダブルクリックするだけで、Edge または Chrome の PDF ビューアーを、タブもアドレスバーもない専用ウィンドウで開く Windows 向けランチャーです。**

![PDF をダブルクリックすると、ランチャーが Edge / Chrome を起動し、PDF だけの閲覧ウィンドウが開く流れ](docs/images/overview.svg)

## できること

- **PDF だけを表示するウィンドウ** — ブラウザのアプリモードを使い、タブ・アドレスバー・ブックマークを表示しません。
- **使い慣れた PDF ビューアー** — 拡大・縮小、検索、印刷、注釈など、Edge / Chrome 標準の PDF 機能をそのまま使えます。
- **普段のブラウザと分離** — 初期設定では PDF 閲覧専用のブラウザプロファイルで開くため、普段のタブや履歴と混ざりません。
- **PDF の既定アプリに登録** — 登録スクリプトで既定アプリの候補に追加でき、PDF ファイルに専用アイコンを表示できます。
- **軽量でインストール不要** — ZIP を展開して EXE を起動するだけです。.NET の事前インストールも不要です。

![通常のブラウザではタブやアドレスバーが表示されるが、Browser PDF Viewer ではタイトルバーと PDF ツールバーだけになる比較図](docs/images/comparison.svg)

## 動作環境

- Windows 11 x64 向けです。Windows 10 22H2 x64（ビルド 19045）でも動作を確認しています。
- Microsoft による .NET 10 の Windows 10 公式サポートは、一部の LTSC／Enterprise エディションに限られます。 [Microsoft の .NET 10 対応 OS 一覧](https://learn.microsoft.com/en-us/dotnet/core/install/windows#supported-versions)
- Microsoft Edge または Google Chrome
- ビルドとテストには .NET 10 SDK が必要です。 [global.json](global.json)

## クイックスタート

1. [Releases](https://github.com/yanoryuichi/browser-pdf-viewer/releases/latest) から配布 ZIP をダウンロードします。
2. ZIP の中身を、使い続けるフォルダーにすべて展開します。
3. `BrowserPdfViewer.exe` をダブルクリックし、表示されたダイアログで PDF を選びます。
4. PDF をダブルクリックで開きたい場合は、[PDF の既定アプリに登録する](#pdf-の既定アプリに登録する) の手順を行います。

PowerShell から直接開く場合は、PDF のパスを 1 つ指定します。`#` や `%` を含むファイル名も開けます。

~~~powershell
.\BrowserPdfViewer.exe '.\サンプル #1.pdf'
~~~

## PDF の既定アプリに登録する

![register.ps1 を実行し、Windows の設定で既定アプリに選ぶと、PDF が専用アイコンで表示される流れ](docs/images/file-association.svg)

登録と解除は現在の Windows ユーザーに適用され、管理者権限は不要です。登録先に指定する EXE とアイコンは、使用中に移動しない場所に置いてください。

配布版では、展開したフォルダーで次のコマンドを実行します。スクリプトと同じフォルダーにある EXE を使用します。

~~~powershell
.\register.ps1
Start-Process 'ms-settings:defaultapps'
~~~

登録後、Windows の「設定」→「アプリ」→「既定のアプリ」で `.pdf` の既定アプリに Browser PDF Viewer を選択します。

- リポジトリの `.\scripts\register.ps1` は、同じフォルダーに EXE がなければ発行先を参照します。
- 別の場所にある EXE は `-ExecutablePath` で明示できます。不正なパスを明示した場合はエラーになります。
- 専用の PDF アイコンは [PdfFile.ico](assets/PdfFile.ico) です。EXE と同じフォルダーに配置するか、`-IconPath` で ICO の場所を指定します。どちらもなければ、EXE に埋め込んだアイコンを使用します。

### 登録の解除とアンインストール

本アプリを既定にしている場合は、先に Windows の設定で別の PDF アプリを選択してから、次のコマンドで登録を解除します（リポジトリでは `.\scripts\unregister.ps1`）。

~~~powershell
.\unregister.ps1
~~~

アンインストールは、必要に応じて登録を解除した後に展開フォルダーを削除します。設定ファイルと専用プロファイルはそれぞれ `%APPDATA%\BrowserPdfViewer` と `%LOCALAPPDATA%\BrowserPdfViewer` に残るため、不要であれば削除してください。

## 仕組み

![ランチャーがパスを検証してファイル URL に変換し、設定を読み込んで Edge / Chrome を専用プロファイルで起動する仕組み](docs/images/how-it-works.svg)

ランチャーは PDF を描画せず、ブラウザを `--app=<ファイル URL>` 付きで起動したらすぐに終了します。実際の閲覧ウィンドウはブラウザが所有するため、ウィンドウやタスクバーのアイコンにはブラウザ側の表示が使われる場合があります。

## 設定

有効な PDF を初めて開くと、`%APPDATA%\BrowserPdfViewer\config.json` が作成されます。

~~~json
{
  "browser": "edge",
  "browserExecutable": null,
  "isolatedProfile": true,
  "browserArguments": []
}
~~~

| キー | 説明 |
| --- | --- |
| `browser` | `edge`（既定）または `chrome` |
| `browserExecutable` | `null` なら選択したブラウザを自動検出します。カスタムパスを指定する場合は、JSON 内の `\` を `\\` と記述します。 |
| `isolatedProfile` | `true`（既定）で PDF 閲覧専用のプロファイルを使います。`false` にするとブラウザの既定のプロファイルを使います。 |
| `browserArguments` | ユーザーが追加したいブラウザのオプションだけを指定します。 |

専用プロファイルは `%LOCALAPPDATA%\BrowserPdfViewer\Profiles\Edge` または `%LOCALAPPDATA%\BrowserPdfViewer\Profiles\Chrome` に作成されます。専用プロファイルで起動すると、ランチャーが初回案内、同期、ブラウザのサインインを抑えるための引数を追加します。旧バージョンの設定ファイルはそのまま使えます。

ブラウザの更新や専用プロファイルのサインイン状態によっては、案内が表示される場合があります。同じ専用プロファイルが起動中の場合は、その閲覧ウィンドウを閉じてブラウザの終了後に開き直してください。既存の専用プロファイルをリセットする必要はありません。

Edge・Chrome の管理ポリシーが起動引数より優先される環境では、専用プロファイルの分離やサインイン・同期の抑制が保証されません。詳しくは [Edge の UserDataDir](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/userdatadir) と [Chrome の UserDataDir](https://chromeenterprise.google/policies/#UserDataDir) を参照してください。

## 未署名の配布版と PowerShell

v0.1.0 の EXE と PowerShell スクリプトは未署名です。Windows の SmartScreen などによる警告や実行制限が出る場合があります。登録・解除スクリプトの実行ポリシーは、実行に使う PowerShell で確認できます。

~~~powershell
Get-ExecutionPolicy -List
~~~

ダウンロード元とファイルの安全性を確認し、実行ポリシーがダウンロード元のマークのためにスクリプトを拒否している場合に限り、展開先で次のコマンドを使用できます。

~~~powershell
Unblock-File -LiteralPath .\register.ps1, .\unregister.ps1, .\association.ps1
~~~

PC 全体のセキュリティ設定の緩和や、管理端末の制限の回避は推奨しません。詳しくは [PowerShell の実行ポリシー](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_execution_policies)を参照してください。

## ビルドとテスト

リポジトリのルートで実行します。初回のテスト依存関係の復元には NuGet への接続が必要です。

~~~powershell
dotnet build BrowserPdfViewer.slnx -c Release
dotnet test BrowserPdfViewer.slnx -c Release --no-build
~~~

次のコマンドで配布用の自己完結型 EXE を作成します。既定の出力先は `artifacts\publish\win-x64\BrowserPdfViewer.exe` です。

~~~powershell
.\scripts\publish.ps1
~~~

配布 ZIP を作る場合は、発行後に次のコマンドを実行します。プロジェクトからバージョンを取得し、`artifacts\dist\BrowserPdfViewer-<バージョン>-win-x64\` と同名の ZIP を生成します。ZIP には EXE、PDF 用アイコン、登録・解除用スクリプト、[利用者向け README.txt](docs/distribution-readme.txt)、本アプリと発行に使った .NET ランタイムのライセンス・第三者通知が含まれます。

~~~powershell
.\scripts\package.ps1
~~~

詳しくは [仕様](docs/specification.md) と [ロードマップ](docs/roadmap.md) を参照してください。

## ライセンス

Browser PDF Viewer のコードと、本プロジェクト用に制作した `BrowserPdfViewer.ico`、`PdfFile.ico`、`docs/images` の図は MIT License で公開します。詳しくは [LICENSE](LICENSE) を参照してください。
