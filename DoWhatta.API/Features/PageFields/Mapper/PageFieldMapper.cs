using AutoMapper;
using DoWhatta.Platform.DTO.Features.PageField;
using DoWhatta.Platform.DTO.Features.PageField.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.API.Features.PageFields.Mapper
{
    public class PageFieldMapper : Profile
    {
        public PageFieldMapper()
        {
            CreateMap<AddPageFieldRequest, PageField>();
            CreateMap<PageField, PageFieldResponse>();
        }
    }
}