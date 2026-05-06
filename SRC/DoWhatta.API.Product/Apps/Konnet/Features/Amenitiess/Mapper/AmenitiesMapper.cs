using AutoMapper;
using DoWhatta.Platform.DTO.Features.Amenitiess.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Product.Apps.Konnet.Features.Amenitiess.Mapper
    {
        public class AmenitiesMapper : Profile
        {
            public AmenitiesMapper()
            {
                CreateMap<AddAmenitiesRequest, Amenities>();
                CreateMap<Amenities, AmenitiesResponse>();
            }
        }
    }