using System.ComponentModel.DataAnnotations;

namespace WebBanXeMay.Areas.Admin.ViewModels
{
    // Lớp này chứa TOÀN BỘ thông tin cần thiết cho trang Details của đơn hàng
    public class OrderDetailViewModel
    {
        public int OrderId { get; set; }
        public string CustomerName { get; set; } = "N/A"; // Giá trị mặc định an toàn
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = string.Empty;

        // Thông tin giao hàng
        public string ShippingRecipient { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public string ShippingPhone { get; set; } = string.Empty;

        // Danh sách các sản phẩm
        public List<OrderItemViewModel> Items { get; set; } = new List<OrderItemViewModel>();

        public decimal TotalAmount { get; set; }
    }
}