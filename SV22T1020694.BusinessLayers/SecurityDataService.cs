using SV22T1020694.DataLayers.Interfaces;
using SV22T1020694.DataLayers.SQLServer;
using SV22T1020694.Models.Security;

namespace SV22T1020694.BusinessLayers
{
    public enum UserTypes { Employee, Customer }

    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository employeeAccountDB;
        private static readonly IUserAccountRepository customerAccountDB;

        static SecurityDataService()
        {
            employeeAccountDB = new EmployeeAccountRepository(Configuration.ConnectionString);
            customerAccountDB = new CustomerAccountRepository(Configuration.ConnectionString);
        }

        // ===== DÙNG CHO LOGIN CHUNG =====
        public static async Task<UserAccount?> Authorize(UserTypes userType, string userName, string password)
        {
            if (userType == UserTypes.Employee)
                return await employeeAccountDB.AuthorizeAsync(userName, password);
            else
                return await customerAccountDB.AuthorizeAsync(userName, password);
        }

        // ===== DÙNG CHO ĐỔI MẬT KHẨU CHUNG =====
        public static async Task<bool> ChangePassword(UserTypes userType, string userName, string password)
        {
            if (userType == UserTypes.Employee)
                return await employeeAccountDB.ChangePasswordAsync(userName, password);
            else
                return await customerAccountDB.ChangePasswordAsync(userName, password);
        }

        // ===== THÊM THEO CODE THẦY =====
        public static async Task<UserAccount?> EmployeeAuthorizeAsync(string userName, string password)
        {
            return await employeeAccountDB.AuthorizeAsync(userName, password);
        }

        public static async Task<bool> ChangeEmployeePasswordAsync(string userName, string password)
        {
            return await employeeAccountDB.ChangePasswordAsync(userName, password);
        }
    }
}