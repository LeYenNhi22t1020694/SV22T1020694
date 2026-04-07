using System;

namespace SV22T1020694.BusinessLayers
{
    /// <summary>
    /// Lưu giữ các thông tin cấu hình sử dụng trong BussinessLayer.
    /// </summary>
    public static class Configuration
    {
        /// <summary>
        /// Chuỗi kết nối đến CSDL
        /// </summary>
        public static string ConnectionString { get; set; } = "";

        /// <summary>
        /// Khởi tạo cấu hình cho tầng Business (Sẽ được gọi từ tầng Web)
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối CSDL truyền từ Web sang</param>
        public static void Initialize(string connectionString)
        {
            // Gán chuỗi kết nối
            Configuration.ConnectionString = connectionString;

            // (Phần này nếu giảng viên yêu cầu cấu hình ApplicationContext thì bạn mở comment ra nhé)
            /*
            ApplicationContext.Configure(
                httpContextAccessor: new HttpContextAccessor(),
                webHostEnvironment: new WebHostEnvironment(),
                configuration: new ConfigurationBuilder().Build()
            );
            */
        }
    }
}