using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class PickTask
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WavePickId { get; set; }
        public Guid UserId { get; set; }
        public DateTime Started { get; set; }
        public DateTime? Completed { get; set; }
        public bool IsShortPick { get; set; } = false;
    }

    public class PackTask
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PickTaskId { get; set; }
        public Guid UserId { get; set; }
        public DateTime Started { get; set; }
        public DateTime? Completed { get; set; }
        public string? PackageLabel { get; set; }
    }

    public class Dispatch
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PackTaskId { get; set; }
        public Guid CarrierId { get; set; }
        public DateTime Dispatched { get; set; }
        public string? TrackingNumber { get; set; }
    }

    public class PickPackDispatch
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid LoadingSheetId { get; set; }
        public Guid PickTaskId { get; set; }
        public Guid PackTaskId { get; set; }
        public Guid DispatchId { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Pending";
    }
}
