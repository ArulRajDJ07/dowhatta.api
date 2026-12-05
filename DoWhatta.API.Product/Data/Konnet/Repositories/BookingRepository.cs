using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.Data.Base;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Data.Konnet.Repositories;

public class BookingRepository(DoWhattaProductDBContext context)
    : BaseRepository<Booking>(context), IBookingRepository
{
}
