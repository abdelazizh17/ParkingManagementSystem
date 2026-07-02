using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ParkingManagementSystem.Models
{
    internal class Ticket
    {
        public Ticket(Guid id, string plateNumber, DateTime from, DateTime to, decimal price, bool isExtend, TicketContext ticketContext)
        {
            Id = id;
            PlateNumber = plateNumber;
            From = from;
            To = to;
            Price = price;
            IsExtend = isExtend;
            Context = ticketContext;
        }

        public Guid Id { get; private set; }
        public string PlateNumber { get; private set; }
        public DateTime From { get; private set; }
        public DateTime To { get; private set; }
        public decimal Price { get; private set; }
        public bool IsExtend { get; private set; }
        public TicketContext Context { get; private set; }

        public static Ticket Create(string plateNumber, DateTime from, DateTime to, decimal price, Guid siteId, string lat, string @long, Guid? tariffId)
        {
            var ticketContext = new TicketContext
            {
                SiteId = siteId,
                Lat = lat,
                Long = @long,
                TariffId = tariffId
            };

            return new Ticket(Guid.NewGuid(), plateNumber, from, to, price, false, ticketContext);
        }
        public Ticket Extend(DateTime newTo, decimal additionalPrice)
        {
            EnsureExtendable();

            return new Ticket(this.Id, this.PlateNumber, this.To, newTo, additionalPrice, true, this.Context);
        }

        private void EnsureExtendable()
        {
            if (!IsExtendable())
                throw new Exception("Sorry, this ticket cannot be extended.");
        }

        /// <summary>
        /// TODO: Implement method to check if the ticket is extendable
        /// </summary>
        /// <returns></returns>
        public bool IsExtendable()
        {
            var utcNow = DateTime.UtcNow;

            var gracePeriod = To.AddMinutes(10);

            return utcNow <= gracePeriod;

        }
    }
}
