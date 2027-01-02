using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using ShopHoa.Models;
using ShopHoa.ViewModels;
using ShopHoa.Views;

namespace ShopHoa.Tests;

/// <summary>
/// Tiệm không dùng tồn kho: sản phẩm mới (tồn = 0) phải bán được ngay,
/// không cần nhập hàng, không giới hạn số lượng theo tồn.
/// </summary>
internal static class BanKhongCanTonKhoVerifier
{
    public static async Task<int> RunAsync()
    {
        if (Application.Current is null)
        {
            AppBuilder.Configure<App>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions())
                .SetupWithoutStarting();
        }

        try
        {
            KiemTraCartItemKhongBiClamp();
            await KiemTraThemVaoGioHangAsync();
            KiemTraNguonCode();
            Console.WriteLine("PASS: Bán hàng không cần tồn kho — sản phẩm mới (tồn 0) thêm vào giỏ và tăng số lượng tự do.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("[FAIL] " + ex.Message);
            return 1;
        }
    }

    private static void KiemTraCartItemKhongBiClamp()
    {
        var sanPham = new SanPham
        {
            Id = 999901,
            MaSanPham = "SP-KHONGTON",
            TenSanPham = "Hoa tồn 0",
            GiaBan = 150000m,
            TonKho = 0m
        };

        var item = new SaleCartItem { SanPham = sanPham };
        item.SoLuong = 10m;
        if (item.SoLuong != 10m)
            throw new Exception($"SaleCartItem phải cho số lượng 10 dù tồn 0, thực tế {item.SoLuong}.");

        sanPham.TonKho = 3m;
        item.SoLuong = 8m;
        if (item.SoLuong != 8m)
            throw new Exception($"SaleCartItem không được cắt số lượng theo tồn (mong 8, thực tế {item.SoLuong}).");
    }

    private static async Task KiemTraThemVaoGioHangAsync()
    {
        var window = new MainWindow();
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var vm = (MainWindowViewModel)window.DataContext!;

        var sanPham = new SanPham
        {
            Id = 999902,
            MaSanPham = "SP-MOI",
            TenSanPham = "Hoa mới chưa nhập hàng",
            GiaBan = 120000m,
            TonKho = 0m,
            DangKinhDoanh = true
        };

        var themDuoc = await vm.ThemSanPhamVaoGioHangVoiKetQuaAsync(sanPham);
        if (!themDuoc || vm.SaleCart.All(x => x.SanPham.Id != sanPham.Id))
            throw new Exception("Sản phẩm tồn 0 phải thêm được vào giỏ hàng. Trạng thái: " + vm.StatusMessage);

        var dong = vm.SaleCart.First(x => x.SanPham.Id == sanPham.Id);
        vm.TangSoLuongCommand.Execute(dong);
        if (dong.SoLuong != 2m)
            throw new Exception($"Tăng số lượng phải lên 2 dù tồn 0, thực tế {dong.SoLuong}.");

        window.Close();
    }

    private static void KiemTraNguonCode()
    {
        var root = TimThuMucGocRepo();
        var vm = File.ReadAllText(Path.Combine(root, "ViewModels", "MainWindowViewModel.cs"));
        var cartItem = File.ReadAllText(Path.Combine(root, "Models", "SaleCartItem.cs"));
        var db = File.ReadAllText(Path.Combine(root, "Services", "DatabaseService.cs"));
        var dbSua = File.ReadAllText(Path.Combine(root, "Services", "DatabaseService.HoaDonChinhSua.Persistence.cs"));
        var mainXaml = File.ReadAllText(Path.Combine(root, "Views", "MainWindow.axaml"));

        if (vm.Contains("đã hết hàng, không thể thêm") || vm.Contains("chỉ còn tồn kho"))
            throw new Exception("MainWindowViewModel vẫn còn chặn bán theo tồn kho.");
        if (cartItem.Contains("SanPham.TonKho > 0"))
            throw new Exception("SaleCartItem vẫn còn cắt số lượng theo tồn kho.");
        if (db.Contains("không đủ tồn kho để thanh toán") || db.Contains("chỉ còn tồn kho"))
            throw new Exception("DatabaseService vẫn còn chặn thanh toán theo tồn kho.");
        if (dbSua.Contains("không đủ tồn kho để cập nhật hóa đơn"))
            throw new Exception("Sửa hóa đơn vẫn còn chặn theo tồn kho.");
        if (mainXaml.Contains("{Binding HetHang}") || mainXaml.Contains("{Binding TonConLai"))
            throw new Exception("Màn bán hàng vẫn còn hiển thị tồn kho / hết hàng.");
        if (mainXaml.Contains("Dự kiến hết hàng"))
            throw new Exception("Danh sách hàng hóa vẫn còn cột Dự kiến hết hàng.");
    }

    private static string TimThuMucGocRepo()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ShopHoa.csproj")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new Exception("Không tìm thấy thư mục repo.");
    }
}
