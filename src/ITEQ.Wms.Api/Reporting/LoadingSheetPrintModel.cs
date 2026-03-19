using System;
using System.Collections.Generic;

namespace ITEQ.Wms.Api.Reporting
{
    public class LoadingSheetPrintModel
    {
        public string Company { get; set; } = "ITEQ SOLUTIONS LTD";
        public string Title { get; set; } = "LOADING SHEET";
        public string? LoadingSheetNo { get; set; }
        public DateTime DateCreated { get; set; }
        public string? Status { get; set; }
        public string? RouteCode { get; set; }
        public string? VehicleRef { get; set; }
        public string? VehiclePlate { get; set; }
        public string? DriverName { get; set; }
        public List<OrderRow> Orders { get; set; } = new();
        public List<PackageRow> Packages { get; set; } = new();
        public TotalsSection Totals { get; set; } = new();
    }

    public class OrderRow
    {
        public string? OrderNo { get; set; }
        public string? Customer { get; set; }
        public string? Destination { get; set; }
        public int Cartons { get; set; }
        public int TotalQty { get; set; }
        public decimal TotalWeight { get; set; }
    }

    public class PackageRow
    {
        public int RowNo { get; set; }
        public string? PackageNo { get; set; }
        public string? OrderNo { get; set; }
        public string? Customer { get; set; }
        public decimal CartonWeight { get; set; }
        public bool Loaded { get; set; }
        public DateTime? LoadedTime { get; set; }
    }

    public class TotalsSection
    {
        public int TotalOrders { get; set; }
        public int TotalPackages { get; set; }
        public int TotalQty { get; set; }
        public decimal TotalWeight { get; set; }
    }
}
