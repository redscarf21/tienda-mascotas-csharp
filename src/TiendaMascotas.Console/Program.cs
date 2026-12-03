using System.Text;
using TiendaMascotas.ConsoleApp;
using TiendaMascotas.ConsoleApp.Menus;
using TiendaMascotas.Core.Services;
using TiendaMascotas.Data.Db;
using TiendaMascotas.Data.Repositories;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;
var debug = args.Contains("--debug");

try
{
    // Único lugar donde se eligen las clases concretas de cada interfaz.
    var clock = new SystemClock();
    var connections = new ConnectionFactory("tienda.db");
    new DatabaseInitializer(connections).Initialize(clock.Today());

    var categoryRepository = new CategoryRepository(connections);
    var productRepository = new ProductRepository(connections);
    var categories = new CategoryService(categoryRepository);
    var products = new ProductService(productRepository, categoryRepository);
    var stock = new StockService(products, new StockRepository(connections), clock);
    var sales = new SaleService(products, new SaleRepository(connections), clock);
    var alerts = new AlertService(productRepository, clock);
    var closings = new CashClosingService(new CashClosingRepository(connections), clock);
    var reports = new ReportService(new ReportRepository(connections), clock);

    new Menu("Tienda de mascotas", "Salir", debug,
        new("1", "Productos", new ProductsMenu(products, categories, debug).Run),
        new("2", "Stock", new StockMenu(products, stock, debug).Run),
        new("3", "Nueva venta", new SaleMenu(sales, debug).Run),
        new("4", "Alertas", new AlertsMenu(alerts, debug).Run),
        new("5", "Reportes", new ReportsMenu(reports, debug).Run),
        new("6", "Cierre de caja", new CashClosingMenu(closings, debug).Run)).Run();
    Console.WriteLine("Hasta luego.");
    return 0;
}
catch (EndOfInputException)
{
    return 0;
}
catch (Exception error)
{
    Menu.ShowUnexpected(error, debug);
    return 1;
}
