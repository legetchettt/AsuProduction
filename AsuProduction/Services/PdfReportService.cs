using AsuProduction.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.IO;

namespace AsuProduction.Services
{
    public class PdfReportService
    {
        public string GenerateOrderPassport(Order order)
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;

            string fileName = $"Паспорт_{order.Number}_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
            var fontFamily = "Segoe UI";
            string filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                fileName);

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(11).FontFamily(fontFamily));

                    page.Header().Column(col =>
                    {
                        col.Item().AlignCenter().Text("ООО Профессионал")
                            .FontSize(14).Bold();
                        col.Item().AlignCenter().Text("ПАСПОРТ ИЗДЕЛИЯ")
                            .FontSize(18).Bold();
                        col.Item().AlignCenter().Text($"Заказ № {order.Number}")
                            .FontSize(13);
                        col.Item().LineHorizontal(1);
                        col.Item().Height(10);
                    });

                    page.Content().Column(col =>
                    {
                        // Основная информация
                        col.Item().Text("1. ОБЩИЕ СВЕДЕНИЯ").Bold().FontSize(12);
                        col.Item().Height(6);

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(1);
                                c.RelativeColumn(2);
                            });

                            void Row(string label, string value)
                            {
                                table.Cell().Padding(4).Background("#f3f0ec")
                                    .Text(label).Bold();
                                table.Cell().Padding(4).Border(1).BorderColor("#ddd")
                                    .Text(value);
                            }

                            Row("Номер заказа:", order.Number);
                            Row("Заказчик:", order.Customer);
                            Row("Тип оборудования:", order.EquipmentType);
                            Row("Модель машины:", order.MachineModel);
                            Row("Дата создания:", order.CreatedDate.ToString("dd.MM.yyyy"));
                            Row("Срок сдачи:", order.DeliveryDate.ToString("dd.MM.yyyy"));
                            Row("Статус:", order.Status);
                            Row("Примечания:", order.Notes ?? "—");
                        });

                        col.Item().Height(16);

                        // Материалы
                        col.Item().Text("2. СПЕЦИФИКАЦИЯ МАТЕРИАЛОВ").Bold().FontSize(12);
                        col.Item().Height(6);

                        if (order.Materials != null && order.Materials.Count > 0)
                        {
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.ConstantColumn(30);
                                    c.RelativeColumn(3);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(1);
                                    c.RelativeColumn(1);
                                });

                                // Заголовок
                                void HeaderCell(string text)
                                    => table.Cell().Background("#01696f").Padding(5)
                                        .Text(text).FontColor("#ffffff").Bold();

                                HeaderCell("№");
                                HeaderCell("Материал");
                                HeaderCell("Марка стали");
                                HeaderCell("Кол-во");
                                HeaderCell("Ед.");

                                int i = 1;
                                foreach (var mat in order.Materials)
                                {
                                    string bg = i % 2 == 0 ? "#f9f8f5" : "#ffffff";
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(i.ToString());
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(mat.MaterialName);
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(mat.SteelGrade);
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(mat.Quantity.ToString("F2"));
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(mat.Unit);
                                    i++;
                                }
                            });
                        }
                        else
                        {
                            col.Item().Text("Материалы не добавлены").Italic()
                                .FontColor("#999999");
                        }

                        col.Item().Height(16);

                        // Операции
                        col.Item().Text("3. ТЕХНОЛОГИЧЕСКИЙ МАРШРУТ").Bold().FontSize(12);
                        col.Item().Height(6);

                        if (order.Tasks != null && order.Tasks.Count > 0)
                        {
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(c =>
                                {
                                    c.ConstantColumn(30);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(2);
                                    c.RelativeColumn(1);
                                    c.RelativeColumn(1);
                                    c.RelativeColumn(1);
                                });

                                void HeaderCell(string text)
                                    => table.Cell().Background("#01696f").Padding(5)
                                        .Text(text).FontColor("#ffffff").Bold();

                                HeaderCell("№");
                                HeaderCell("Операция");
                                HeaderCell("Рабочий центр");
                                HeaderCell("Норм/ч");
                                HeaderCell("Исполнитель");
                                HeaderCell("Статус");

                                int i = 1;
                                foreach (var task in order.Tasks)
                                {
                                    string bg = i % 2 == 0 ? "#f9f8f5" : "#ffffff";
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(i.ToString());
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(task.OperationName);
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(task.WorkCenter);
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(task.NormHours.ToString("F1"));
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(task.AssignedWorker ?? "—");
                                    table.Cell().Background(bg).Padding(4)
                                        .Text(task.Status);
                                    i++;
                                }
                            });
                        }
                        else
                        {
                            col.Item().Text("Операции не добавлены").Italic()
                                .FontColor("#999999");
                        }

                        col.Item().Height(20);

                        // Подписи
                        col.Item().Text("4. ПОДПИСИ").Bold().FontSize(12);
                        col.Item().Height(10);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });

                            table.Cell().Padding(8).BorderBottom(1).BorderColor("#999")
                                .Text("Мастер: ___________");
                            table.Cell().Padding(8).BorderBottom(1).BorderColor("#999")
                                .Text("ОТК: ___________");
                            table.Cell().Padding(8).BorderBottom(1).BorderColor("#999")
                                .Text("Дата: ___________");
                        });
                    });

                    page.Footer().AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Сформировано: ");
                            x.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                            x.Span(" | АСУ Производственными Процессами — ООО Профессионал");
                        });
                });
            }).GeneratePdf(filePath);

            return filePath;
        }
    }
}