    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.FieldControls.Models
    {
        public class FieldControlResponse : BaseModel
        {
            public int Id { get; set; }

    public string Name { get; set; }

        public string? Icon { get; set; }

        public int Type { get; set; }

        public bool status { get; set; }
        }
    }