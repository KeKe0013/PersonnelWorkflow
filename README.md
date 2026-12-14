# PersonnelWorkflow — 人事異動線上簽核系統

以 ASP.NET Core MVC 開發的校園/企業內部人事作業平台，將「新進人員聘僱、續聘、離職、調薪」四大人事異動流程電子化，並提供主管線上審核與公文匯出功能，取代原本的紙本簽核作業。

> 本專案為學習/作品展示用途，程式碼已移除原始部署環境的真實連線資訊，使用前請依照下方「建置與執行」設定自己的本機資料庫與相關服務。

## 功能特色

- **新進人員聘僱** — 全職／兼任人員到職申請與資料建檔
- **續聘 / 離職 / 調薪**：四種人事異動單據的線上申請、編輯、送出
- **主管審核**：依角色（一般使用者／主管）導向不同後台，審核待簽核的異動單
- **經費來源查詢**：依計畫別、系所人員查詢可用經費與計畫明細
- **公文自動產製**：將審核通過的異動單自動套版產生 Word 公文、列表匯出 Excel 報表
- **Email 通知**：異動單狀態變更時以郵件通知相關人員
- **分頁查詢**：列表頁支援分頁瀏覽歷史單據

## 技術棧

| 分類 | 技術 |
| --- | --- |
| 後端框架 | ASP.NET Core MVC (.NET 8), C# |
| ORM / 資料庫 | Entity Framework Core 8 (Code-First + Migrations), Microsoft SQL Server |
| 驗證 / 權限 | Session-based 登入狀態管理、角色導向（使用者 / 主管）、自訂 `BaseController` 做共用權限檢查 |
| 文件產製 | DocX / Xceed.Words.NET（Word 套版）、EPPlus（Excel 報表匯出） |
| 郵件 | MailKit |
| 前端 | Razor View、Bootstrap 5、jQuery、jQuery Validation |
| 其他 | X.PagedList（分頁）、Newtonsoft.Json（Session 內篩選條件序列化） |

## 專案架構

標準 ASP.NET Core MVC 三層式架構（Controller → Service → EF Core Model），Server-Side Rendering + Session-based 登入，沒有前後端分離。

```mermaid
flowchart TB
    Browser["瀏覽器<br/>Razor View + Bootstrap/jQuery"]

    subgraph MVC["ASP.NET Core MVC"]
        Base["BaseController<br/>統一讀 Session 登入狀態/角色"]
        Ctrl["Controllers<br/>依人事異動類型拆分"]
        Svc["Services<br/>IFundingService、EmailService"]
    end

    EF["dbContext (EF Core)"]
    DB[("SQL Server")]
    Ext["外部校務 WebAuth API"]
    Smtp["SMTP 伺服器"]
    Tpl["wwwroot/Templates<br/>Word 樣板"]

    Browser -->|HTTP 請求| Ctrl
    Ctrl --> Base
    Ctrl --> Svc
    Ctrl --> EF
    Svc --> EF
    EF --> DB
    Ctrl -->|登入驗證| Ext
    Svc -->|寄送通知| Smtp
    Ctrl -->|DocX 套版| Tpl
```

```
PersonnelWorkflow/
├── Controllers/        # MVC Controller（依人事異動類型拆分，見下表）
├── Models/              # EF Core 實體與 DbContext（9 個 DbSet）
├── ViewModels/          # 頁面用資料模型（整併全職單據表單）
├── Services/            # 商業邏輯層：經費查詢、郵件發送（介面注入）
├── Views/               # Razor 頁面
├── Migrations/          # EF Core 資料庫遷移紀錄
└── wwwroot/             # 靜態資源與 Word 匯出樣板
```

### Controller 職責

| Controller | 職責 |
| --- | --- |
| `HomeController` | 登入/登出，呼叫外部校務系統 WebAuth API 驗證帳密（MD5 加密），寫入 Session |
| `BaseController` | 共同基底，`OnActionExecuting` 統一從 Session 讀登入狀態/角色並寫入 `ViewData` |
| `NewHireController` | 全職／兼任新進聘僱申請（GET 顯示表單、POST 送出） |
| `RenewalController` / `ResignationController` / `SalaryChangeController` | 續聘／離職／調薪：各自的列表＋分頁＋篩選（`xxx_Index`）與申請表單（`xxx`） |
| `EditOrderController` | 上述 4 種流程 × 全職/兼任，共 8 組「編輯既有單據」動作 |
| `UserController` | 使用者自己的單據列表、明細、刪除 |
| `ManagerController` | 主管審核後台：各類型待簽核清單、核准/駁回（觸發 Email 通知）、Excel 報表匯出（EPPlus） |
| `DownloadController` | 核准後的單據，依 Word 樣板（`wwwroot/Templates/*.docx`）用 DocX 合併產生公文 |

### 關鍵橫切機制

- **權限／登入**：未使用 ASP.NET Identity，改以 Session 存 `userCard` / `isManager`，`BaseController` 統一注入每個頁面的 `ViewData`
- **外部驗證**：登入實際上是呼叫外部校務系統的 WebAuth API（密碼經 MD5 加密後以 GET 送出），並非直接查自家資料庫比對密碼
- **文件產出**：核准後由 `DownloadController` 用 DocX 套版產生 Word；`ManagerController` 用 EPPlus 產生 Excel 清單
- **通知**：審核通過/駁回時，透過 `EmailService`（MailKit）寄信給主管或申請人
- **設定管理**：資料庫連線、SMTP、外部驗證端點皆由建構子注入 `IConfiguration` 讀取，不寫死在程式碼中

## 建置與執行

### 需求
- .NET 8 SDK
- SQL Server（本機或遠端皆可）

### 1. 複製專案並還原套件
```bash
git clone https://github.com/KeKe0013/PersonnelWorkflow.git
cd PersonnelWorkflow
dotnet restore
```

### 2. 設定本機機密資料
專案的 `appsettings.json` 僅提供佔位值，請使用 [.NET User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) 設定本機連線資訊，避免真實機密進入版本控制：

```bash
cd PersonnelWorkflow
dotnet user-secrets set "ConnectionStrings:PersonnelWorkflowDb" "Server=.;Database=PersonnelWorkflow;User ID=sa;Password=YOUR_PASSWORD;TrustServerCertificate=true"
dotnet user-secrets set "Smtp:Host" "smtp.yourmail.com"
dotnet user-secrets set "ExternalAuth:BaseUrl" "https://your-auth-server/webauth/check.asp"
dotnet user-secrets set "ExternalAuth:ClientId" "YOUR_CLIENT_ID"
```

### 3. 建立資料庫
```bash
dotnet ef database update
```

### 4. 執行
```bash
dotnet run
```
預設啟動頁面為登入頁（`/Home/Login`）。

## 安全性說明

- 連線字串、SMTP 帳密、第三方驗證端點一律由設定檔 / User Secrets 注入，不寫死在程式碼中
- Session 設有 30 分鐘閒置逾時，Cookie 標記 `HttpOnly`
