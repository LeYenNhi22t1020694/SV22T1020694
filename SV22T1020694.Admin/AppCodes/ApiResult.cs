using System.Text.Json.Serialization;

namespace SV22T1020694.Admin.AppCodes
{
    /// <summary>
    /// Kết quả trả về cho Ajax/API
    /// </summary>
    public class ApiResult
    {
        /// <summary>
        /// Mã kết quả: > 0 = thành công, 0 = thất bại
        /// JSON sẽ serialize thành "code" (chữ thường) do JsonPropertyName
        /// </summary>
        [JsonPropertyName("code")]
        public int Code { get; set; }

        /// <summary>
        /// Thông báo
        /// </summary>
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        /// <summary>
        /// Dữ liệu trả thêm (optional)
        /// </summary>
        [JsonPropertyName("data")]
        public object? Data { get; set; }

        /// <summary>
        /// Constructor mặc định
        /// </summary>
        public ApiResult()
        {
            Code = 0;
            Message = "";
            Data = null;
        }

        /// <summary>
        /// Constructor cơ bản
        /// </summary>
        public ApiResult(int code, string message)
        {
            Code = code;
            Message = message;
        }

        /// <summary>
        /// Constructor đầy đủ
        /// </summary>
        public ApiResult(int code, string message, object data)
        {
            Code = code;
            Message = message;
            Data = data;
        }
    }
}