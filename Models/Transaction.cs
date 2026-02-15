using System.ComponentModel.DataAnnotations;

namespace VincoMobileApp.Models
{
    public class Transaction
    {
        [Key]
        public int Id { get; set; }

        public int? RemoteId { get; set; } // Link to Remote ID

        [Required]
        public DateTime TransactionDate { get; set; } = DateTime.Now;

        [Required]
        [MaxLength(200)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Particulars { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Name_of_Project { get; set; } = string.Empty;

        public static readonly string[] DescriptionOptions = new[]
        {
            "Direct material",
            "Direct labour",
            "Direct expenses",
            "InDirect material",
            "InDirect labour",
            "InDirect expenses",
            "Miscelaneous"
        };

        public decimal? AmountDebit { get; set; }

        public decimal? AmountCredit { get; set; }

        public decimal Balance { get; set; }

        public DateTime? Created_Date { get; set; } = DateTime.Now;

        public DateTime? Updated_Date { get; set; } = DateTime.Now;

        public DateTime? Deleted_Date { get; set; }

        [MaxLength(50)]
        public string? Status { get; set; }

        public string? Created_Info { get; set; }

        public string? Updated_Info { get; set; }

        public string? Deleted_Info { get; set; }
    }
}
