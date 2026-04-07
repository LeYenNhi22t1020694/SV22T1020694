using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020694.DataLayers.Interfaces;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.Partner;

namespace SV22T1020694.DataLayers.SQLServer
{
    public class CustomerRepository : ICustomerRepository
    {
        private readonly string _connectionString;

        public CustomerRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Customer>> ListAsync(PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            string countSql = @"
                SELECT COUNT(*)
                FROM Customers
                WHERE (@SearchValue = N'' 
                    OR CustomerName LIKE @SearchValue 
                    OR ContactName LIKE @SearchValue)";

            string dataSql = @"
                SELECT 
                    CustomerID,
                    CustomerName,
                    ContactName,
                    Phone,
                    Email,
                    Address,
                    Province,
                    IsLocked
                FROM Customers
                WHERE (@SearchValue = N'' 
                    OR CustomerName LIKE @SearchValue 
                    OR ContactName LIKE @SearchValue)
                ORDER BY CustomerName
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var searchParam = string.IsNullOrWhiteSpace(input.SearchValue)
                ? ""
                : $"%{input.SearchValue}%";

            var param = new
            {
                SearchValue = searchParam,
                Offset = input.Offset,
                PageSize = input.PageSize
            };

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, param);
            var dataItems = (await connection.QueryAsync<Customer>(dataSql, param)).ToList();

            return new PagedResult<Customer>
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = dataItems
            };
        }

        public async Task<Customer?> GetAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            string sql = @"
                SELECT 
                    CustomerID,
                    CustomerName,
                    ContactName,
                    Phone,
                    Email,
                    Address,
                    Province,
                    IsLocked
                FROM Customers
                WHERE CustomerID = @CustomerID";

            return await connection.QueryFirstOrDefaultAsync<Customer>(sql, new { CustomerID = id });
        }

        public async Task<int> AddAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            string sql = @"
                INSERT INTO Customers
                (CustomerName, ContactName, Province, Address, Phone, Email, IsLocked)
                VALUES
                (@CustomerName, @ContactName, @Province, @Address, @Phone, @Email, @IsLocked);

                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Customer data)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            string sql = @"
                UPDATE Customers
                SET CustomerName = @CustomerName,
                    ContactName  = @ContactName,
                    Province     = @Province,
                    Address      = @Address,
                    Phone        = @Phone,
                    Email        = @Email,
                    IsLocked     = @IsLocked
                WHERE CustomerID = @CustomerID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            string sql = "DELETE FROM Customers WHERE CustomerID = @CustomerID";
            int rows = await connection.ExecuteAsync(sql, new { CustomerID = id });

            return rows > 0;
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            string sql = "SELECT COUNT(*) FROM Orders WHERE CustomerID = @CustomerID";
            int count = await connection.ExecuteScalarAsync<int>(sql, new { CustomerID = id });

            return count > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            string sql = @"
                SELECT COUNT(*)
                FROM Customers
                WHERE Email = @Email
                  AND (@CustomerID = 0 OR CustomerID <> @CustomerID)";

            int count = await connection.ExecuteScalarAsync<int>(sql, new
            {
                Email = email,
                CustomerID = id
            });

            return count == 0;
        }

        public Task<bool> IsUsedAsync(object shipperID)
        {
            throw new NotImplementedException();
        }
    }
}