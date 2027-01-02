using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Dapper;
using MySqlConnector;
using ShopHoa.Controls;
using ShopHoa.Models;
using ShopHoa.Services;
using ShopHoa.Views;

namespace ShopHoa.Tests;

internal static class CustomerOpeningDebtVerifier
{
    public static async Task<int> RunAsync()
    {
        if (Application.Current is null)
        {
            AppBuilder.Configure<App>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                .SetupWithoutStarting();
        }

        var previousUser = Session.CurrentUser;
        Session.SetCurrentUser(new NguoiDung
        {
            Id = 1,
            TenDangNhap = "kiem-thu",
            HoTen = "Kiểm thử công nợ cũ",
            ChiNhanhId = 1,
            MaVaiTro = Quyen.QuanTri
        });

        try
        {
            KiemTraGiaoDien();
        }
        catch (Exception ex)
        {
            Console.WriteLine("[FAIL] " + ex.Message);
            return 1;
        }

        // Phần DB chạy trên thread pool để không vướng SynchronizationContext của Avalonia.
        var ketQuaDb = await Task.Run(KiemTraDatabaseAsync).ConfigureAwait(false);
        if (previousUser is not null)
            Session.SetCurrentUser(previousUser);
        return ketQuaDb;
    }

    private static void KiemTraGiaoDien()
    {
        // Form thêm mới có ô Công nợ cũ; form sửa thì ẩn.
        var addWin = new KhachHangEditorWindow(null, null, false);
        Dispatcher.UIThread.RunJobs();
        var panelAdd = addWin.FindControl<StackPanel>("PanelCongNoCu");
        var moneyAdd = addWin.FindControl<MoneyTextBox>("CongNoCuBox");
        if (panelAdd is null || moneyAdd is null || !panelAdd.IsVisible)
            throw new Exception("Form thêm khách hàng thiếu ô Công nợ cũ hoặc đang ẩn.");
        Console.WriteLine("[PASS] Form thêm khách hàng hiện ô Công nợ cũ.");

        var editWin = new KhachHangEditorWindow(
            new KhachHang { Id = 1, MaKhachHang = "KH9999", TenKhachHang = "Sửa thử" }, null, true);
        Dispatcher.UIThread.RunJobs();
        var panelEdit = editWin.FindControl<StackPanel>("PanelCongNoCu");
        if (panelEdit is null || panelEdit.IsVisible)
            throw new Exception("Form sửa khách hàng phải ẩn ô Công nợ cũ.");
        Console.WriteLine("[PASS] Form sửa khách hàng ẩn ô Công nợ cũ.");
        editWin.Close();

        // Nhập tên + công nợ cũ rồi bấm Lưu: Customer.CongNoCu phải nhận giá trị.
        addWin.FindControl<TextBox>("TenKhachHangBox")!.Text = "Khách kiểm thử công nợ cũ";
        moneyAdd.Value = 350000m;
        moneyAdd.CommitInput();
        addWin.FindControl<Button>("NutLuuButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        if (addWin.Customer.CongNoCu != 350000m)
            throw new Exception($"Customer.CongNoCu không nhận giá trị, thực tế: {addWin.Customer.CongNoCu}.");
        Console.WriteLine("[PASS] Bấm Lưu, Customer.CongNoCu = 350000.");
    }

    private static async Task<int> KiemTraDatabaseAsync()
    {
        try
        {
            var db = new DatabaseService();
            var config = new DatabaseConfigService().Load();
            var csb = new MySqlConnectionStringBuilder
            {
                Server = config.Server,
                Port = (uint)config.Port,
                Database = config.Database,
                UserID = config.User,
                Password = config.Password,
                SslMode = MySqlSslMode.None,
                CharacterSet = "utf8mb4"
            };
            await using var conn = new MySqlConnection(csb.ConnectionString);
            await conn.OpenAsync();

            var suffix = Guid.NewGuid().ToString("N")[..6];
            var code = await db.TaoMaKhachHangMoiAsync();
            var customer = new KhachHang
            {
                MaKhachHang = code,
                TenKhachHang = $"Khách công nợ cũ {suffix}",
                LoaiKhachHang = "CA_NHAN",
                CongNoCu = 350000m,
                TrangThai = true
            };

            var id = await db.ThemKhachHangAsync(customer);
            try
            {
                var rows = (await conn.QueryAsync(
                    "SELECT loai_giao_dich, loai_chung_tu, ma_chung_tu, ghi_no, ghi_co, so_du, ghi_chu FROM lich_su_cong_no_khach_hang WHERE khach_hang_id=@Id ORDER BY id;",
                    new { Id = id })).ToList();
                if (rows.Count != 1)
                    throw new Exception($"Phải có đúng 1 dòng sổ cái nợ đầu kỳ, thực tế {rows.Count}.");
                var r = rows[0];
                if ((string)r.loai_giao_dich != "GHI_NO_DAU_KY"
                    || (decimal)r.ghi_no != 350000m || (decimal)r.ghi_co != 0m || (decimal)r.so_du != 350000m)
                    throw new Exception("Dòng sổ cái nợ đầu kỳ không đúng loại hoặc số tiền.");
                Console.WriteLine("[PASS] Sổ cái có dòng GHI_NO_DAU_KY 350000.");

                var loaded = await db.GetKhachHangByIdAsync(id);
                if (loaded is null || loaded.NoHienTai != 350000m)
                    throw new Exception($"Công nợ hiển thị phải là 350000, thực tế: {loaded?.NoHienTai}.");
                var list = await db.GetKhachHangAsync(code);
                if (!list.Any(x => x.Id == id && x.NoHienTai == 350000m))
                    throw new Exception("Danh sách khách hàng không hiển thị công nợ 350000.");
                Console.WriteLine("[PASS] Công nợ khách hàng hiển thị đúng 350000 ở chi tiết và danh sách.");

                // Khách không nhập công nợ cũ thì không sinh dòng sổ cái.
                var code2 = await db.TaoMaKhachHangMoiAsync();
                var id2 = await db.ThemKhachHangAsync(new KhachHang
                {
                    MaKhachHang = code2,
                    TenKhachHang = $"Khách không nợ cũ {suffix}",
                    LoaiKhachHang = "CA_NHAN",
                    TrangThai = true
                });
                var count2 = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM lich_su_cong_no_khach_hang WHERE khach_hang_id=@Id;", new { Id = id2 });
                if (count2 != 0)
                    throw new Exception("Khách để trống công nợ cũ không được sinh dòng sổ cái.");
                await conn.ExecuteAsync(
                    "DELETE FROM lich_su_cong_no_khach_hang WHERE khach_hang_id=@Id; DELETE FROM nhat_ky_hoat_dong WHERE doi_tuong_id=@Id AND doi_tuong='KHACH_HANG'; DELETE FROM khach_hang WHERE id=@Id;",
                    new { Id = id2 });
                Console.WriteLine("[PASS] Khách để trống công nợ cũ không sinh sổ cái.");
            }
            finally
            {
                await conn.ExecuteAsync("DELETE FROM lich_su_cong_no_khach_hang WHERE khach_hang_id=@Id;", new { Id = id });
                await conn.ExecuteAsync("DELETE FROM nhat_ky_hoat_dong WHERE doi_tuong_id=@Id AND doi_tuong='KHACH_HANG';", new { Id = id });
                await conn.ExecuteAsync("DELETE FROM khach_hang WHERE id=@Id;", new { Id = id });
            }

            Console.WriteLine("TẤT CẢ ĐẠT.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("[FAIL] " + ex.Message);
            return 1;
        }
    }
}
