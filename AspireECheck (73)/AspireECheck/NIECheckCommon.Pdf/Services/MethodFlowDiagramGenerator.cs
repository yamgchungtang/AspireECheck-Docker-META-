// 給定一個類別名稱＋成員函式名稱，用 Roslyn 找到它實際的原始碼，畫出兩張圖到同一份 PDF：
// 1. 控制流程圖 (Control Flow)：由上到下的流程框——參數、逐一敘述、if/for/foreach/while/switch/try
//    分支（用縮排表示巢狀），每個敘述框下面如果有呼叫其他方法，額外標一行「→ 呼叫: ...」。這是大部分
//    人講「畫一個函式的流程圖」實際想看到的東西。
// 2. 資料流程圖 (Data Flow)：用 Roslyn SemanticModel.AnalyzeDataFlow 做的正式資料流分析——這個方法區塊
//    讀了哪些變數、寫了哪些變數、哪些外部狀態流入 (DataFlowsIn)、哪些狀態在區塊結束後還「流出」繼續被
//    使用 (DataFlowsOut，例如 ref/out 參數、或被閉包捕獲後在外面用到的區域變數)。這才是编譯器理論裡
//    「data flow」真正的意思，跟上面的控制流程圖是兩種不同的圖，所以畫成不同頁。
//
// 原始碼定位範圍：不只掃 contentRootPath（呼叫端專案自己的資料夾），還會讀該專案的 .csproj 裡
// <ProjectReference> 清單、遞迴解析出所有透過專案參照拉進來的其他專案資料夾（例如 NIECheckCommon、
// NIECheckCommon.Pdf、twPDF）一起掃描——不然像 SbomVulnerabilityScanner 這種定義在 NIECheckCommon
// 裡、不在 NIECheck/NIBankECheck 自己資料夾底下的類別就永遠找不到。
//
// 語意解析參照：直接把目前這個執行中 AppDomain 裡已經載入的組件全部拿來當 MetadataReference——反正被
// 分析的原始碼就是「這個正在跑的應用程式自己的原始碼」，它實際用到的組件本來就已經載入在記憶體裡了。
// 少數解析不到的符號會變成 Roslyn 的 error type，不影響區域變數/參數層級的資料流分析結果。
//
// 純 BCL + Roslyn（Microsoft.CodeAnalysis.CSharp），沒有原生相依，但畫圖用到 twPDF/ErdPdfCanvas，所以
// 放在 NIECheckCommon.Pdf（理由見該專案 csproj 開頭的說明），不是 WASM-safe 的 NIECheckCommon。

using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using twSharp.text;
using twSharp.text.pdf;
using twService;

namespace NIECheckCommon.Pdf
{
    /// <summary>
    /// 用 Roslyn 分析一個類別成員函式的控制流程與正式資料流，畫成 PDF（一頁控制流程圖、接著一頁資料流程圖）。
    /// </summary>
    public class MethodFlowDiagramGenerator
    {
        private readonly IFontExtra _fontExtra = new FontExtra();

        private static readonly string[] ExcludedDirNames = { "bin", "obj", ".vs", ".git" };

