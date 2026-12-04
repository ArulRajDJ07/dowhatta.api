    using DoWhatta.Platform.DTO.Model;
    namespace DoWhatta.Platform.DTO.Features.Maintenances.Models
    {
        public class MaintenanceResponse : BaseModel
        {
            public int Id { get; set; }

    public string Name { get; set; }

        public string Description { get; set; }

        public bool status { get; set; }
        }
    }