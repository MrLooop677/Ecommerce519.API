using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Ecommerce519.API.Reports
{
    // نموذج بيانات مستخدم تجريبي (يمكنك استبداله بالـ DTO أو الـ Entity الخاص بك)
    public class UserReportModel
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class SampleReport : IDocument
    {
        private readonly IEnumerable<UserReportModel> _users;

        public SampleReport(IEnumerable<UserReportModel> users)
        {
            _users = users;
        }

        // إعدادات مستند الـ PDF العامة (حجم الصفحة، الهوامش، إلخ)
        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;
        public DocumentSettings GetSettings() => DocumentSettings.Default;

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                    // الهيدر (رأس الصفحة)
                    page.Header().Element(ComposeHeader);

                    // محتوى التقرير (الجسم والجدول)
                    page.Content().Element(ComposeContent);

                    // الفوتر (تذييل الصفحة ورقمها)
                    page.Footer().Element(ComposeFooter);
                });
        }

        private void ComposeHeader(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Ecommerce519 System")
                        .FontSize(20).Bold().FontColor(Colors.Blue.Medium);
                    column.Item().Text("Users Report")
                        .FontSize(12).FontColor(Colors.Grey.Medium);
                });

                row.ConstantItem(100).AlignRight().Text(DateTime.Now.ToString("yyyy-MM-dd"))
                    .FontSize(10).FontColor(Colors.Grey.Darken1);
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.PaddingVertical(20).Column(column =>
            {
                column.Spacing(10);

                // جدول المستخدمين
                column.Item().Table(table =>
                {
                    // تحديد أعمدة الجدول ونسبتها
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3); // الاسم
                        columns.RelativeColumn(4); // الإيميل
                        columns.RelativeColumn(2); // الـ Role
                    });

                    // هيدر الجدول
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Name").FontColor(Colors.White).Bold();
                        header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Email").FontColor(Colors.White).Bold();
                        header.Cell().Background(Colors.Blue.Medium).Padding(5).Text("Role").FontColor(Colors.White).Bold();
                    });

                    // بيانات المستخدمين (Loop)
                    foreach (var user in _users)
                    {
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(user.Name);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(user.Email);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(user.Role);
                    }
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignCenter().Text(text =>
            {
                text.Span("Page ");
                text.CurrentPageNumber();
                text.Span(" of ");
                text.TotalPages();
            });
        }
    }
}