        /// <summary>
        /// 產生 <paramref name="className"/>.<paramref name="methodName"/> 的流程圖 PDF。
        /// </summary>
        /// <param name="contentRootPath">呼叫端 ASP.NET Core 應用程式自己的 ContentRootPath（<c>IWebHostEnvironment.ContentRootPath</c>）——
        /// 掃描範圍以這裡為起點，加上它 .csproj 透過 ProjectReference 遞迴拉進來的所有專案資料夾。</param>
        /// <param name="className">要找的類別名稱（不含命名空間；只比對識別字，同名類別在多個命名空間時取第一個找到的）。</param>
        /// <param name="methodName">要找的成員函式名稱（只支援一般方法；不支援建構子／屬性存取子／運算子多載／區域函式）。
        /// 多載時取第一個找到的。</param>
        /// <exception cref="InvalidOperationException">掃描範圍內找不到符合的類別或成員函式時擲回。</exception>
        public byte[] GeneratePdf(string contentRootPath, string className, string methodName)
        {
            var lookup = FindMethod(contentRootPath, className, methodName);

            var semanticModel = lookup.Compilation.GetSemanticModel(lookup.Tree);
            DataFlowAnalysis? dataFlow = null;
            try
            {
                if (lookup.Method.Body != null)
                {
                    dataFlow = semanticModel.AnalyzeDataFlow(lookup.Method.Body);
                }
                else if (lookup.Method.ExpressionBody != null)
                {
                    dataFlow = semanticModel.AnalyzeDataFlow(lookup.Method.ExpressionBody.Expression);
                }
            }
            catch
            {
                // AnalyzeDataFlow 在少數語法邊界情況下可能擲例外（例如方法體是空區塊）；退回「沒有資料流
                // 分析結果」而不是讓整個 PDF 產生失敗——控制流程圖那頁不受影響，照樣畫得出來。
                dataFlow = null;
            }

            var steps = BuildControlFlowSteps(lookup.Method.Body, lookup.Method.ExpressionBody?.Expression);
            var dataFlowSummary = BuildDataFlowSummary(lookup.Method, dataFlow);
            string title = $"{className}.{methodName}";

            var landscapeSize = new Rectangle(842, 595);
            const float bottomMargin = 40;

            using var ms = new MemoryStream();
            var document = new Document(landscapeSize, 30, 30, 30, 30);
            var writer = PdfWriter.GetInstance(document, ms);
            document.AddTitle($"流程圖 - {title}");
            document.AddAuthor("MethodFlowDiagramGenerator");
            document.AddCreator("MethodFlowDiagramGenerator");

            BaseFont chineseFont = _fontExtra.GetBaseFont("Microsoft JhengHei") ?? _fontExtra.GetBaseFont("標楷體");
            BaseFont codeFont = _fontExtra.GetBaseFont("Consolas") ?? _fontExtra.GetBaseFont("Arial") ?? chineseFont;

            writer.PageEvent = new FlowFooterPageEvents(title, chineseFont);

            document.Open();
            PdfContentByte cb = writer.DirectContent;
            var canvas = new ErdPdfCanvas(cb, landscapeSize.Width, landscapeSize.Height);

            DrawControlFlowPages(document, canvas, steps, title, chineseFont, codeFont, bottomMargin);
            DrawDataFlowPage(document, canvas, dataFlowSummary, title, chineseFont, codeFont, bottomMargin);

            document.Close();
            return ms.ToArray();
        }

        #region 原始碼定位 (Roslyn)

        private sealed class MethodLookupResult
        {
            public required string FilePath { get; init; }
            public required ClassDeclarationSyntax Class { get; init; }
            public required MethodDeclarationSyntax Method { get; init; }
            public required CSharpCompilation Compilation { get; init; }
            public required SyntaxTree Tree { get; init; }
        }

