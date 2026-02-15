namespace VincoMobileApp.Models
{
    public class SyncTransaction
    {
        public int? Id { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Particulars { get; set; } = string.Empty;
        public string Name_of_Project { get; set; } = string.Empty;
        public decimal? AmountDebit { get; set; }
        public decimal? AmountCredit { get; set; }
        public decimal Balance { get; set; }
        public DateTime? Created_Date { get; set; }
        public DateTime? Updated_Date { get; set; }
        public string Status { get; set; } = "Synced";
        public string Created_Info { get; set; } = string.Empty;
        public string Updated_Info { get; set; } = string.Empty;
    }
}
