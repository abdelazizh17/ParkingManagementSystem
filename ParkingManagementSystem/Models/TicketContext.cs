using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ParkingManagementSystem.Models
{
    public class TicketContext
    {
        public Guid SiteId { get; set; }
        public string Lat { get; set; }
        public string Long { get; set; }
        public Guid? TariffId { get; set; }
    }
}
