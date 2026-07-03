using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ParkingManagementSystem.Abstractions;
using ParkingManagementSystem.Models;

namespace ParkingManagementSystem.Implementations
{
    internal class BookingService
    {
        private readonly IPaymentService _paymentService;
        private readonly IDataBase _database;
        public BookingService(IPaymentService paymentService, IDataBase database)
        {
            _paymentService = paymentService;
            _database = database;
        }

        public async Task<string> BookParkingAsync(string plateNumber, Guid siteId, DateTime from, DateTime to, string cardNumber)
        {

            var utcFrom = from.ToUniversalTime();
            var utcTo = to.ToUniversalTime();

            var site = GetSite(siteId);

            ValidateBooking(plateNumber, site.Id, utcFrom, utcTo);

            var tariff = GetTariff(site.Id);

            decimal amount = 0;

            if (tariff != null)
                amount = tariff.Calculate(TimeOnly.FromDateTime(utcFrom), TimeOnly.FromDateTime(utcTo));

            if (amount > 0)
            {
                var paymentResult = await _paymentService.ProcessPaymentAsync(cardNumber, amount);
                if (!paymentResult.IsSuccessful)
                {
                    throw new Exception("Payment failed. Booking cannot be completed.");
                }
            }

            var ticket = Ticket.Create(plateNumber, utcFrom, utcTo, amount, site, tariff?.Id);

            await _database.SaveTicket(ticket);

            return ticket.Id.ToString();
        }

        public async Task<Ticket> ExtendBookingAsync(string ticketId, DateTime newTo, string cardNumber)
        {
            var existingTicket = GetTicket(Guid.Parse(ticketId));

            var utcNewTo = newTo.ToUniversalTime();
            
            ValidateExtension(existingTicket, utcNewTo);

            var tariff = GetTariff(existingTicket.Site.Id);

            decimal additionalAmount = 0;

            if (tariff != null)
                additionalAmount = tariff.Calculate(TimeOnly.FromDateTime(existingTicket.To), TimeOnly.FromDateTime(utcNewTo));

            if (additionalAmount > 0)
            {
                var paymentResult = await _paymentService.ProcessPaymentAsync(cardNumber, additionalAmount);
                if (!paymentResult.IsSuccessful)
                {
                    throw new Exception("Payment failed. Booking cannot be completed.");
                }
            }

            var extendedTicket = existingTicket.Extend(utcNewTo, additionalAmount);
            await _database.SaveTicket(extendedTicket);
            return extendedTicket;

        }
        /// <summary>
        /// Validates the booking details
        /// </summary>
        /// <param name="plateNumber"></param>
        /// <param name="siteId"></param>
        /// <param name="from"></param>
        /// <param name="to"></param>
        private void ValidateBooking(string plateNumber, Guid siteId, DateTime from, DateTime to)
        {

            if (string.IsNullOrWhiteSpace(plateNumber))
                throw new ArgumentException("Invalid plate number.", nameof(plateNumber));
            if (from >= to)
                throw new ArgumentException("The 'From' date must be earlier than the 'To' date.");
            if (from < DateTime.UtcNow)
                throw new ArgumentException("The booking start date cannot be in the past.");
            if ((to - from).TotalHours > 24)
                throw new ArgumentException("You cannot issue a ticket for more than 24 hours.");

        }

        private void ValidateExtension(Ticket existingTicket, DateTime newTo)
        {
            if(existingTicket == null)
                throw new Exception("Ticket not found.");
            if (!existingTicket.IsExtendable())
                throw new Exception("this ticket cannot be extended.");
            if (newTo <= existingTicket.To)
                throw new ArgumentException("The new 'To' date must be later than the current 'To' date.");
        }

        private Tariff? GetTariff(Guid siteId)
        {
            return _database.GetTariffs(null).FirstOrDefault(t => t.Site.Id == siteId);
        }

        private Site GetSite(Guid siteId)
        {
            return _database.GetSites(null).FirstOrDefault(t => t.Id == siteId)
                ?? throw new Exception("Site not found for the specified site.");
        }

        private Ticket GetTicket(Guid ticketId)
        {
            return _database.GetTickets(null).FirstOrDefault(t => t.Id == ticketId)
                ?? throw new Exception("Ticket not found for the specified ID.");
        }

    }
}
