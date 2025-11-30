# SmartShift システム仕様書

## 1. システム概要
本システムは、飲食店や小売店向けのシフト作成自動化プラットフォームです。
**Blazor WebAssembly** (フロントエンド) と **AWS Lambda** (バックエンド) を用いたサーバーレス構成により、低コストかつ高パフォーマンスな動作を実現します。

### 技術スタック
- **Frontend**: Blazor WebAssembly (.NET 8) + Tailwind CSS
- **Backend**: AWS Lambda (C# .NET 8, Native AOT)
- **Database**: Amazon DynamoDB
- **Auth**: Amazon Cognito
- **Hosting**: Amazon S3 + CloudFront

## 2. データベース設計 (DynamoDB)
コスト効率とパフォーマンスを最大化するため、シングルテーブルデザイン(Single Table Design)を基本としつつ、管理しやすさを考慮して論理的に設計します。

### テーブル: `SmartShiftTable`
Partition Key (PK) と Sort Key (SK) を用いたアクセスパターン設計。

| エンティティ | PK | SK | 属性 (Attributes) | 備考 |
| :--- | :--- | :--- | :--- | :--- |
| **テナント(店舗)** | `TENANT#{TenantId}` | `INFO` | Name, Plan(Free/Std/Pro), OwnerId | 店舗基本情報 |
| **ユーザー(スタッフ)** | `TENANT#{TenantId}` | `USER#{UserId}` | Name, Role(Admin/Staff), Skills[], MaxHours | スタッフ情報 |
| **シフト希望** | `TENANT#{TenantId}` | `REQ#{Date}#{UserId}` | Date, StartTime, EndTime, IsOff | スタッフの希望シフト |
| **確定シフト** | `TENANT#{TenantId}` | `SHIFT#{Date}#{UserId}` | Date, StartTime, EndTime, Role | 生成された確定シフト |
| **制約条件** | `TENANT#{TenantId}` | `CONSTRAINT#{Id}` | Type(MustBe, Pair, etc.), TargetIds[] | 生成アルゴリズム用制約 |

## 3. API インターフェース (C# Lambda)
フロントエンド(Blazor)から呼び出すAPIエンドポイント定義。

### 認証・ユーザー管理
- `POST /auth/login`: Cognito認証 (Blazor側で処理し、Tokenを取得)
- `GET /api/me`: 自身のユーザー情報を取得

### スタッフ管理
- `GET /api/staff`: スタッフ一覧取得
- `POST /api/staff`: スタッフ追加・更新
- `DELETE /api/staff/{id}`: スタッフ削除

### シフト管理
- `POST /api/shifts/generate`: **シフト自動生成実行** (Core Engine)
    - Input: 対象期間, 必要人数設定
    - Output: 生成されたシフト案 (Draft)
- `GET /api/shifts`: シフト一覧取得 (期間指定)
- `POST /api/shifts/publish`: シフト確定・公開
- `POST /api/shifts/request`: 希望シフト提出

## 4. シフト生成アルゴリズム (Phase 1: MVP)
初期リリースでは、以下のロジックで「高速」にシフトを生成します。

1.  **入力**:
    - 各時間帯の必要人数 (例: 10:00-12:00 は 3人)
    - スタッフの勤務可能時間 (希望シフト)
2.  **ロジック (Greedy Search)**:
    - 充足率が低い時間帯から順に、勤務可能なスタッフを割り当てる。
    - 「連続勤務時間」や「休憩」の基本ルールをチェック。
3.  **出力**:
    - 割り当て結果リスト。

## 5. UI/UX フロー (画面遷移)

1.  **LP (ランディングページ)**
    - サービス特徴訴求、「無料で始める」ボタン。
2.  **認証画面**
    - ログイン / 新規登録 (Cognito Hosted UI または カスタムUI)。
3.  **ダッシュボード (ホーム)**
    - 今日のシフト状況、未処理の申請通知。
4.  **スタッフ管理画面**
    - スタッフ一覧、スキル設定、契約時間設定。
5.  **シフト作成画面 (メイン機能)**
    - **カレンダービュー**: 月表示/週表示。
    - **生成ボタン**: ワンクリックでAI生成開始。
    - **調整モード**: ドラッグ&ドロップで手動修正。
6.  **スマホ用シフト確認画面 (PWA)**
    - スタッフが自分のシフトを確認、希望提出。

## 6. 非機能要件
- **レスポンス**: 通常操作は1秒以内。シフト生成は10秒以内(非同期処理も検討)。
- **セキュリティ**: 全通信HTTPS。データはDynamoDBの暗号化機能で保護。
- **可用性**: サーバーレス構成のためAWSのSLAに準拠。
