# PasswordManager (Windows 10 x64+)

Windows 10 x64 以降で動作する、ローカル保存型のパスワードマネージャーです。  
初心者でも使いやすいシンプル UI で、ブラウザの CSV から引き継ぎできます。

## 主な機能

- マスターパスワードで保管庫を暗号化
- パスワードの追加 / 編集 / 削除 / 検索
- ユーザー名・パスワードのワンクリックコピー
- 30秒後のクリップボード自動消去
- ブラウザ CSV の取り込み（Chrome / Edge / Brave / Firefox など）
- CSV への書き出し（バックアップ用途）

## セキュリティ実装

- 暗号化: AES-GCM
- 鍵導出: PBKDF2 (SHA-256, 210,000 iterations)
- 保管庫ファイル: `%LOCALAPPDATA%\PasswordManagerApp\vault.pmv1`

## 必要環境

- Windows 10 x64 以降
- .NET 8 SDK（開発実行時）または .NET 8 Desktop Runtime（実行時）

## 実行方法（開発実行）

```powershell
cd .\PasswordManagerApp
dotnet run
```

## リリースビルド（単一EXE）

```powershell
dotnet publish .\PasswordManagerApp -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

出力先:

`PasswordManagerApp\bin\Release\net8.0-windows\win-x64\publish\`

## ブラウザからの引き継ぎ

1. ブラウザ側でパスワードを CSV にエクスポート
1. 本アプリで `CSV取込` をクリック
1. エクスポートした CSV を選択

### Chrome / Edge / Brave

- パスワード管理画面から `パスワードをエクスポート` を実行

### Firefox

- `about:logins` から `ログイン情報をエクスポート` を実行

## 操作ショートカット

- `Ctrl + F`: 検索ボックスへフォーカス
- `Ctrl + N`: 新規追加
- `Ctrl + S`: 保存
- `Delete`: 選択エントリ削除
