using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using YourService.Models;

namespace YourService.Helpers
{
    public static class PdfInvoiceGenerator
    {
        public static byte[] GenerateInvoice(RepairOrder order)
        {
            var total = order.WorkEntries.Sum(x => x.Price);

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(32);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Column(column =>
                    {
                        column.Item().Text("СЧЕТ НА ОПЛАТУ").FontSize(22).SemiBold().FontColor(Colors.Indigo.Darken2);
                        column.Item().Text($"Заказ № {order.Id}").FontSize(12).FontColor(Colors.Grey.Darken2);
                        column.Item().Text($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(10).FontColor(Colors.Grey.Medium);
                    });

                    page.Content().PaddingVertical(18).Column(column =>
                    {
                        column.Spacing(18);

                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(14).Column(left =>
                            {
                                left.Spacing(4);
                                left.Item().Text("Исполнитель").SemiBold();
                                left.Item().Text("ServiceCenter");
                                left.Item().Text("Сервисный центр по ремонту техники");
                                left.Item().Text("Email: manager@service.ru");
                                left.Item().Text("Телефон: +7 (900) 123-45-67");
                            });

                            row.ConstantItem(14);

                            row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(14).Column(right =>
                            {
                                right.Spacing(4);
                                right.Item().Text("Заказчик").SemiBold();
                                right.Item().Text(order.Client.User.FullName);
                                right.Item().Text(order.Client.User.Email);
                                right.Item().Text(order.Client.Phone);
                            });
                        });

                        column.Item().Background(Colors.Blue.Lighten5).Padding(14).Column(info =>
                        {
                            info.Spacing(5);
                            info.Item().Text($"Устройство: {order.DeviceModel}").SemiBold();
                            info.Item().Text($"Серийный номер: {order.DeviceSerial}");
                            info.Item().Text($"Описание неисправности: {order.ProblemDescription}");
                            info.Item().Text($"Мастер: {order.Master?.User.FullName ?? "Не назначен"}");
                            info.Item().Text($"Статус заказа: {StatusHelper.GetDisplayName(order.Status)}");
                        });

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(40);
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(1.5f);
                                columns.RelativeColumn(1.5f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Indigo.Darken2).Padding(8).Text("№").FontColor(Colors.White).SemiBold();
                                header.Cell().Background(Colors.Indigo.Darken2).Padding(8).Text("Выполненные работы").FontColor(Colors.White).SemiBold();
                                header.Cell().Background(Colors.Indigo.Darken2).Padding(8).AlignRight().Text("Дата").FontColor(Colors.White).SemiBold();
                                header.Cell().Background(Colors.Indigo.Darken2).Padding(8).AlignRight().Text("Сумма").FontColor(Colors.White).SemiBold();
                            });

                            if (order.WorkEntries.Any())
                            {
                                var index = 1;
                                foreach (var work in order.WorkEntries.OrderBy(x => x.CreatedAt))
                                {
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Text(index.ToString());
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Text(work.Description);
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8).AlignRight().Text(work.CreatedAt.ToString("dd.MM.yyyy"));
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8).AlignRight().Text($"{work.Price:N0} ₽");
                                    index++;
                                }
                            }
                            else
                            {
                                table.Cell().ColumnSpan(4).Padding(12).AlignCenter().Text("Работы не добавлены").FontColor(Colors.Grey.Medium);
                            }
                        });

                        column.Item().AlignRight().Width(220).Background(Colors.Green.Lighten5).Padding(16).Column(totalColumn =>
                        {
                            totalColumn.Spacing(6);
                            totalColumn.Item().Row(row =>
                            {
                                row.RelativeItem().Text("Итого к оплате").SemiBold();
                                row.RelativeItem().AlignRight().Text($"{total:N0} ₽").SemiBold().FontSize(16);
                            });
                            totalColumn.Item().Text("Оплата производится после завершения ремонта и согласования с клиентом.").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("ServiceCenter · счет сформирован автоматически · ");
                        text.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm")).FontColor(Colors.Grey.Darken1);
                    });
                });
            }).GeneratePdf();
        }
    }
}
