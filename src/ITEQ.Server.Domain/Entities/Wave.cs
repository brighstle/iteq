using System;
using System.Collections.Generic;

namespace ITEQ.Server.Domain.Entities
{
    public class Reservation
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid SalesOrderId { get; set; }
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime Date { get; set; }
        public bool IsPicked { get; set; } = false;
    }

    public class Wave
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime Date { get; set; }
        public List<WavePick> Picks { get; set; } = new();
    }

    public class WavePick
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WaveId { get; set; }
        public Guid ReservationId { get; set; }
        public Guid BinId { get; set; }
        public int Quantity { get; set; }
        public bool IsShortPick { get; set; } = false;
    }
}
