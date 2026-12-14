using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{

    public enum SellerRequestStatus
    {
        [Display(Name = "În așteptare")]
        Pending = 0,
        [Display(Name = "Aprobată")]
        Approved = 1,
        [Display(Name = "Respinsă")]
        Rejected = 2
    }
}
