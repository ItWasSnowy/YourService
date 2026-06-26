using ClosedXML.Excel;
using YourService.Models;

namespace YourService.Helpers
{
    public static class ExcelReportGenerator
    {
        public static byte[] GenerateOrdersReport(List<RepairOrder> orders)
        {
            using var workbook = new XLWorkbook();

            var ordersSheet = workbook.Worksheets.Add("Заказы");
            ordersSheet.Cell(1, 1).Value = "№ заказа";
            ordersSheet.Cell(1, 2).Value = "Статус";
            ordersSheet.Cell(1, 3).Value = "Клиент";
            ordersSheet.Cell(1, 4).Value = "Email клиента";
            ordersSheet.Cell(1, 5).Value = "Телефон";
            ordersSheet.Cell(1, 6).Value = "Устройство";
            ordersSheet.Cell(1, 7).Value = "Серийный номер";
            ordersSheet.Cell(1, 8).Value = "Описание проблемы";
            ordersSheet.Cell(1, 9).Value = "Мастер";
            ordersSheet.Cell(1, 10).Value = "Специализация";
            ordersSheet.Cell(1, 11).Value = "Кол-во работ";
            ordersSheet.Cell(1, 12).Value = "Сумма работ";
            ordersSheet.Cell(1, 13).Value = "Создан";
            ordersSheet.Cell(1, 14).Value = "Обновлен";

            var orderRow = 2;
            foreach (var order in orders.OrderByDescending(x => x.CreatedAt))
            {
                ordersSheet.Cell(orderRow, 1).Value = order.Id;
                ordersSheet.Cell(orderRow, 2).Value = StatusHelper.GetDisplayName(order.Status);
                ordersSheet.Cell(orderRow, 3).Value = order.Client.User.FullName;
                ordersSheet.Cell(orderRow, 4).Value = order.Client.User.Email;
                ordersSheet.Cell(orderRow, 5).Value = order.Client.Phone;
                ordersSheet.Cell(orderRow, 6).Value = order.DeviceModel;
                ordersSheet.Cell(orderRow, 7).Value = order.DeviceSerial;
                ordersSheet.Cell(orderRow, 8).Value = order.ProblemDescription;
                ordersSheet.Cell(orderRow, 9).Value = order.Master?.User.FullName ?? "Не назначен";
                ordersSheet.Cell(orderRow, 10).Value = order.Master?.Specialization ?? "—";
                ordersSheet.Cell(orderRow, 11).Value = order.WorkEntries.Count;
                ordersSheet.Cell(orderRow, 12).Value = order.WorkEntries.Sum(w => w.Price);
                ordersSheet.Cell(orderRow, 13).Value = order.CreatedAt;
                ordersSheet.Cell(orderRow, 14).Value = order.UpdatedAt;
                orderRow++;
            }

            var worksSheet = workbook.Worksheets.Add("Работы");
            worksSheet.Cell(1, 1).Value = "№ заказа";
            worksSheet.Cell(1, 2).Value = "Клиент";
            worksSheet.Cell(1, 3).Value = "Мастер";
            worksSheet.Cell(1, 4).Value = "Устройство";
            worksSheet.Cell(1, 5).Value = "Описание работы";
            worksSheet.Cell(1, 6).Value = "Стоимость";
            worksSheet.Cell(1, 7).Value = "Дата добавления";

            var workRow = 2;
            foreach (var order in orders.OrderByDescending(x => x.CreatedAt))
            {
                foreach (var work in order.WorkEntries.OrderBy(x => x.CreatedAt))
                {
                    worksSheet.Cell(workRow, 1).Value = order.Id;
                    worksSheet.Cell(workRow, 2).Value = order.Client.User.FullName;
                    worksSheet.Cell(workRow, 3).Value = order.Master?.User.FullName ?? "Не назначен";
                    worksSheet.Cell(workRow, 4).Value = order.DeviceModel;
                    worksSheet.Cell(workRow, 5).Value = work.Description;
                    worksSheet.Cell(workRow, 6).Value = work.Price;
                    worksSheet.Cell(workRow, 7).Value = work.CreatedAt;
                    workRow++;
                }
            }

            var summarySheet = workbook.Worksheets.Add("Сводка");
            summarySheet.Cell(1, 1).Value = "Показатель";
            summarySheet.Cell(1, 2).Value = "Значение";
            summarySheet.Cell(2, 1).Value = "Всего заказов";
            summarySheet.Cell(2, 2).Value = orders.Count;
            summarySheet.Cell(3, 1).Value = "Завершенные/выданные";
            summarySheet.Cell(3, 2).Value = orders.Count(o => o.Status == RepairStatus.Completed || o.Status == RepairStatus.Issued);
            summarySheet.Cell(4, 1).Value = "Сумма всех работ";
            summarySheet.Cell(4, 2).Value = orders.SelectMany(o => o.WorkEntries).Sum(w => w.Price);
            summarySheet.Cell(5, 1).Value = "Заказов без мастера";
            summarySheet.Cell(5, 2).Value = orders.Count(o => !o.MasterId.HasValue);

            var mastersStartRow = 7;
            summarySheet.Cell(mastersStartRow, 1).Value = "Мастер";
            summarySheet.Cell(mastersStartRow, 2).Value = "Заказов";
            summarySheet.Cell(mastersStartRow, 3).Value = "Сумма работ";

            var masterGroups = orders
                .GroupBy(o => o.Master?.User.FullName ?? "Не назначен")
                .OrderBy(g => g.Key)
                .ToList();

            var masterRow = mastersStartRow + 1;
            foreach (var group in masterGroups)
            {
                summarySheet.Cell(masterRow, 1).Value = group.Key;
                summarySheet.Cell(masterRow, 2).Value = group.Count();
                summarySheet.Cell(masterRow, 3).Value = group.SelectMany(x => x.WorkEntries).Sum(x => x.Price);
                masterRow++;
            }

            foreach (var sheet in workbook.Worksheets)
            {
                var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 1;
                var header = sheet.Range(1, 1, 1, lastColumn);
                header.Style.Font.Bold = true;
                header.Style.Fill.BackgroundColor = XLColor.FromHtml("#E0E7FF");
                header.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
                sheet.Columns().AdjustToContents();
            }

            ordersSheet.Column(12).Style.NumberFormat.Format = "#,##0.00 [$₽-419]";
            worksSheet.Column(6).Style.NumberFormat.Format = "#,##0.00 [$₽-419]";
            summarySheet.Column(2).Style.NumberFormat.Format = "#,##0.00";
            summarySheet.Column(3).Style.NumberFormat.Format = "#,##0.00 [$₽-419]";
            ordersSheet.Columns(13, 14).Style.DateFormat.Format = "dd.MM.yyyy HH:mm";
            worksSheet.Column(7).Style.DateFormat.Format = "dd.MM.yyyy HH:mm";

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
    }
}