        private MethodLookupResult FindMethod(string contentRootPath, string className, string methodName)
        {
            var sourceDirs = ResolveSourceDirectories(contentRootPath);

            var csFiles = sourceDirs
                .SelectMany(dir => Directory.Exists(dir)
                    ? Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories)
                    : Enumerable.Empty<string>())
                .Where(f => !ExcludedDirNames.Any(excluded =>
                    f.Contains($"{Path.DirectorySeparatorChar}{excluded}{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (csFiles.Count == 0)
            {
                throw new InvalidOperationException(
                    $"掃描範圍（{string.Join("、", sourceDirs)}）底下找不到任何 .cs 檔案。");
            }

            var trees = new List<SyntaxTree>();
            foreach (var file in csFiles)
            {
                string text;
                try { text = File.ReadAllText(file); }
                catch { continue; }

                // 快速文字篩選：完全不含這個類別名稱的檔案就不用真的花時間 parse 語法樹。
                if (!text.Contains(className, StringComparison.Ordinal)) continue;

                trees.Add(CSharpSyntaxTree.ParseText(text, path: file));
            }

            if (trees.Count == 0)
            {
                throw new InvalidOperationException(
                    $"掃描範圍內找不到任何提到類別 \"{className}\" 的 .cs 檔案。");
            }

            var compilation = CSharpCompilation.Create(
                "MethodFlowAnalysis",
                trees,
                GetRuntimeReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

            foreach (var tree in trees)
            {
                var root = tree.GetCompilationUnitRoot();
                var classNode = root.DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .FirstOrDefault(c => c.Identifier.Text == className);

                if (classNode == null) continue;

                var methodNode = classNode.Members
                    .OfType<MethodDeclarationSyntax>()
                    .FirstOrDefault(m => m.Identifier.Text == methodName);

                if (methodNode != null)
                {
                    return new MethodLookupResult
                    {
                        FilePath = tree.FilePath,
                        Class = classNode,
                        Method = methodNode,
                        Compilation = compilation,
                        Tree = tree,
                    };
                }
            }

            throw new InvalidOperationException(
                $"在類別 \"{className}\" 裡找不到成員函式 \"{methodName}\"" +
                "（只支援一般方法；不支援建構子、屬性存取子、運算子多載、區域函式；多載方法會取第一個找到的）。");
        }

        /// <summary>
        /// 從 <paramref name="contentRootPath"/> 出發，讀它自己的 .csproj 裡的 &lt;ProjectReference&gt;，
        /// 遞迴解析出所有透過專案參照拉進來的資料夾（例如 NIECheckCommon、NIECheckCommon.Pdf、twPDF），
        /// 讓掃描範圍涵蓋整個實際的相依專案圖，而不是只有呼叫端自己這一個專案的資料夾。
        /// </summary>
        private static List<string> ResolveSourceDirectories(string contentRootPath)
        {
            var dirs = new List<string> { contentRootPath };
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.GetFullPath(contentRootPath) };
            var toScan = new Queue<string>();
            toScan.Enqueue(contentRootPath);

            while (toScan.Count > 0)
            {
                var dir = toScan.Dequeue();
                if (!Directory.Exists(dir)) continue;

                var csproj = Directory.EnumerateFiles(dir, "*.csproj", SearchOption.TopDirectoryOnly).FirstOrDefault();
                if (csproj == null) continue;

                string xml;
                try { xml = File.ReadAllText(csproj); }
                catch { continue; }

                // 這幾個專案的 ProjectReference 都是單純的相對路徑，不需要真的解析完整 MSBuild 語意
                // （Condition、萬用字元、MSBuild 屬性替換……），簡單用 regex 抓路徑就夠用。
                foreach (Match m in Regex.Matches(xml, @"<ProjectReference\s+Include=""([^""]+\.csproj)"""))
                {
                    var relativePath = m.Groups[1].Value.Replace('\\', Path.DirectorySeparatorChar);
                    string referencedDir;
                    try
                    {
                        var referencedCsprojPath = Path.GetFullPath(Path.Combine(dir, relativePath));
                        referencedDir = Path.GetDirectoryName(referencedCsprojPath) ?? "";
                    }
                    catch { continue; }

                    if (referencedDir.Length == 0) continue;
                    if (!visited.Add(referencedDir)) continue;

                    dirs.Add(referencedDir);
                    toScan.Enqueue(referencedDir);
                }
            }

            return dirs;
        }

        /// <summary>目前 AppDomain 裡已經載入的組件，直接拿來當語意分析的 MetadataReference——被分析的原始碼
        /// 就是這個正在跑的應用程式自己的原始碼，它實際用到的組件本來就已經載入在記憶體裡了。少數解析不到
        /// 的符號會變成 Roslyn 的 error type，不影響區域變數/參數層級的資料流分析結果。</summary>
        private static List<MetadataReference> GetRuntimeReferences()
        {
            var refs = new List<MetadataReference>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (asm.IsDynamic || string.IsNullOrEmpty(asm.Location)) continue;
                if (!seen.Add(asm.Location)) continue;

                try { refs.Add(MetadataReference.CreateFromFile(asm.Location)); }
                catch { /* 少數組件（例如某些原生互通組件）拿不到有效的 metadata reference，略過即可。 */ }
            }

            return refs;
        }

        #endregion

        #region 控制流程圖 (Control Flow)

        private sealed class FlowStep
        {
            /// <summary>"if" | "loop" | "try" | "switch" | "return" | "statement"——決定畫框的顏色。</summary>
            public string Kind = "statement";
            public string Text = "";
            public int Depth;
            public List<string> Calls = new();
        }

        private List<FlowStep> BuildControlFlowSteps(BlockSyntax? body, ExpressionSyntax? expressionBody)
        {
            var steps = new List<FlowStep>();

            if (body != null)
            {
                foreach (var stmt in body.Statements) WalkStatement(stmt, 0, steps);
            }
            else if (expressionBody != null)
            {
                steps.Add(new FlowStep
                {
                    Kind = "return",
                    Text = "=> " + Truncate(SingleLine(expressionBody.ToString()), 80),
                    Depth = 0,
                    Calls = FindCalls(expressionBody),
                });
            }

            if (steps.Count == 0)
            {
                steps.Add(new FlowStep { Kind = "statement", Text = "(空方法體)", Depth = 0 });
            }

            return steps;
        }

        private void WalkStatement(StatementSyntax stmt, int depth, List<FlowStep> steps)
        {
            switch (stmt)
            {
                case BlockSyntax block:
                    foreach (var s in block.Statements) WalkStatement(s, depth, steps);
                    break;

                case IfStatementSyntax ifStmt:
                    steps.Add(new FlowStep { Kind = "if", Text = $"if ({Truncate(SingleLine(ifStmt.Condition.ToString()), 60)})", Depth = depth });
                    WalkStatement(ifStmt.Statement, depth + 1, steps);
                    if (ifStmt.Else != null)
                    {
                        steps.Add(new FlowStep { Kind = "if", Text = "else", Depth = depth });
                        WalkStatement(ifStmt.Else.Statement, depth + 1, steps);
                    }
                    break;

                case ForStatementSyntax forStmt:
                    steps.Add(new FlowStep { Kind = "loop", Text = $"for (...; {Truncate(SingleLine(forStmt.Condition?.ToString() ?? ""), 45)}; ...)", Depth = depth });
                    WalkStatement(forStmt.Statement, depth + 1, steps);
                    break;

                case ForEachStatementSyntax feStmt:
                    steps.Add(new FlowStep { Kind = "loop", Text = $"foreach ({feStmt.Identifier.Text} in {Truncate(SingleLine(feStmt.Expression.ToString()), 40)})", Depth = depth });
                    WalkStatement(feStmt.Statement, depth + 1, steps);
                    break;

                case WhileStatementSyntax whileStmt:
                    steps.Add(new FlowStep { Kind = "loop", Text = $"while ({Truncate(SingleLine(whileStmt.Condition.ToString()), 60)})", Depth = depth });
                    WalkStatement(whileStmt.Statement, depth + 1, steps);
                    break;

                case DoStatementSyntax doStmt:
                    steps.Add(new FlowStep { Kind = "loop", Text = "do { ... }", Depth = depth });
                    WalkStatement(doStmt.Statement, depth + 1, steps);
                    steps.Add(new FlowStep { Kind = "loop", Text = $"while ({Truncate(SingleLine(doStmt.Condition.ToString()), 60)})", Depth = depth });
                    break;

                case TryStatementSyntax tryStmt:
                    steps.Add(new FlowStep { Kind = "try", Text = "try", Depth = depth });
                    foreach (var s in tryStmt.Block.Statements) WalkStatement(s, depth + 1, steps);
                    foreach (var catchClause in tryStmt.Catches)
                    {
                        var exType = catchClause.Declaration?.Type.ToString() ?? "Exception";
                        steps.Add(new FlowStep { Kind = "try", Text = $"catch ({exType})", Depth = depth });
                        foreach (var s in catchClause.Block.Statements) WalkStatement(s, depth + 1, steps);
                    }
                    if (tryStmt.Finally != null)
                    {
                        steps.Add(new FlowStep { Kind = "try", Text = "finally", Depth = depth });
                        foreach (var s in tryStmt.Finally.Block.Statements) WalkStatement(s, depth + 1, steps);
                    }
                    break;

                case SwitchStatementSyntax switchStmt:
                    steps.Add(new FlowStep { Kind = "switch", Text = $"switch ({Truncate(SingleLine(switchStmt.Expression.ToString()), 50)})", Depth = depth });
                    foreach (var section in switchStmt.Sections)
                    {
                        var labels = string.Join(", ", section.Labels.Select(l => SingleLine(l.ToString())));
                        steps.Add(new FlowStep { Kind = "switch", Text = labels, Depth = depth + 1 });
                        foreach (var s in section.Statements) WalkStatement(s, depth + 2, steps);
                    }
                    break;

                case ReturnStatementSyntax retStmt:
                    steps.Add(new FlowStep
                    {
                        Kind = "return",
                        Text = retStmt.Expression != null ? $"return {Truncate(SingleLine(retStmt.Expression.ToString()), 60)}" : "return",
                        Depth = depth,
                        Calls = FindCalls(retStmt),
                    });
                    break;

                default:
                    steps.Add(new FlowStep
                    {
                        Kind = "statement",
                        Text = Truncate(SingleLine(stmt.ToString()), 70),
                        Depth = depth,
                        Calls = FindCalls(stmt),
                    });
                    break;
            }
        }

        private static List<string> FindCalls(SyntaxNode node)
        {
            return node.DescendantNodesAndSelf()
                .OfType<InvocationExpressionSyntax>()
                .Select(GetInvokedName)
                .Where(n => n != null)
                .Cast<string>()
                .Distinct()
                .Take(5) // 避免單一敘述呼叫一大堆東西時把方塊撐爆
                .ToList();
        }

        private static string? GetInvokedName(InvocationExpressionSyntax inv) => inv.Expression switch
        {
            MemberAccessExpressionSyntax member => member.Name.Identifier.Text,
            IdentifierNameSyntax id => id.Identifier.Text,
            _ => null,
        };

        private static string SingleLine(string s) => Regex.Replace(s, @"\s+", " ").Trim();

        private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "…";

        private static (Color fill, Color border) ColorForKind(string kind) => kind switch
        {
            "if" => (new Color(255, 243, 224), new Color(230, 126, 34)),
            "loop" => (new Color(243, 229, 245), new Color(142, 68, 173)),
            "try" => (new Color(255, 235, 238), new Color(211, 47, 47)),
            "switch" => (new Color(232, 245, 233), new Color(56, 142, 60)),
            "return" => (new Color(227, 242, 253), new Color(33, 150, 243)),
            _ => (new Color(250, 250, 250), new Color(158, 158, 158)),
        };

        private void DrawControlFlowPages(
            Document document, ErdPdfCanvas canvas, List<FlowStep> steps, string title,
            BaseFont chineseFont, BaseFont codeFont, float bottomMargin)
        {
            const float boxX = 40f;
            const float boxWidth = 750f;
            const float lineHeight = 15f;
            const float boxPaddingV = 8f;
            const float depthIndent = 22f;
            const float boxSpacing = 12f;

            float DrawHeader(bool isFirstPage)
            {
                float y = 20;
                canvas.FillRectangle(new Color(33, 150, 243), 20, y, canvas.PageWidth - 40, 40);
                canvas.DrawString(
                    isFirstPage ? $"控制流程圖 (Control Flow)：{title}" : $"控制流程圖 - 續：{title}",
                    chineseFont, isFirstPage ? 16f : 13f, ErdPdfCanvas.White, 30, y + 12);
                y += 55;
                return y;
            }

            float currentY = DrawHeader(true);

            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                var (fillColor, borderColor) = ColorForKind(step.Kind);

                float x = boxX + step.Depth * depthIndent;
                float w = boxWidth - step.Depth * depthIndent;

                var lines = WrapText(canvas, step.Text, codeFont, 10.5f, w - 20);
                int lineCount = lines.Count + (step.Calls.Count > 0 ? 1 : 0);
                float boxHeight = boxPaddingV * 2 + lineCount * lineHeight;

                bool overflows = currentY + boxHeight + boxSpacing > canvas.PageHeight - bottomMargin;
                if (overflows)
                {
                    document.NewPage();
                    currentY = DrawHeader(false);
                }

                canvas.FillRectangle(fillColor, x, currentY, w, boxHeight);
                canvas.StrokeRectangle(borderColor, 1.2f, x, currentY, w, boxHeight);

                // textY 從 currentY + boxPaddingV 開始（DrawString 是以文字左上角定位，boxPaddingV 已經是
                // 完整的上緣留白），不能再額外加 8——之前這裡多加了 8，跟 boxHeight 的預算（boxPaddingV*2
                // + lineCount*lineHeight）對不起來，兩行以上的方塊最後一行文字就會畫出方塊底部邊框外。
                float textY = currentY + boxPaddingV;
                foreach (var line in lines)
                {
                    canvas.DrawString(line, codeFont, 10.5f, ErdPdfCanvas.Black, x + 10, textY);
                    textY += lineHeight;
                }
                if (step.Calls.Count > 0)
                {
                    canvas.DrawString($"→ 呼叫: {string.Join(", ", step.Calls)}", chineseFont, 9f, new Color(140, 90, 0), x + 10, textY);
                }

                if (i < steps.Count - 1 && !overflows)
                {
                    float arrowX = x + 15;
                    float arrowTop = currentY + boxHeight;
                    float arrowBottom = arrowTop + boxSpacing;
                    canvas.DrawLine(ErdPdfCanvas.Gray, 1f, arrowX, arrowTop, arrowX, arrowBottom);
                    canvas.FillPolygon(ErdPdfCanvas.Gray,
                        (arrowX - 3, arrowBottom - 5), (arrowX + 3, arrowBottom - 5), (arrowX, arrowBottom));
                }

                currentY += boxHeight + boxSpacing;
            }
        }

