using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ITEQ.Wms.Api.Reporting;
using ITEQ.Wms.Infrastructure.Services;
using ITEQ.Wms.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuestPDF.Previewer;

namespace ITEQ.Wms.Api.Reporting
{
    public class LoadingSheetPdfGenerator
    {
        // No dependencies needed; kept for compatibility
        public LoadingSheetPdfGenerator() { }
        public byte[] Generate(LoadingSheetPrintModel model)
        {
            var document = new LoadingSheetDocument(model);
            return document.GeneratePdf();
        }
    }

    public class LoadingSheetDocument : IDocument
    {
        private readonly LoadingSheetPrintModel _model;
        public LoadingSheetDocument(LoadingSheetPrintModel model) => _model = model;

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Element(ComposeHeader);
                page.Content().Element(ComposeContent);
                page.Footer().Element(ComposeFooter);
            });
        }

        void ComposeHeader(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(_model.Company).Bold().FontSize(14);
                    col.Item().Text(_model.Title).Bold().FontSize(12);
                });
                row.ConstantItem(200).Column(col =>
                {
                    col.Item().Text($"Loading Sheet No: {_model.LoadingSheetNo}");
                    col.Item().Text($"Date Created: {_model.DateCreated:yyyy-MM-dd}");
                    col.Item().Text($"Status: {_model.Status}");
                    col.Item().Text($"Route: {_model.RouteCode}");
                    col.Item().Text($"Vehicle: {_model.VehicleRef} / {_model.VehiclePlate}");
                    col.Item().Text($"Driver: {_model.DriverName}");
                });
            });
            container.LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
        }

        void ComposeContent(IContainer container)
        {
            container.PaddingVertical(10).Column(col =>
            {
                col.Item().Text("Orders Summary").Bold().FontSize(11);
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(70); // Order No
                        cols.RelativeColumn(); // Customer
                        cols.RelativeColumn(); // Destination
                        cols.ConstantColumn(50); // Cartons
                        cols.ConstantColumn(50); // Total Qty
                        cols.ConstantColumn(60); // Total Weight
                    });
                    table.Header(header =>
                    {
                        header.Cell().Text("Order No").Bold();
                        header.Cell().Text("Customer").Bold();
                        header.Cell().Text("Destination").Bold();
                        header.Cell().Text("Cartons").Bold();
                        header.Cell().Text("Total Qty").Bold();
                        header.Cell().Text("Total Weight").Bold();
                    });
                    foreach (var o in _model.Orders)
                    {
                        table.Cell().Text(o.OrderNo);
                        table.Cell().Text(o.Customer);
                        table.Cell().Text(o.Destination);
                        table.Cell().Text(o.Cartons.ToString());
                        table.Cell().Text(o.TotalQty.ToString());
                        table.Cell().Text(o.TotalWeight.ToString("0.##"));
                    }
                });
                col.Item().PaddingTop(10).Text("Package/Carton List").Bold().FontSize(11);
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(30); // #
                        cols.ConstantColumn(90); // Package No
                        cols.ConstantColumn(70); // Order No
                        cols.RelativeColumn(); // Customer
                        cols.ConstantColumn(60); // Carton Weight
                        cols.ConstantColumn(50); // Loaded?
                        cols.ConstantColumn(70); // Loaded Time
                    });
                    table.Header(header =>
                    {
                        header.Cell().Text("#").Bold();
                        header.Cell().Text("Package No").Bold();
                        header.Cell().Text("Order No").Bold();
                        header.Cell().Text("Customer").Bold();
                        header.Cell().Text("Carton Weight").Bold();
                        header.Cell().Text("Loaded?").Bold();
                        header.Cell().Text("Loaded Time").Bold();
                    });
                    foreach (var p in _model.Packages)
                    {
                        table.Cell().Text(p.RowNo.ToString());
                        table.Cell().Text(p.PackageNo);
                        table.Cell().Text(p.OrderNo);
                        table.Cell().Text(p.Customer);
                        table.Cell().Text(p.CartonWeight.ToString("0.##"));
                        table.Cell().Text(p.Loaded ? "YES" : "NO");
                        table.Cell().Text(p.LoadedTime.HasValue ? p.LoadedTime.Value.ToString("yyyy-MM-dd HH:mm") : "");
                    }
                });
                col.Item().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text($"Total Orders: {_model.Totals.TotalOrders}");
                        c.Item().Text($"Total Packages: {_model.Totals.TotalPackages}");
                        c.Item().Text($"Total Qty: {_model.Totals.TotalQty}");
                        c.Item().Text($"Total Weight: {_model.Totals.TotalWeight:0.##}");
                    });
                });
                col.Item().PaddingTop(20).Row(row =>
                {
                    row.RelativeItem().Text("Prepared By: ___________  Date: _______");
                    row.RelativeItem().Text("Loaded By:   ___________  Date: _______");
                });
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text("Driver:      ___________  Date: _______");
                    row.RelativeItem().Text("Approved By: ___________  Date: _______");
                });
            });
        }

        void ComposeFooter(IContainer container)
        {
            container.AlignCenter().Text($"Page {{pageNumber}} of {{totalPages}}");
        }
    }
}
