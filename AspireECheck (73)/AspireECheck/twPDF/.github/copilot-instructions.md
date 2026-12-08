# Copilot Instructions

## 專案指導方針
- 使用者希望在專案中移除/替換 System.Drawing 相關 API（特別是 Image.cs 的 System.Drawing.Image）以避免 Windows 相依。
- 使用者指定後續改造順序：先修 csproj 硬編碼路徑，再改 Color.cs，最後清理 Table.cs / WMF / SvgReader / RtfShapeProperty 的 System.Drawing 型別。
- 使用者要求直接將 twService 中的 PointF/SizeF/RectangleF 全部改為自有跨平台幾何型別。