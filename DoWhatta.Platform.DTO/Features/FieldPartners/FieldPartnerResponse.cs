using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.FieldPartners.Models
    {
        public class FieldPartnerResponse : BaseModel
    {
            public int Id { get; set; }

    public string FullName { get; set; }

        public string MobileNumber { get; set; }

        public string? EmailAddress { get; set; }

        public DateTime DateOfBirth { get; set; }

        public string Gender { get; set; }

        public string CurrentAddress { get; set; }

        public string City { get; set; }

        public string Pincode { get; set; }

        public string VehicleType { get; set; }

        public string VehicleNumber { get; set; }

        public string DriversLicenseNumber { get; set; }

        public string ProfilePhoto { get; set; }

        public string AadharFront { get; set; }

        public string AadharBack { get; set; }

        public string DrivingLicense { get; set; }

        public string? PanCard { get; set; }

        /// <summary>Pending, Approved or Rejected.</summary>
        public string ApprovalStatus { get; set; } = "Approved";

        /// <summary>Standard or Trusted. Trusted partners' apartments are listed without waiting for an Admin.</summary>
        public string PartnerType { get; set; } = "Standard";

        public string? RCBook { get; set; }

        public string AccountHolderName { get; set; }

        public string BankName { get; set; }

        public string AccountNumber { get; set; }

        public string IFSCCode { get; set; }

        public string EmergencyContactNumber { get; set; }
        }
    }