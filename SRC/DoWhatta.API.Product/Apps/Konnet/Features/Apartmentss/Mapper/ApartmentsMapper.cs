using AutoMapper;
using DoWhatta.Platform.DTO.Features.Apartmentss.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Apartmentss.Mapper
    {
        public class ApartmentsMapper : Profile
        {
            public ApartmentsMapper()
            {
                CreateMap<AddApartmentsRequest, Apartments>();
                CreateMap<Apartments, ApartmentsResponse>();
            }
        }
    }