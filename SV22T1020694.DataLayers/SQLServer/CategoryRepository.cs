using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020694.DataLayers.Interfaces;
using SV22T1020694.Models.Catalog;
using SV22T1020694.Models.Common;

namespace SV22T1020694.DataLayers.SQLServer
{
    public class CategoryRepository : IGenericRepository<Category>
    {
        private readonly string connectionString;

        public CategoryRepository(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public async Task<int> AddAsync(Category data)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                string sql = @"
                    INSERT INTO Categories(CategoryName, Description)
                    VALUES(@CategoryName, @Description);
                    SELECT SCOPE_IDENTITY();";

                return await connection.ExecuteScalarAsync<int>(sql, data);
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                string sql = "DELETE FROM Categories WHERE CategoryID = @id";
                int result = await connection.ExecuteAsync(sql, new { id });
                return result > 0;
            }
        }

        public async Task<Category?> GetAsync(int id)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                string sql = "SELECT * FROM Categories WHERE CategoryID = @id";
                return await connection.QueryFirstOrDefaultAsync<Category>(sql, new { id });
            }
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                string sql = @"SELECT COUNT(*) FROM Products WHERE CategoryID = @id";
                int count = await connection.ExecuteScalarAsync<int>(sql, new { id });
                return count > 0;
            }
        }

        public Task<bool> IsUsedAsync(object shipperID)
        {
            throw new NotImplementedException();
        }

        public async Task<PagedResult<Category>> ListAsync(PaginationSearchInput input)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                var result = new PagedResult<Category>();

                string countSql = @"SELECT COUNT(*) 
                                    FROM Categories
                                    WHERE CategoryName LIKE @search";

                string dataSql = @"SELECT *
                                   FROM Categories
                                   WHERE CategoryName LIKE @search
                                   ORDER BY CategoryName
                                   OFFSET @offset ROWS 
                                   FETCH NEXT @pagesize ROWS ONLY";

                var param = new
                {
                    search = $"%{input.SearchValue}%",
                    offset = (input.Page - 1) * input.PageSize,
                    pagesize = input.PageSize
                };

                // ✅ đúng với PagedResult
                result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, param);

                var data = await connection.QueryAsync<Category>(dataSql, param);

                result.DataItems = data.ToList();
                result.Page = input.Page;
                result.PageSize = input.PageSize;

                return result;
            }
        }

        public async Task<bool> UpdateAsync(Category data)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                string sql = @"UPDATE Categories
                               SET CategoryName = @CategoryName,
                                   Description = @Description
                               WHERE CategoryID = @CategoryID";

                int result = await connection.ExecuteAsync(sql, data);
                return result > 0;
            }
        }
    }
}