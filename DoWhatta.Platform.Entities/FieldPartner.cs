    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;

namespace DoWhatta.Platform.Entities
{
    public class FieldPartner : BaseEntity, ISoftDeletable, IOrganizationScoped
    {
        public bool IsDeleted { get; set; }
        public int OrganizationId { get; set; }

        [Key]
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required]
        public string MobileNumber { get; set; }


        public string? EmailAddress { get; set; }

        [Required]
        public DateTime DateOfBirth { get; set; }

        [Required]
        public string Gender { get; set; }

        [Required]
        public string CurrentAddress { get; set; }

        [Required]
        public string City { get; set; }

        [Required]
        public string Pincode { get; set; }

        [Required]
        public string VehicleType { get; set; }

        [Required]
        public string VehicleNumber { get; set; }

        [Required]
        public string DriversLicenseNumber { get; set; }

        [Required]
        public string ProfilePhoto { get; set; }

        [Required]
        public string AadharFront { get; set; }

        [Required]
        public string AadharBack { get; set; }

        [Required]
        public string DrivingLicense { get; set; }

        /// <summary>
        /// Pending (self-registered, waiting for an Admin), Approved or Rejected. Set only by the Admin approve and reject
        /// endpoints (and Approved for partners an Admin adds); a partner cannot change it through PATCH me.
        /// </summary>
        [MaxLength(20)]
        public string ApprovalStatus { get; set; } = ApprovalStatuses.Pending;

        /// <summary>
        /// Standard (default) or Trusted, see <see cref="PartnerTypes"/>. Set only by the Admin partner-type endpoint; a partner
        /// cannot change it through PATCH me.
        /// </summary>
        [MaxLength(20)]
        public string PartnerType { get; set; } = PartnerTypes.Standard;

        /// <summary>File id (see api/product/files) of the PAN card. Optional: partners registered before it was asked for have none.</summary>
        [MaxLength(500)]
        public string? PanCard { get; set; }


        public string? RCBook { get; set; }

        [Required]
        public string AccountHolderName { get; set; }

        [Required]
        public string BankName { get; set; }

        [Required]
        public string AccountNumber { get; set; }

        [Required]
        public string IFSCCode { get; set; }

        [Required]
        public string EmergencyContactNumber { get; set; }
    }
}