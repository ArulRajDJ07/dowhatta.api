    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.EntityMasters.Models
    {
        public class EntityMasterResponse : BaseModel
        {
            public int Id { get; set; }

        public int ProductId { get; set; }

        public string EntityName { get; set; }

        public string Description { get; set; }

        public bool Status { get; set; }
        }
    }