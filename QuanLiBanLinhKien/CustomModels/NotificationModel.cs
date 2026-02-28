using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLiBanLinhKien.CustomModels
{
    public class NotificationModel
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public DateTime CreatedAt { get; set; }
        public string LoaiThongBao { get; set; } = "ThongTin"; // ThongTin, CanhBao, LoiHong, KhuyenMai
        public string BieuTuong { get; set; } = "InformationOutline"; // Tên icon từ MaterialDesign
    }
}
