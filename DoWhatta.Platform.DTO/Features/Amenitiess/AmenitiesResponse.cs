    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.Amenitiess.Models
    {
        public class AmenitiesResponse : BaseModel
        {
            public int Id { get; set; }

    public string AmenityName { get; set; }

        public string Description { get; set; }
        }
    }