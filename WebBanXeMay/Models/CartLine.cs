namespace WebBanXeMay.Models
{
    public class CartLine
    {
        public int Id { get; set; }

        // FK -> Cart
        public int CartId { get; set; }
        public Cart? Cart { get; set; }

        // Sản phẩm + số lượng + snapshot giá
        public int MaSP { get; set; }
        public int SoLuong { get; set; }
        public decimal Gia { get; set; }   // lưu giá tại thời điểm thêm

        // (tuỳ chọn) cache tên/ảnh để hiển thị nhanh, tránh join khi render
        public string TenSP { get; set; } = "";
        public string? ImageUrl { get; set; }
    }
}