        #endregion

        #region 資料流程圖 (Data Flow)

        private sealed class DataFlowSummary
        {
            public bool AnalysisSucceeded;
            public List<string> Parameters = new();
            public List<string> FlowsIn = new();
            public List<string> Locals = new();
            public List<string> ReadInside = new();
            public List<string> WrittenInside = new();
            public List<string> FlowsOut = new();
        }

        private static DataFlowSummary BuildDataFlowSummary(MethodDeclarationSyntax method, DataFlowAnalysis? dataFlow)
        {
            var summary = new DataFlowSummary
            {
                Parameters = method.ParameterList.Parameters
                    .Select(p => $"{p.Type} {p.Identifier.Text}".Trim())
                    .ToList(),
            };

            if (dataFlow is { Succeeded: true })
            {
                summary.AnalysisSucceeded = true;
                summary.FlowsIn = SymbolNames(dataFlow.DataFlowsIn);
                summary.FlowsOut = SymbolNames(dataFlow.DataFlowsOut);
                summary.Locals = SymbolNames(dataFlow.VariablesDeclared);
                summary.ReadInside = SymbolNames(dataFlow.ReadInside);
                summary.WrittenInside = SymbolNames(dataFlow.WrittenInside);
            }

            return summary;
        }

        private static List<string> SymbolNames(IEnumerable<ISymbol> symbols) =>
            symbols.Select(s => s.Name).Where(n => !string.IsNullOrEmpty(n))
                .Distinct(StringComparer.Ordinal).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();

