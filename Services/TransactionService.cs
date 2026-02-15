using Microsoft.EntityFrameworkCore;
using VincoMobileApp.Data;
using VincoMobileApp.Models;
using ClosedXML.Excel;

namespace VincoMobileApp.Services
{
    public class TransactionService
    {
        private readonly AppDbContext _context;

        public TransactionService(AppDbContext context)
        {
            _context = context;
        }

        public async Task InitializeDatabaseAsync()
        {
            try
            {
                // One-time reset to align schema with new Tracking fields (Name_of_Project, etc.)
                bool hasReset = Microsoft.Maui.Storage.Preferences.Default.Get("DbSchemaReset_v2", false);
                if (!hasReset)
                {
                    await _context.Database.EnsureDeletedAsync();
                    Microsoft.Maui.Storage.Preferences.Default.Set("DbSchemaReset_v2", true);
                }

                // Ensure the database is created with the updated schema
                await _context.Database.EnsureCreatedAsync();
            }
            catch (Exception ex)
            {
                throw new Exception($"Database initialization error: {ex.Message}", ex);
            }
        }

        public async Task<List<Transaction>> GetAllTransactionsAsync()
        {
            return await _context.Transactions
                .OrderBy(t => t.TransactionDate)
                .ThenBy(t => t.Id)
                .ToListAsync();
        }

        public async Task<decimal> GetCurrentBalanceAsync()
        {
            var transactions = await _context.Transactions
                .Select(t => new { Credit = t.AmountCredit ?? 0, Debit = t.AmountDebit ?? 0 })
                .ToListAsync();

            return transactions.Sum(t => t.Credit) - transactions.Sum(t => t.Debit);
        }

        public async Task<Transaction?> GetTransactionByIdAsync(int id)
        {
            return await _context.Transactions.FindAsync(id);
        }

        public async Task<Transaction> AddTransactionAsync(Transaction transaction)
        {
            try
            {
                transaction.Created_Date = DateTime.Now;
                transaction.Updated_Date = DateTime.Now;
                transaction.Status = "Local";

                _context.Transactions.Add(transaction);
                await _context.SaveChangesAsync();

                // Recalculate all balances after adding
                await RecalculateBalancesAsync();

                return transaction;
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                throw new Exception($"Database error saving transaction: {innerMessage}", dbEx);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error saving transaction: {ex.Message}. Inner: {ex.InnerException?.Message}", ex);
            }
        }

        public async Task<Transaction> UpdateTransactionAsync(Transaction transaction)
        {
            try
            {
                transaction.Updated_Date = DateTime.Now;
                transaction.Status = "Modified";

                _context.Transactions.Update(transaction);
                await _context.SaveChangesAsync();

                // Recalculate all balances after updating
                await RecalculateBalancesAsync();

                return transaction;
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                throw new Exception($"Database error updating transaction: {innerMessage}", dbEx);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error updating transaction: {ex.Message}. Inner: {ex.InnerException?.Message}", ex);
            }
        }

        public async Task DeleteTransactionAsync(int id)
        {
            var transaction = await _context.Transactions.FindAsync(id);
            if (transaction != null)
            {
                _context.Transactions.Remove(transaction);
                await _context.SaveChangesAsync();

                // Recalculate all balances after deletion
                await RecalculateBalancesAsync();
            }
        }

        public async Task ClearAllTransactionsAsync()
        {
            _context.Transactions.RemoveRange(_context.Transactions);
            await _context.SaveChangesAsync();
        }

        public async Task RecalculateBalancesAsync()
        {
            var transactions = await _context.Transactions
                .OrderBy(t => t.TransactionDate)
                .ThenBy(t => t.Id)
                .ToListAsync();

            decimal runningBalance = 0;

            foreach (var transaction in transactions)
            {
                runningBalance += (transaction.AmountCredit ?? 0) - (transaction.AmountDebit ?? 0);
                transaction.Balance = runningBalance;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<string> ExportToExcelAsync(string filePath)
        {
            var transactions = await GetAllTransactionsAsync();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Transactions");

            // Add headers
            worksheet.Cell(1, 1).Value = "Date";
            worksheet.Cell(1, 2).Value = "Description";
            worksheet.Cell(1, 3).Value = "Particulars";
            worksheet.Cell(1, 4).Value = "Amount Debit";
            worksheet.Cell(1, 5).Value = "Amount Credit";
            worksheet.Cell(1, 6).Value = "Balance";

            // Style headers
            var headerRange = worksheet.Range(1, 1, 1, 6);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
            headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Add data
            int row = 2;
            foreach (var transaction in transactions)
            {
                worksheet.Cell(row, 1).Value = transaction.TransactionDate.ToString("yyyy-MM-dd");
                worksheet.Cell(row, 2).Value = transaction.Description;
                worksheet.Cell(row, 3).Value = transaction.Particulars ?? "";
                worksheet.Cell(row, 4).Value = transaction.AmountDebit ?? 0;
                worksheet.Cell(row, 5).Value = transaction.AmountCredit ?? 0;
                worksheet.Cell(row, 6).Value = transaction.Balance;

                // Format currency columns
                worksheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00";
                worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.00";

                // Align amounts to the right
                worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                worksheet.Cell(row, 5).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                worksheet.Cell(row, 6).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                row++;
            }

            // Auto-fit columns
            worksheet.Columns().AdjustToContents();

            // Save the file
            workbook.SaveAs(filePath);

            return filePath;
        }

        public async Task<List<Transaction>> SearchTransactionsAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return await GetAllTransactionsAsync();

            return await _context.Transactions
                .Where(t => t.Description.Contains(searchTerm) ||
                           (t.Particulars != null && t.Particulars.Contains(searchTerm)))
                .OrderBy(t => t.TransactionDate)
                .ThenBy(t => t.Id)
                .ToListAsync();
        }

        public async Task<List<Transaction>> GetTransactionsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Transactions
                .Where(t => t.TransactionDate >= startDate && t.TransactionDate <= endDate)
                .OrderBy(t => t.TransactionDate)
                .ThenBy(t => t.Id)
                .ToListAsync();
        }
    }
}
