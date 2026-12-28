using System.ComponentModel.DataAnnotations;
using DoWhatta.Platform.DTO.Model;

namespace DoWhatta.Platform.DTO.Features.FieldPartners.Models
{
    public class AddFieldPartnerRequest : BaseModel
    {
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

        /// <summary>File id of the PAN card (optional).</summary>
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