        private void DrawDataFlowPage(
            Document document, ErdPdfCanvas canvas, DataFlowSummary summary, string title,
            BaseFont chineseFont, BaseFont codeFont, float bottomMargin)
        {
            document.NewPage();

            float y = 20;
            void DrawHeader(string text, float size)
            {
                canvas.FillRectangle(new Color(33, 150, 243), 20, y, canvas.PageWidth - 40, size > 14 ? 40 : 35);
                canvas.DrawString(text, chineseFont, size, ErdPdfCanvas.White, 30, y + (size > 14 ? 12 : 9));
                y += size > 14 ? 55 : 50;
            }

            DrawHeader($"資料流程圖 (Data Flow)：{title}", 16f);

            const float centerX = 40f;
            const float centerWidth = 750f;

            canvas.FillRectangle(new Color(197, 202, 233), centerX, y, centerWidth, 36);
            canvas.StrokeRectangle(new Color(63, 81, 181), 1.5f, centerX, y, centerWidth, 36);
            canvas.DrawString(Truncate(title, 90), codeFont, 12f, ErdPdfCanvas.Black, centerX + 15, y + 10);
            y += 36 + 22;

            if (!summary.AnalysisSucceeded)
            {
                canvas.DrawString(
                    "（正式資料流分析未成功——通常是方法體語法不完整或有解析錯誤；下面仍列出從語法直接取得的參數清單。）",
                    chineseFont, 9.5f, ErdPdfCanvas.Gray, centerX, y);
                y += 20;
            }

            void DrawArrowDown(float x, float fromY, float toY, Color color)
            {
                canvas.DrawLine(color, 1.5f, x, fromY, x, toY);
                canvas.FillPolygon(color, (x - 4, toY - 8), (x + 4, toY - 8), (x, toY));
            }

            void DrawCategory(string labelZh, List<string> items, Color borderColor, Color fillColor, bool skipIfEmpty)
            {
                if (items.Count == 0 && skipIfEmpty) return;

                var text = items.Count > 0 ? string.Join(", ", items) : "(無)";
                var lines = WrapText(canvas, text, codeFont, 10f, centerWidth - 20);

                // 標籤（10.5pt）佔 topPadding+labelLineHeight 的高度，接著每行內容（9.5pt）佔
                // contentLineHeight，最後留 bottomPadding。原本的 "24 + lines.Count*15" 沒有算進畫內容
                // 文字時額外加的 8pt 偏移，兩行以上的清單最後一行文字就會畫到方塊底部邊框外面。
                const float topPadding = 8f;
                const float labelLineHeight = 16f;
                const float contentLineHeight = 14f;
                const float bottomPadding = 6f;
                float boxHeight = topPadding + labelLineHeight + lines.Count * contentLineHeight + bottomPadding;

                bool overflows = y + boxHeight + 30 > canvas.PageHeight - bottomMargin;
                if (overflows)
                {
                    document.NewPage();
                    y = 20;
                    DrawHeader($"資料流程圖 - 續：{title}", 13f);
                }

                DrawArrowDown(centerX + 30, y - 22, y, borderColor);

                canvas.FillRectangle(fillColor, centerX, y, centerWidth, boxHeight);
                canvas.StrokeRectangle(borderColor, 1.2f, centerX, y, centerWidth, boxHeight);
                canvas.DrawString(labelZh, chineseFont, 10.5f, borderColor, centerX + 10, y + topPadding);

                float ty = y + topPadding + labelLineHeight;
                foreach (var line in lines)
                {
                    canvas.DrawString(line, codeFont, 9.5f, ErdPdfCanvas.Black, centerX + 10, ty);
                    ty += contentLineHeight;
                }

                y += boxHeight + 22;
            }

            DrawCategory("輸入參數 (Parameters)", summary.Parameters, new Color(21, 101, 192), new Color(227, 242, 253), false);
            DrawCategory("外部流入 (Flows In － 區塊內使用前就已存在的外部狀態)", summary.FlowsIn, new Color(21, 101, 192), new Color(232, 245, 255), true);
            DrawCategory("區域變數宣告 (Declared Locals)", summary.Locals, new Color(97, 97, 97), new Color(245, 245, 245), true);
            DrawCategory("讀取 (Read Inside)", summary.ReadInside, new Color(97, 97, 97), new Color(245, 245, 245), true);
            DrawCategory("寫入 (Written Inside)", summary.WrittenInside, new Color(230, 81, 0), new Color(255, 243, 224), true);
            DrawCategory("外部流出 (Flows Out － 方法結束後仍存活、繼續被使用的狀態)", summary.FlowsOut, new Color(230, 81, 0), new Color(255, 235, 224), true);
        }

