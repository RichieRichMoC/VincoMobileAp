using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using VincoMobileApp.Data;
using VincoMobileApp.Models;
using Microsoft.Maui.Networking;

namespace VincoMobileApp.Services
{
    public interface ISyncService
    {
        Task<(int pushed, int pulled)> SyncAsync();
    }

    public class SyncService : ISyncService
    {
        private readonly AppDbContext _localContext;
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://richmondaddo-001-site6.ltempurl.com/api/APIs/";

        public SyncService(AppDbContext localContext, HttpClient httpClient)
        {
            _localContext = localContext;
            _httpClient = httpClient;
        }

        public async Task<(int pushed, int pulled)> SyncAsync()
        {
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            {
                throw new Exception("No internet connection available for synchronization.");
            }

            int pushed = await PushLocalToRemoteAsync();
            int pulled = await PullRemoteToLocalAsync();

            return (pushed, pulled);
        }

        private async Task<int> PushLocalToRemoteAsync()
        {
            var localChanges = await _localContext.Transactions
                .Where(t => t.Status == "Local" || t.Status == "Modified")
                .ToListAsync();

            if (!localChanges.Any()) return 0;

            var syncList = localChanges.Select(t => new SyncTransaction
            {
                Id = t.RemoteId,
                TransactionDate = t.TransactionDate,
                Description = t.Description,
                Particulars = t.Particulars,
                Name_of_Project = t.Name_of_Project,
                AmountDebit = t.AmountDebit,
                AmountCredit = t.AmountCredit,
                Balance = t.Balance,
                Created_Date = t.Created_Date,
                Updated_Date = t.Updated_Date,
                Created_Info = t.Created_Info ?? "From Mobile App",
                Updated_Info = t.Updated_Info ?? "Updated from Mobile App"
            }).ToList();

            var response = await _httpClient.PostAsJsonAsync($"{BaseUrl}Push", syncList);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<SyncResponse>();
                if (result != null)
                {
                    // Map back the remote IDs and update status
                    foreach (var localItem in localChanges)
                    {
                        var remoteItem = result.Transactions.FirstOrDefault(rt => 
                            rt.TransactionDate == localItem.TransactionDate && 
                            rt.Description == localItem.Description &&
                            rt.Balance == localItem.Balance);

                        if (remoteItem != null)
                        {
                            localItem.RemoteId = remoteItem.Id;
                            localItem.Status = "Synced";
                        }
                    }
                    await _localContext.SaveChangesAsync();
                    return result.Pushed;
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Push failed: {error}");
            }

            return 0;
        }

        private async Task<int> PullRemoteToLocalAsync()
        {
            var lastSyncDate = await _localContext.Transactions
                .MaxAsync(t => (DateTime?)t.Updated_Date) ?? DateTime.MinValue;

            var response = await _httpClient.GetAsync($"{BaseUrl}Pull?lastSync={lastSyncDate:O}");
            
            if (response.IsSuccessStatusCode)
            {
                var remoteTransactions = await response.Content.ReadFromJsonAsync<List<SyncTransaction>>();
                if (remoteTransactions != null && remoteTransactions.Any())
                {
                    int count = 0;
                    foreach (var remote in remoteTransactions)
                    {
                        var localTransaction = await _localContext.Transactions
                            .FirstOrDefaultAsync(t => t.RemoteId == remote.Id);

                        if (localTransaction == null)
                        {
                            localTransaction = new Transaction { RemoteId = remote.Id };
                            _localContext.Transactions.Add(localTransaction);
                        }

                        localTransaction.TransactionDate = remote.TransactionDate;
                        localTransaction.Description = remote.Description;
                        localTransaction.Particulars = remote.Particulars;
                        localTransaction.Name_of_Project = remote.Name_of_Project;
                        localTransaction.AmountDebit = remote.AmountDebit;
                        localTransaction.AmountCredit = remote.AmountCredit;
                        localTransaction.Balance = remote.Balance;
                        localTransaction.Created_Date = remote.Created_Date;
                        localTransaction.Updated_Date = remote.Updated_Date;
                        localTransaction.Status = "Synced";
                        count++;
                    }

                    await _localContext.SaveChangesAsync();
                    return count;
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Pull failed: {error}");
            }

            return 0;
        }

        private class SyncResponse
        {
            public int Pushed { get; set; }
            public List<SyncTransaction> Transactions { get; set; } = new();
        }
    }
}

