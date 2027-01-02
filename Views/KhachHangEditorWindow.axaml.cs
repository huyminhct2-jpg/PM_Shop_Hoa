using Avalonia.Controls;
using Avalonia.Interactivity;
using ShopHoa.Controls;
using ShopHoa.Models;
using Avalonia.Input;

namespace ShopHoa.Views;

/// <summary>
/// Form thêm / sửa khách hàng.
/// Chỉ dùng cho thêm mới và chỉnh sửa; xem chi tiết nằm ngay trong danh sách.
/// </summary>
public partial class KhachHangEditorWindow : Window
{
    // Đánh dấu form đã bị đóng (Hủy hoặc nút X) để không Close lần nữa sau khi await.
    private bool _daDongForm;

    public KhachHang Customer { get; }

    public bool IsEditMode { get; }

    public IReadOnlyList<NhomKhachHang> DanhSachNhom { get; }

    public NhomKhachHang? NhomKhachHangDaChon { get; set; }

    public string TieuDe =>
        IsEditMode
            ? "Sửa khách hàng"
            : "Thêm khách hàng";

    /// <summary>
    /// Kiểm tra trùng số điện thoại do nơi gọi cung cấp
    /// (form không truy cập database trực tiếp).
    /// Tham số: số điện thoại, id khách hàng hiện tại (0 = thêm mới).
    /// Trả về true nếu số đã tồn tại.
    /// </summary>
    public Func<string?, uint, Task<bool>>? TrungSoDienThoaiAsync { get; }

