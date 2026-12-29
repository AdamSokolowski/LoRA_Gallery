# NuGet Dependencies

Versions verified in the inspected LoRA_Gallery.csproj at main HEAD 9ec2ff332d1e0f66a87c35093dd1de8d0b1566e4 on 2026-12-29.

| Package | Version | Purpose |
|---|---:|---|
| Microsoft.Web.WebView2 | 1.0.3595.46 | Embedded WebView2 UI |
| Microsoft.Data.Sqlite | 10.0.0 | SQLite access |
| SQLitePCLRaw.lib.e_sqlite3 | 3.53.3 | Bundled native SQLite engine |

Target framework: net10.0-windows. WPF and nullable reference types are enabled.

Important project constraint: do not downgrade SQLitePCLRaw.lib.e_sqlite3 to 2.1.11. Any package upgrade/downgrade must be explicitly approved and verified on the target Windows environment.
