# Browser PDF Viewer

A lightweight PDF viewer for Windows powered by Microsoft Edge and Google Chrome.

Browser PDF Viewer 0.1.0 は、Edge または Chrome の PDF ビューアーを使って、ローカルの PDF をタブやアドレスバーのないウィンドウで開く Windows 向けランチャーです。初期設定では Edge と PDF 閲覧専用のブラウザプロファイルを使用します。

## 動作環境

- 配布版は Windows 11 x64 向けです。Windows 10 22H2 x64（ビルド 19045）の実機でも動作を確認しています。
- Microsoft による .NET 10 の Windows 10 公式サポートは、一部の LTSC／Enterprise エディションに限られます。 [Microsoft の .NET 10 対応 OS 一覧](https://learn.microsoft.com/en-us/dotnet/core/install/windows#supported-versions)
- Microsoft Edge または Google Chrome
- ビルドとテストには .NET 10 SDK が必要です。自己完結型の配布版は、.NET の事前インストールなしで起動できます。 [global.json](global.json)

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

配布版を利用する場合は、ZIP の中身を使用するフォルダーにすべて展開してから EXE を起動してください。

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

## 使い方

EXE をダブルクリックすると、PDF ファイル選択ダイアログが開きます。PowerShell から直接開く場合は、PDF のパスを 1 つ指定します。

~~~powershell
.\artifacts\publish\win-x64\BrowserPdfViewer.exe '.\資料\月次レポート #1.pdf'
~~~

有効な PDF を初めて開くと、`%APPDATA%\BrowserPdfViewer\config.json` が作成されます。Chrome に切り替えるには、`browser` を `chrome` に変更します。`browserExecutable` を `null` にすると、選択したブラウザを自動検出します。カスタムパスを指定する場合は、JSON 内の `\` を `\\` と記述します。

~~~json
{
  "browser": "edge",
  "browserExecutable": null,
  "isolatedProfile": true,
  "browserArguments": []
}
~~~

専用プロファイルは `%LOCALAPPDATA%\BrowserPdfViewer\Profiles\Edge` または `%LOCALAPPDATA%\BrowserPdfViewer\Profiles\Chrome` に作成されます。`isolatedProfile` を `false` にすると、起動したブラウザが既定のプロファイルを使います。

専用プロファイルで起動すると、ランチャーが初回案内、同期、ブラウザのサインインを抑えるための引数を追加します。`browserArguments` にはユーザーが追加したいオプションだけを指定します。旧バージョンの設定ファイルはそのまま使えます。

ブラウザの更新や専用プロファイルのサインイン状態によっては、案内が表示される場合があります。同じ専用プロファイルが起動中の場合は、その閲覧ウィンドウを閉じてブラウザの終了後に開き直してください。既存の専用プロファイルをリセットする必要はありません。

Edge・Chrome の管理ポリシーが起動引数より優先される環境では、専用プロファイルの分離やサインイン・同期の抑制が保証されません。詳しくは [Edge の UserDataDir](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/userdatadir) と [Chrome の UserDataDir](https://chromeenterprise.google/policies/#UserDataDir) を参照してください。

## PDF の既定アプリに登録する

登録と解除は現在の Windows ユーザーに適用され、管理者権限は不要です。登録先に指定する EXE とアイコンは、使用中に移動しない場所に置いてください。

~~~powershell
.\scripts\register.ps1
Start-Process 'ms-settings:defaultapps'
~~~

配布版では、展開したフォルダーで `.\register.ps1` を実行します。スクリプトと同じフォルダーにある EXE を使用します。リポジトリのスクリプトは、同じフォルダーに EXE がなければ発行先を参照します。別の場所にある EXE は `-ExecutablePath` で明示できます。不正なパスを明示した場合はエラーになります。

登録後、Windows の「設定」→「アプリ」→「既定のアプリ」で `.pdf` の既定アプリに Browser PDF Viewer を選択します。

専用の PDF アイコンを使う場合は、[PdfFile.ico](assets/PdfFile.ico) を EXE と同じフォルダーに配置するか、`-IconPath` で ICO の場所を指定します。ICO の指定や配置がなければ、関連付けには EXE に埋め込んだアイコンを使用します。

登録を解除する前に、本アプリを既定にしている場合は Windows の設定で別の PDF アプリを選択してください。登録情報は次のコマンドで解除できます。

~~~powershell
.\scripts\unregister.ps1
~~~

配布版の登録解除は展開フォルダー内の `.\unregister.ps1` を使います。アンインストールは、必要に応じて登録を解除した後に展開フォルダーを削除します。設定ファイルと専用プロファイルはそれぞれ `%APPDATA%\BrowserPdfViewer` と `%LOCALAPPDATA%\BrowserPdfViewer` に残ります。

実際の閲覧ウィンドウはブラウザが所有します。そのウィンドウやタスクバーのアイコンには、ブラウザ側の表示が使われる場合があります。

詳しくは [仕様](docs/specification.md) と [ロードマップ](docs/roadmap.md) を参照してください。

## ライセンス

Browser PDF Viewer のコードと、本プロジェクト用に制作した `BrowserPdfViewer.ico` および `PdfFile.ico` は MIT License で公開します。Copyright (c) 2026 Ryuichi。[LICENSE](LICENSE)
