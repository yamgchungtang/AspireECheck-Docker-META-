using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using twGraphics;
using twSharp.text.pdf;
using twSharp.text;


namespace twService
{
    internal static class FontPathResolver
    {
        private static IEnumerable<string> GetCandidateFontDirectories()
        {
            var directories = new List<string>();

            var configured = Environment.GetEnvironmentVariable("TWPDF_FONT_DIRS");
            if (!string.IsNullOrWhiteSpace(configured))
            {
                directories.AddRange(configured.Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }

            var localFonts = System.IO.Path.Combine(AppContext.BaseDirectory, "Fonts");
            directories.Add(localFonts);

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                directories.Add(Environment.GetFolderPath(Environment.SpecialFolder.Fonts));
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                directories.Add("/usr/share/fonts");
                directories.Add("/usr/local/share/fonts");
                directories.Add(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".fonts"));
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                directories.Add("/System/Library/Fonts");
                directories.Add("/Library/Fonts");
                directories.Add(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Fonts"));
            }

            return directories.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase);
        }

        public static string ResolveFontDirectory()
        {
            return GetCandidateFontDirectories().FirstOrDefault() ?? AppContext.BaseDirectory;
        }

        public static string ResolveFontFile(string fileName, string? preferredDirectory = null)
        {
            if (System.IO.Path.IsPathRooted(fileName) && File.Exists(fileName))
            {
                return fileName;
            }

            if (!string.IsNullOrWhiteSpace(preferredDirectory))
            {
                var fromPreferred = System.IO.Path.Combine(preferredDirectory, fileName);
                if (File.Exists(fromPreferred))
                {
                    return fromPreferred;
                }
            }

            foreach (var directory in GetCandidateFontDirectories())
            {
                var candidate = System.IO.Path.Combine(directory, fileName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return fileName;
        }
    }

    public class DataTableInPDF
    {
        int intGo = 0;
        // page margins left right, top, bottom
        //int x0 = 50, x1 = 50, y0 = 10, y1 = 10;
        int[] pageMargins { get; set; } = new int[4] {50,50,10,10};

        public twSharp.text.Rectangle pageSize { get; set; } = PageSize.A4;

        /// <summary>
        /// the directory path of the font file
        /// </summary>
        public string strPath = FontPathResolver.ResolveFontDirectory();
        public string strFontFile { get; set; } = "arial.ttf"; //"fonts/kaiu.ttf";
        public int fontSize { get; set; } = 14;
        public int nColumns { get; set; } = 4;
        public int[] columnWidths { get; set; } = new int[] { 25, 25, 25, 25 };
        public string[] dataTable { get; set; } = new string[] { "2024", "12", "19", "Sample", "Data", "For", "Testing" };
        /// <summary>
        /// the percentage of the with of the data array relative to page width
        /// </summary>
        public int WidthPercentage { get; set; } = 95;
            //private static readonly ILog TxtLogUtility = LogManager.GetLogger("WordCheckFile");

        public string customHeader { get; set; } = "My Custom Header";
        public string customFooter { get; set; } = "My Custom Footer";

        // Create a Phrase for the header
        public twSharp.text.Phrase headerPhrase { get; set; } = new twSharp.text.Phrase(
            "My Custom Header with a Phrase",
            new twSharp.text.Font(twSharp.text.Font.HELVETICA, 12, twSharp.text.Font.BOLD, twSharp.text.Color.BLUE)
        );
        // Create a Phrase for the footer
        public twSharp.text.Phrase footerPhrase { get; set; } = new twSharp.text.Phrase(
            "My Custom Footer with a Phrase",
            new twSharp.text.Font(twSharp.text.Font.HELVETICA, 12, twSharp.text.Font.BOLD, twSharp.text.Color.BLUE)
        );

        public DataTableInPDF() { }

        public void SetPath(string strSet) => strPath = strSet;

        public void SetSize(twSharp.text.Rectangle SS) => pageSize = SS;
        /// <summary>
        /// the dimension of a page in pdf unit 
        /// </summary>
        /// <param name="s1"></param>
        /// <param name="s2"></param>
        /// <param name="s3"></param>
        /// <param name="s4"></param>
        //public void SetDimension(int s1, int s2, int s3, int s4)
        //{
        //    x0 = s1;
        //    x1 = s2;
        //    y0 = s3;
        //    y1 = s4;
        //}

        public void SetDump(int intGo2) => intGo = intGo2;
        /// <summary>
        /// 
        /// </summary>
        /// <param name="strFile">Full path for the result pdf file</param>
        /// <param name="strDate"></param>
        /// <param name="bSkip"></param>
        /// <returns></returns>
        public string GoPDF(string strFile, string strDate, bool bSkip)
        {
            if (File.Exists(strFile))
            {
                File.Delete(strFile);
            }

            try
            {
                using (FileStream fs = new FileStream(strFile, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    Document document = new Document(pageSize, /*x0, x1, y0, y1*/pageMargins[0], pageMargins[1], pageMargins[2], pageMargins[3]);
                    PdfWriter writer = PdfWriter.GetInstance(document, fs);
                    // Set the custom header and footer
                    writer.PageEvent = new HeaderFooterExample(/*"My Custom Header"*/customHeader, /*"My Custom Footer"*/customFooter);
                    document.Open();
                    //string[] retAy = FindDBData(); // Assuming this returns some mock data for now
                    if (/*retAy*/dataTable == null || /*retAy*/dataTable.Length == 0) return "F005";
                    string result = DumpPDF(document, dataTable);
                    document.Close();

                    return result;
                }
            }
            catch (Exception e)
            {
                // TxtLogUtility isn't wired up in this project (dead reference from the original port) -
                // was silently swallowing the failure entirely (no log at all) and just returning the "F001"
                // error code, giving callers/ops no way to tell corrupt-file vs bad-font vs disk-full apart.
                Console.Error.WriteLine($"GoPDF: {e.Message}");
                return "F001";
            }
        }
        public string GoPDFbyPhrase(string strFile, string strDate, bool bSkip)
        {
            if (File.Exists(strFile))
            {
                File.Delete(strFile);
            }

            try
            {
                using (FileStream fs = new FileStream(strFile, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    Document document = new Document(pageSize, /*x0, x1, y0, y1*/pageMargins[0], pageMargins[1], pageMargins[2], pageMargins[3]);
                    PdfWriter writer = PdfWriter.GetInstance(document, fs);
                    // Set the custom header and footer
                    writer.PageEvent = new HeaderFooterExampleWithPhrase(/*"My Custom Header"*/headerPhrase, /*"My Custom Footer"*/footerPhrase);
                    document.Open();
                    //string[] retAy = FindDBData(); // Assuming this returns some mock data for now
                    if (/*retAy*/dataTable == null || /*retAy*/dataTable.Length == 0) return "F005";
                    string result = DumpPDF(document, dataTable);
                    document.Close();

                    return result;
                }
            }
            catch (Exception e)
            {
                // Same fix as GoPDF above: was silently swallowed with no log at all.
                Console.Error.WriteLine($"GoPDFbyPhrase: {e.Message}");
                return "F001";
            }
        }


        private string[] FindDBData()
        {
            // Replace with mock data for testing
            return new string[] { "2024", "12", "19", "Sample", "Data", "For", "Testing" };
        }

        private string DumpPDF(Document document, string[] strArray)
        {
            try
            {
                string strFont = FontPathResolver.ResolveFontFile(strFontFile/*"fonts/kaiu.ttf"*/, strPath);
                BaseFont bf = BaseFont.CreateFont(strFont, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);

                twSharp.text.Font font14 = new twSharp.text.Font(bf, fontSize /*14*/, twSharp.text.Font.NORMAL);

                Paragraph p = new Paragraph("Header Title", font14);
                p.Alignment = twSharp.text.Element.ALIGN_CENTER;
                document.Add(p);

                PdfPTable table = new PdfPTable(nColumns);
                table.WidthPercentage = /*95*/WidthPercentage;
                table.SetWidths(columnWidths/*new int[] { 25, 25, 25, 25 }*/);

                // Was hardcoded to 4 regardless of nColumns - the PdfPTable itself is built with the
                // configurable nColumns/columnWidths above, so any caller setting nColumns != 4 got its
                // data silently grouped into the wrong rows/columns (data still added, just misaligned).
                for (int i = 0; i < strArray.Length; i += nColumns)
                {
                    for (int j = 0; j < nColumns && i + j < strArray.Length; j++)
                    {
                        PdfPCell cell = new PdfPCell(new Phrase(strArray[i + j], font14));
                        cell.HorizontalAlignment = twSharp.text.Element.ALIGN_CENTER;
                        cell.VerticalAlignment = twSharp.text.Element.ALIGN_MIDDLE;
                        table.AddCell(cell);
                    }
                }

                document.Add(table);
                return "T001";
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"DumpPDF: {e.Message}");
                return "F001";
            }
        }
    }

    public class HeaderFooterExample : PdfPageEventHelper
    {
        private string header;
        private string footer;

        public string strPath = FontPathResolver.ResolveFontDirectory();
        public string strFontFile { get; set; } = "arial.ttf"; //"fonts/kaiu.ttf";
        public int headerFontSize { get; set; } = 10;
        public int footerFontSize { get; set; } = 10;

        private BaseFont baseFont;

        public HeaderFooterExample(string headerText, string footerText)
        {
            header = headerText;
            footer = footerText;
        }

        public override void OnOpenDocument(PdfWriter writer, Document document)
        {
            // Load a BaseFont for consistent font usage
            string fontPath = System.IO.Path.Combine(strPath, strFontFile);
            baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
        }

        public override void OnEndPage(PdfWriter writer, Document document)
        {
            PdfContentByte cb = writer.DirectContent;

            // Header
            cb.BeginText();
            cb.SetFontAndSize(baseFont, headerFontSize);
            cb.SetTextMatrix(document.LeftMargin, document.PageSize.Height - document.TopMargin + 20);
            cb.ShowText(header);
            cb.EndText();

            // Footer with page number
            cb.BeginText();
            cb.SetFontAndSize(baseFont, footerFontSize /*10*/);
            string footerText = footer + " - Page " + writer.PageNumber;
            float footerWidth = baseFont.GetWidthPoint(footerText, 10);
            float xPosition = (document.PageSize.Width - footerWidth) / 2;
            cb.SetTextMatrix(xPosition, document.BottomMargin - 20);
            cb.ShowText(footerText);
            cb.EndText();
        }
    }
    class Program00
    {
        static void Main(string[] args)
        {
            string outputFile = "HeaderFooterExample_iText4.pdf";

            // Create a new document
            Document document = new Document(PageSize.A4, 50, 50, 50, 50);

            try
            {
                // Initialize PdfWriter
                PdfWriter writer = PdfWriter.GetInstance(document, new FileStream(outputFile, FileMode.Create));

                // Set the custom header and footer
                writer.PageEvent = new HeaderFooterExample("My Custom Header", "My Custom Footer");

                // Open the document
                document.Open();

                // Add content to the document
                for (int i = 1; i <= 5; i++)
                {
                    document.Add(new Paragraph($"This is the content of page {i}."));
                    document.NewPage();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                // Close the document
                document.Close();
            }

            Console.WriteLine($"PDF generated successfully at {System.IO.Path.GetFullPath(outputFile)}");
        }
    }

    public class HeaderFooterExampleWithPhrase : PdfPageEventHelper
    {
        private Phrase headerPhrase;
        private Phrase footerText;
        private BaseFont baseFont;

        public HeaderFooterExampleWithPhrase(Phrase header, Phrase footer)
        {
            headerPhrase = header;
            footerText = footer;
        }

        public override void OnOpenDocument(PdfWriter writer, Document document)
        {
            // Load a BaseFont for consistent font usage
            string fontPath = FontPathResolver.ResolveFontFile("arial.ttf");
            baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
        }

        public override void OnEndPage(PdfWriter writer, Document document)
        {
            PdfContentByte cb = writer.DirectContent;

            // Header with a Phrase
            ColumnText.ShowTextAligned(
                cb,
                twSharp.text.Element.ALIGN_CENTER,
                headerPhrase,
                document.PageSize.Width / 2,
                document.PageSize.Height - 30,
                0
            );

            // Footer with page number
            string footerTextWithPageNumber = footerText + " - Page " + writer.PageNumber;
            cb.BeginText();
            cb.SetFontAndSize(baseFont, 10);
            float footerWidth = baseFont.GetWidthPoint(footerTextWithPageNumber, 10);
            float xPosition = (document.PageSize.Width - footerWidth) / 2;
            cb.SetTextMatrix(xPosition, document.BottomMargin - 20);
            cb.ShowText(footerTextWithPageNumber);
            cb.EndText();
        }
    }

 
    class Program0000
    {
        static void Main(string[] args)
        {
            string outputFile = "HeaderFooterWithPhrase_iText4.pdf";

            // Create a Phrase for the header
            twSharp.text.Phrase headerPhrase = new twSharp.text.Phrase(
                "My Custom Header with a Phrase",
                new twSharp.text.Font(twSharp.text.Font.HELVETICA, 12, twSharp.text.Font.BOLD, twSharp.text.Color.BLUE)
            );
            // Create a Phrase for the footer
            twSharp.text.Phrase footerPhrase = new twSharp.text.Phrase(
                "My Custom Footer with a Phrase",
                new twSharp.text.Font(twSharp.text.Font.HELVETICA, 12, twSharp.text.Font.BOLD, twSharp.text.Color.BLUE)
            );

            // Create the document
            Document document = new Document(PageSize.A4, 50, 50, 50, 50);

            try
            {
                // Initialize PdfWriter
                PdfWriter writer = PdfWriter.GetInstance(document, new FileStream(outputFile, FileMode.Create));

                // Set the custom header and footer
                writer.PageEvent = new HeaderFooterExampleWithPhrase(headerPhrase, footerPhrase);

                // Open the document
                document.Open();

                // Add content to the document
                for (int i = 1; i <= 5; i++)
                {
                    document.Add(new Paragraph($"This is the content of page {i}."));
                    document.NewPage();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            finally
            {
                // Close the document
                document.Close();
            }

            Console.WriteLine($"PDF generated successfully at {System.IO.Path.GetFullPath(outputFile)}");
        }
    }

}
