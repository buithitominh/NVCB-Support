using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("USER_LOGIN")]
    public class UserLogin
    {
        [Key]
        [Column("USERNAME")]
        public string Username { get; set; } = null!;

        [Column("PASSSWORD")]
        public string Passsword { get; set; } = null!;   // lưu HASH

        [Column("PERMISSION")]
        public int Permission { get; set; }              // 1=Admin, 2=CB thường

        [Column("IsPasswordHashed")]
        public bool IsPasswordHashed { get; set; }
    }

    public class LoginVM
    {
        [Required(ErrorMessage = "Nhập tài khoản")]
        public string Username { get; set; } = null!;

        [Required(ErrorMessage = "Nhập mật khẩu")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        public string? ReturnUrl { get; set; }
        public bool RememberMe { get; set; } = true;
    }

    public class UserLoginFormVM
    {
        public string Username { get; set; } = null!;

        [Required(ErrorMessage = "Mật khẩu bắt buộc")]
        [DataType(DataType.Password)]
        public string? Passsword { get; set; }

        [Required]
        [Range(1, 2, ErrorMessage = "Quyền không hợp lệ")]
        public int Permission { get; set; }

        public bool IsEdit { get; set; } = false;
    }
}
