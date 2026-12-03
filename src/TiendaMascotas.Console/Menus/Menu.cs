using TiendaMascotas.Core;

namespace TiendaMascotas.ConsoleApp.Menus;

public record MenuOption(string Key, string Label, Action Action);

/// <summary>Muestra opciones hasta que se elige 0. Los errores no cierran el programa.</summary>
public class Menu(string title, string exitLabel, bool debug, params MenuOption[] options)
{
    public void Run()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine($"=== {title} ===");
            foreach (var option in options)
                Console.WriteLine($"{option.Key}. {option.Label}");
            Console.WriteLine($"0. {exitLabel}");

            var key = ConsoleInput.Read("Opción");
            if (key == "0")
                return;

            var chosen = options.FirstOrDefault(o => o.Key == key);
            if (chosen is null)
            {
                Console.WriteLine("Esa opción no existe.");
                continue;
            }

            Console.WriteLine();
            RunSafely(chosen.Action, debug);
        }
    }

    public static void RunSafely(Action action, bool debug)
    {
        try
        {
            action();
        }
        catch (BusinessException error)
        {
            Console.WriteLine(error.Message);
        }
        catch (CancelledException)
        {
            Console.WriteLine("Operación cancelada.");
        }
        catch (Exception error) when (error is not EndOfInputException)
        {
            ShowUnexpected(error, debug);
        }
    }

    public static void ShowUnexpected(Exception error, bool debug)
    {
        Console.WriteLine("Ocurrió un problema con los datos y no se pudo completar la operación.");
        if (debug)
            Console.Error.WriteLine(error);
    }
}