        #endregion

        #region 共用小工具

        private static List<string> WrapText(ErdPdfCanvas canvas, string text, BaseFont font, float fontSize, float maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return new List<string> { "" };

            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var lines = new List<string>();
            var current = new StringBuilder();

            foreach (var word in words)
            {
                var candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && canvas.MeasureWidth(candidate, font, fontSize) > maxWidth)
                {
                    lines.Add(current.ToString());
                    current.Clear();
                    current.Append(word);
                }
                else
                {
                    current.Clear();
                    current.Append(candidate);
                }
            }
            if (current.Length > 0) lines.Add(current.ToString());
            if (lines.Count == 0) lines.Add("");

            return lines;
        }

        #endregion

        /// <summary>每頁結束時自動繪製頁尾（方法標題／頁碼）。跟 ErdGeneratorServiceCombined.cs 的
        /// CombinedFooterPageEvents 是一樣的手法——見那邊的說明。</summary>
        private sealed class FlowFooterPageEvents : PdfPageEventHelper
        {
            private readonly string _title;
            private readonly BaseFont _chineseFont;

            public FlowFooterPageEvents(string title, BaseFont chineseFont)
            {
                _title = title;
                _chineseFont = chineseFont;
            }

            public override void OnEndPage(PdfWriter writer, Document document)
            {
                PdfContentByte cb = writer.DirectContent;
                float pageWidth = document.PageSize.Width;
                float pageHeight = document.PageSize.Height;
                var canvas = new ErdPdfCanvas(cb, pageWidth, pageHeight);
                float footerY = pageHeight - 15;

                canvas.DrawString(_title, _chineseFont, 8, ErdPdfCanvas.Gray, 20, footerY);
                canvas.DrawString($"第 {writer.PageNumber} 頁", _chineseFont, 8, ErdPdfCanvas.Gray, 750, footerY);
            }
        }
    }
}
