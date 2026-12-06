Browser PDF Viewer
==================

Windows 11 x64 向けの PDF ビューアーです。
Windows 10 22H2 x64（ビルド 19045）の実機でも動作を確認しています。
Microsoft による .NET 10 の Windows 10 公式サポートは、一部の LTSC／Enterprise
エディションに限られます。公式の対応範囲は次のページを参照してください。
https://learn.microsoft.com/en-us/dotnet/core/install/windows#supported-versions

PDF の表示には Microsoft Edge または Google Chrome を使用します。
配布版の起動に .NET のインストールは不要です。

1. インストール

ZIP をすべて展開し、展開したファイルを一緒に、今後も使用するフォルダーに置きます。
BrowserPdfViewer.exe は単体でも起動できます。PDF の関連付けを使う場合は、
スクリプトと PdfFile.ico も EXE と同じフォルダーに置いてください。

EXE と PowerShell スクリプトは未署名です。Windows の SmartScreen などによる
警告や実行制限が出る場合があります。スクリプトの実行ポリシーは
実行に使う PowerShell で確認できます。

    Get-ExecutionPolicy -List

配布元とファイルの安全性を確認し、ダウンロード元のマークが理由で
スクリプトが拒否される場合に限り、展開先で次を使用できます。

    Unblock-File -LiteralPath .\register.ps1, .\unregister.ps1, .\association.ps1

PC 全体のセキュリティ設定の緩和や、管理端末の制限の回避は推奨しません。

2. 起動

BrowserPdfViewer.exe をダブルクリックすると PDF の選択画面が表示されます。
PowerShell から PDF を直接開くこともできます。

    .\BrowserPdfViewer.exe "C:\Documents\資料.pdf"

3. 設定

最初に有効な PDF を開いたとき、次のファイルが作成されます。

    %APPDATA%\BrowserPdfViewer\config.json

browser は "edge"（既定）または "chrome" を指定します。
browserExecutable を null にするとブラウザを自動検出します。
実行ファイルを指定する場合は絶対パスを使い、JSON 内では \ を \\ と記述します。
isolatedProfile は既定で true です。閲覧専用プロファイルで起動し、
初回案内、サインイン、同期を抑える引数が自動で追加されます。
false にするとブラウザの通常のプロファイルを使います。
browserArguments は利用者が追加する引数の配列です。既定値は [] です。

Edge・Chrome の管理ポリシーが優先される環境では、専用プロファイルの分離や
サインイン・同期の抑制が保証されないことがあります。

4. PDF の関連付け

配布ファイルのフォルダーを PowerShell で開き、次を実行します。
登録は現在のユーザーに適用され、管理者権限は不要です。

    .\register.ps1

Windows の「設定」→「アプリ」→「既定のアプリ」で .pdf を探し、
Browser PDF Viewer を選択します。登録スクリプトは候補を追加します。
EXE やアイコンを移動したときは、移動先で登録し直してください。

5. 登録解除

Browser PDF Viewer が .pdf の既定アプリの場合は、先に Windows の設定で
別の PDF アプリを選択します。その後、配布フォルダーで次を実行します。

    .\unregister.ps1

6. アンインストール

閲覧ウィンドウを閉じ、関連付けを登録した場合は先に登録を解除します。
その後、展開した配布フォルダーを削除します。設定と専用プロファイルは
次の場所に残ります。不要と判断した場合は、閲覧ウィンドウを閉じた状態で
必要なデータをバックアップしてから削除できます。

    %APPDATA%\BrowserPdfViewer
    %LOCALAPPDATA%\BrowserPdfViewer

ライセンス

Browser PDF Viewer と同梱の独自アイコンには MIT License を適用します。
本アプリの LICENSE、および .NET ランタイムのライセンスと第三者通知を同梱しています。
