using AutoMapper;
using DoWhatta.Platform.DTO.Features.User.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.User.Mapper
{
    public class UserMapper : Profile
    {
        public UserMapper()
        {
            CreateMap<AddUserRequest, UserDetail>();
            // Never send the stored password back to the client (create, update and get-all all map through here).
            // The property stays on UserResponse for now so clients that deserialize it don't break; it is always null.
            CreateMap<UserDetail, UserResponse>()
                .ForMember(d => d.Password, o => o.Ignore());
        }
    }
}