    public KhachHangEditorWindow(
     KhachHang? customer,
     IReadOnlyList<NhomKhachHang>? nhomKhachHangOptions,
     bool isEditMode,
     Func<string?, uint, Task<bool>>? trungSoDienThoaiAsync = null)
    {
        IsEditMode = isEditMode;
        TrungSoDienThoaiAsync = trungSoDienThoaiAsync;
        DanhSachNhom = nhomKhachHangOptions ?? Array.Empty<NhomKhachHang>();

        Customer = SaoChep(customer);

        NhomKhachHangDaChon =
            DanhSachNhom.FirstOrDefault(
                nhom => nhom.Id == Customer.NhomKhachHangId);

        // Gán dữ liệu trước khi dựng giao diện để các binding đọc đúng giá trị
        InitializeComponent();

        // ===== Tách số điện thoại khi sửa =====
        if (!string.IsNullOrWhiteSpace(Customer.SoDienThoai))
        {
            var cacSo = Customer.SoDienThoai
                .Split(new[] { " - ", "-" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Take(3)
                .ToArray();

            if (cacSo.Length > 0)
                this.FindControl<TextBox>("SoDienThoai1Box")!.Text = cacSo[0];

            if (cacSo.Length > 1)
            {
                this.FindControl<TextBox>("SoDienThoai2Box")!.Text = cacSo[1];
                this.FindControl<TextBox>("SoDienThoai2Box")!.IsVisible = true;
                _soLuongSoDienThoai = 2;
            }

            if (cacSo.Length > 2)
            {
                this.FindControl<TextBox>("SoDienThoai3Box")!.Text = cacSo[2];
                this.FindControl<TextBox>("SoDienThoai3Box")!.IsVisible = true;
                _soLuongSoDienThoai = 3;
                this.FindControl<Button>("BtnThemSo")!.IsEnabled = false;
            }
        }

        // ===== Công nợ cũ: chỉ nhập khi thêm khách hàng mới =====
        var panelCongNoCu = this.FindControl<StackPanel>("PanelCongNoCu");
        var congNoCuBox = this.FindControl<MoneyTextBox>("CongNoCuBox");
        if (panelCongNoCu is not null)
            panelCongNoCu.IsVisible = !IsEditMode;
        if (congNoCuBox is not null && !IsEditMode)
            congNoCuBox.Value = Customer.CongNoCu;

        // ===== Chọn loại địa chỉ =====
        if (!string.IsNullOrWhiteSpace(Customer.QuanHuyen))
        {
            this.FindControl<RadioButton>("RadioDiaChiCu")!.IsChecked = true;
            this.FindControl<StackPanel>("PanelQuanHuyen")!.IsVisible = true;
        }
        else
        {
            this.FindControl<RadioButton>("RadioDiaChiMoi")!.IsChecked = true;
        }

        Closed += (_, _) => _daDongForm = true;

        // ===== Gán tên khách hàng vào ô nhập (nếu có dữ liệu cũ) =====
        var tenBox = this.FindControl<TextBox>("TenKhachHangBox");
        if (tenBox is not null && !string.IsNullOrWhiteSpace(Customer.TenKhachHang))
        {
            tenBox.Text = Customer.TenKhachHang;
        }

        DataContext = this;
    }

    private static KhachHang SaoChep(KhachHang? customer)
    {
        if (customer is null)
        {
            return new KhachHang
            {
                Id = 0,
                MaKhachHang = "",
                TenKhachHang = "",
                LoaiKhachHang = "CA_NHAN",
                TrangThai = true,
                NgayTao = DateTime.Now
            };
        }

        return new KhachHang
        {
            Id = customer.Id,
            MaKhachHang = customer.MaKhachHang,
            TenKhachHang = customer.TenKhachHang,
            LoaiKhachHang = customer.LoaiKhachHang,
            SoDienThoai = customer.SoDienThoai,
            NgaySinh = customer.NgaySinh,
            GioiTinh = customer.GioiTinh,
            Email = customer.Email,
            DiaChi = customer.DiaChi,
            PhuongXa = customer.PhuongXa,
            QuanHuyen = customer.QuanHuyen,
            TinhThanh = customer.TinhThanh,
            NhomKhachHangId = customer.NhomKhachHangId,
            MaSoThue = customer.MaSoThue,
            TenNguoiMuaHoaDon = customer.TenNguoiMuaHoaDon,
            TenCongTy = customer.TenCongTy,
            DiaChiXuatHoaDon = customer.DiaChiXuatHoaDon,
            GhiChu = customer.GhiChu,
            CongNoCu = customer.CongNoCu,
            TrangThai = customer.TrangThai,
            NgayTao = customer.NgayTao,
            NgayCapNhat = customer.NgayCapNhat
        };
    }

    private void HienLoi(string message)
    {
        var loiMessage = this.FindControl<TextBlock>("LoiMessageTextBlock");

        if (loiMessage is not null)
            loiMessage.Text = message;
    }

    private async void OnSaveClicked(
    object? sender,
    RoutedEventArgs e)
    {
        HienLoi("");

        var loiMessage = this.FindControl<TextBlock>("LoiMessageTextBlock");
        var tenBox = this.FindControl<TextBox>("TenKhachHangBox");

        // ==============================
        // CHUẨN HÓA DỮ LIỆU CƠ BẢN
        // ==============================

        Customer.MaKhachHang = Customer.MaKhachHang?.Trim() ?? "";

        var TenKhachHangBox = this.FindControl<TextBox>("TenKhachHangBox");
        Customer.TenKhachHang = TenKhachHangBox?.Text?.Trim() ?? "";

        var so1 = this.FindControl<TextBox>("SoDienThoai1Box")?.Text?.Trim().Replace(" ", "");
        var so2 = this.FindControl<TextBox>("SoDienThoai2Box")?.Text?.Trim().Replace(" ", "");
        var so3 = this.FindControl<TextBox>("SoDienThoai3Box")?.Text?.Trim().Replace(" ", "");

        var danhSach = new List<string>();
        if (!string.IsNullOrWhiteSpace(so1)) danhSach.Add(so1);
        if (!string.IsNullOrWhiteSpace(so2)) danhSach.Add(so2);
        if (!string.IsNullOrWhiteSpace(so3)) danhSach.Add(so3);
        Customer.SoDienThoai = danhSach.Count > 0 ? string.Join(" - ", danhSach) : null;

        // ==============================
        // CÁC TRƯỜNG THÔNG TIN KHÁC
        // ==============================
        Customer.DiaChi = Customer.DiaChi?.Trim();
        Customer.PhuongXa = Customer.PhuongXa?.Trim();
        Customer.QuanHuyen = Customer.QuanHuyen?.Trim();
        Customer.TinhThanh = Customer.TinhThanh?.Trim();
        Customer.MaSoThue = Customer.MaSoThue?.Trim();
        Customer.TenNguoiMuaHoaDon = Customer.TenNguoiMuaHoaDon?.Trim();
        Customer.TenCongTy = Customer.TenCongTy?.Trim();
        Customer.DiaChiXuatHoaDon = Customer.DiaChiXuatHoaDon?.Trim();
        Customer.GhiChu = Customer.GhiChu?.Trim();
        Customer.NhomKhachHangId = NhomKhachHangDaChon?.Id;

        // ==============================
        // CÔNG NỢ CŨ (chỉ khi thêm mới)
        // ==============================
        if (!IsEditMode)
        {
            var congNoCuBox = this.FindControl<MoneyTextBox>("CongNoCuBox");
            if (congNoCuBox is not null)
            {
                congNoCuBox.CommitInput();
                if (congNoCuBox.Value < 0)
                {
                    HienLoi("Công nợ cũ không được âm.");
                    congNoCuBox.FocusInput();
                    return;
                }
                Customer.CongNoCu = congNoCuBox.Value;
            }
        }

        // ==============================
        // KIỂM TRA TÊN KHÁCH HÀNG
        // ==============================
        if (string.IsNullOrWhiteSpace(Customer.TenKhachHang))
        {
            HienLoi("Vui lòng nhập tên khách hàng.");
            tenBox?.Focus();
            return;
        }

        // ==============================
        // KIỂM TRA TRÙNG SỐ ĐIỆN THOẠI
        // ==============================
        if (TrungSoDienThoaiAsync is not null &&
            !string.IsNullOrWhiteSpace(Customer.SoDienThoai))
        {
            var nutLuu = this.FindControl<Button>("NutLuuButton");

            if (nutLuu is not null)
                nutLuu.IsEnabled = false;

            try
            {
                if (await TrungSoDienThoaiAsync(Customer.SoDienThoai, Customer.Id))
                {
                    HienLoi($"Số điện thoại {Customer.SoDienThoai} đã tồn tại. Vui lòng dùng số khác.");
                    this.FindControl<TextBox>("SoDienThoai1Box")?.Focus();
                    return;
                }
            }
            catch (Exception ex)
            {
                HienLoi("Không thể kiểm tra số điện thoại: " + ex.Message);
                return;
            }
            finally
            {
                if (nutLuu is not null)
                    nutLuu.IsEnabled = true;
            }
        }

        // ==============================
        // LƯU DỮ LIỆU
        // ==============================
        if (_daDongForm)
            return;

        if (!IsEditMode)
            Customer.NgayTao = DateTime.Now;

        Customer.NgayCapNhat = DateTime.Now;

        if (loiMessage is not null)
            loiMessage.Text = "";

        Close(true);
    }

    private void OnCancelClicked(
        object? sender,
        RoutedEventArgs e)
    {
        Close(false);
    }

    private int _soLuongSoDienThoai = 1;

    private void OnThemSoDienThoai(object? sender, RoutedEventArgs e)
    {
        if (_soLuongSoDienThoai >= 3) return;

        _soLuongSoDienThoai++;

        if (_soLuongSoDienThoai == 2)
        {
            this.FindControl<TextBox>("SoDienThoai2Box")!.IsVisible = true;
        }
        else if (_soLuongSoDienThoai == 3)
        {
            this.FindControl<TextBox>("SoDienThoai3Box")!.IsVisible = true;
            this.FindControl<Button>("BtnThemSo")!.IsEnabled = false; // hết chỗ thêm
        }
    }

    private void OnLoaiDiaChiChanged(object? sender, RoutedEventArgs e)
    {
        var panel = this.FindControl<StackPanel>("PanelQuanHuyen");
        if (panel is null) return;

        bool isDiaChiCu = this.FindControl<RadioButton>("RadioDiaChiCu")?.IsChecked == true;
        panel.IsVisible = isDiaChiCu;

        // Khi chuyển về địa chỉ mới thì xóa giá trị Quận/Huyện
        if (!isDiaChiCu)
            Customer.QuanHuyen = null;
    }

    // Khi đang gõ: Tự động cập nhật số lượng dạng X/10 tăng giảm theo ý muốn
    // Khi đang gõ: Tự động lọc chỉ lấy số, đồng thời cập nhật số lượng dạng X/10
    private void OnSoDienThoaiTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox box) return;

        // Chỉ lọc lấy các ký tự số
        var digits = new string(box.Text?.Where(char.IsDigit).ToArray() ?? Array.Empty<char>());

        // Nếu có ký tự chữ/ký tự lạ bị gõ vào, tự động loại bỏ ngay trên ô nhập
        if (digits != box.Text)
        {
            box.Text = digits;
            box.CaretIndex = digits.Length;
        }

        // Tìm TextBlock hiển thị thông báo (hint) tương ứng với ô SĐT đang gõ
        TextBlock? hintBox = null;
        if (box.Name == "SoDienThoai1Box") hintBox = this.FindControl<TextBlock>("Sdt1HintBox");
        else if (box.Name == "SoDienThoai2Box") hintBox = this.FindControl<TextBlock>("Sdt2HintBox");
        else if (box.Name == "SoDienThoai3Box") hintBox = this.FindControl<TextBlock>("Sdt3HintBox");

        if (hintBox is not null)
        {
            if (digits.Length == 0)
            {
                hintBox.Text = "";
            }
            else if (digits.Length == 10)
            {
                hintBox.Foreground = Avalonia.Media.Brush.Parse("#087F6E"); // Xanh hợp lệ chuẩn
                hintBox.Text = $"Đạt chuẩn 10 số (10/10)";
            }
            else if (digits.Length == 11)
            {
                hintBox.Foreground = Avalonia.Media.Brush.Parse("#D97706"); // Vàng ngoại lệ 11 số
                hintBox.Text = $"⚠️ Hơn 1 số so với chuẩn (11/10)";
            }
            else
            {
                // Các trường hợp khác (vd: 5/10, 3/10, 12/10...)
                hintBox.Foreground = Avalonia.Media.Brush.Parse("#98A2B3");
                hintBox.Text = $"({digits.Length}/10)";
            }
        }
    }
    // Khi rời ô (LostFocus): Cảnh báo nếu không đủ hoặc quá dài, nhưng VẪN CHO LƯU BÌNH THƯỜNG
    private void OnSoDienThoaiLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is not TextBox box) return;
        var digits = new string(box.Text?.Where(char.IsDigit).ToArray() ?? Array.Empty<char>());

        TextBlock? hintBox = null;
        if (box.Name == "SoDienThoai1Box") hintBox = this.FindControl<TextBlock>("Sdt1HintBox");
        else if (box.Name == "SoDienThoai2Box") hintBox = this.FindControl<TextBlock>("Sdt2HintBox");
        else if (box.Name == "SoDienThoai3Box") hintBox = this.FindControl<TextBlock>("Sdt3HintBox");

        if (hintBox is not null && digits.Length > 0)
        {
            if (digits.Length < 10)
            {
                hintBox.Foreground = Avalonia.Media.Brush.Parse("#E05252"); // Đỏ cảnh báo thiếu
                hintBox.Text = $"⚠️ Chưa đủ 10 số ({digits.Length}/10). Vẫn có thể lưu.";
            }
            else if (digits.Length > 11)
            {
                hintBox.Foreground = Avalonia.Media.Brush.Parse("#E05252"); // Đỏ cảnh báo thừa quá nhiều
                hintBox.Text = $"⚠️ Số dài hơn quy chuẩn ({digits.Length}/10). Vẫn có thể lưu.";
            }
        }
    }
}
