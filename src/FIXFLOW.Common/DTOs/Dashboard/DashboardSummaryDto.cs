using System;
using System.Collections.Generic;
using System.Text;

namespace FIXFLOW.Common.DTOs.Dashboard
{
    public class ChartCountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class DashboardSummaryDto
    {
        public int TotalTickets { get; set; }
        public int OpenTickets { get; set; }
        public int InProgressTickets { get; set; }
        public int ResolvedTickets { get; set; }
        public int ClosedTickets { get; set; }
        public int OverdueTickets { get; set; }

        public int TotalAssets { get; set; }
        public int ActiveTechnicians { get; set; }

        public List<ChartCountItemDto> TicketsByCategory { get; set; } = new();
        public List<ChartCountItemDto> AssetsByCondition { get; set; } = new();
        public List<ChartCountItemDto> TechnicianActiveWorkload { get; set; } = new();
    }
}
