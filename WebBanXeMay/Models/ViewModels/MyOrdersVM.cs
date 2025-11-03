namespace WebBanXeMay.Models.ViewModels
{
    public class MyOrderListItem
    {
        public int MaDH { get; set; }
        public DateTime NgayDH { get; set; }
        public TrangThaiDonHang TrangThai { get; set; }
        public decimal TongTien { get; set; }
        public int SoMatHang { get; set; }
        public List<MyOrderPreviewItem> PreviewItems { get; set; } = new();
    }
    public class MyOrderPreviewItem
    {
        public string TenSP { get; set; } = "";
        public int SoLuong { get; set; }
        public string ImageUrl { get; set; } = "";
    }

    public class MyOrderDetailsVM
    {
        public int MaDH { get; set; }
        public DateTime NgayDH { get; set; }
        public TrangThaiDonHang TrangThai { get; set; }
        public decimal TongTien { get; set; }
        public string? NguoiNhan { get; set; }
        public string? Phone { get; set; }
        public string? DiaChi { get; set; }
        public List<MyOrderDetailsItem> Items { get; set; } = new();
    }
    public class MyOrderDetailsItem
    {
        public string TenSP { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public decimal Gia { get; set; }
        public int SoLuong { get; set; }
        public decimal ThanhTien => Gia * SoLuong;
    }
}
