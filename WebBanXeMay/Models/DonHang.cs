using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebBanXeMay.Models
{
    public enum TrangThaiDonHang
    {
        ChoXacNhan = 0,
        DangXuLy = 1,
        DangGiao = 2,
        HoanTat = 3,
        DaHuy = 4
    }

    public class DonHang
    {
        [Key]
        public int MaDH { get; set; }

        // FK -> IdentityUser
        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime NgayDH { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TongTien { get; set; }

        public TrangThaiDonHang TrangThai { get; set; } = TrangThaiDonHang.ChoXacNhan;

        [StringLength(100)] public string? NguoiNhan { get; set; }
        [StringLength(20)] public string? Phone { get; set; }
        [StringLength(300)] public string? DiaChi { get; set; }

        public ICollection<ChiTietDH> ChiTietDHs { get; set; } = new List<ChiTietDH>();
    }
}
