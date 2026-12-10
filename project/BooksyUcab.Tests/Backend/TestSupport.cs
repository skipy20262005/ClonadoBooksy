using System.Runtime.CompilerServices;
using backend.models;
using backend.services;

namespace BooksyUcab.Tests.Backend;

public static class TestEnvironment
{
    private static int _counter = 900000;

    [ModuleInitializer]
    public static void Init()
    {
        var root = Path.Combine(Path.GetTempPath(), "booksy-tests-" + Guid.NewGuid().ToString("N"));
        var data = Path.Combine(root, "models", "data");
        Directory.CreateDirectory(data);
        foreach (var f in new[] { "book.json", "buyers.json", "sellers.json", "ventas.json" })
            File.WriteAllText(Path.Combine(data, f), "[]");
        Directory.SetCurrentDirectory(root);
    }

    public static int NextId() => Interlocked.Increment(ref _counter);

    public static string NextEmail() => $"user{NextId()}@ucab.edu.ve";

    public static Seller NewSeller(string? email = null)
    {
        var s = new Seller();
        s.Email = email ?? NextEmail();
        s.FirstName = "Ana";
        s.LastName = "Perez";
        s.Age = 22;
        s.Password = "Secreta123";
        s.BankName = "Banco";
        s.PhoneNumber = "04141234567";
        s.Id = NextId();
        return s;
    }

    public static BookDTO NewBookDto(int? id = null, Seller? seller = null, string name = "Clean Code", float cost = 25f)
    {
        return new BookDTO
        {
            UrlImg = "http://img/x.png",
            Id = id ?? NextId(),
            NameBook = name,
            Subtitle = "sub",
            Series = "serie",
            Author = "Robert Martin",
            Language = "Español",
            Publisher = "Pearson",
            BookCover = "Tapa dura",
            TypeBook = "Fisico",
            BookVolume = "1",
            BookHeight = 20f,
            BookWidth = 15f,
            CategoryList = new List<string> { "Tecnologia" },
            NumPages = 300,
            PublishYear = new DateTime(2008, 8, 1),
            Cost = cost,
            Description = "desc",
            Seller = seller ?? NewSeller()
        };
    }

    public static SellerDTO NewSellerDto(string? email = null)
    {
        return new SellerDTO
        {
            Email = email ?? NextEmail(),
            FirstName = "Luis",
            LastName = "Gomez",
            Age = 30,
            Password = "Pass1234",
            BankName = "Banesco",
            Id = NextId(),
            PhoneNumber = "04121112233"
        };
    }

    public static BuyerDTO NewBuyerDto(string? email = null)
    {
        return new BuyerDTO
        {
            Email = email ?? NextEmail(),
            FirstName = "Maria",
            LastName = "Lopez",
            Age = 21,
            Password = "Clave1234"
        };
    }
}

[CollectionDefinition("Backend", DisableParallelization = true)]
public class BackendCollection { }
