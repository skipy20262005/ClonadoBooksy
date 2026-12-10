using Factory = backend.factories.ProfileFactory;
using backend.models;
using static BooksyUcab.Tests.Backend.TestEnvironment;

namespace BooksyUcab.Tests.Backend;

[Collection("Backend")]
public class ModelTests
{
    private static Book MakeBook(int id, string name)
    {
        var b = new Book();
        b.Id = id;
        b.NameBook = name;
        return b;
    }

    [Fact]
    public void Book_DefaultConstructor_InitializesDefaults()
    {
        var b = new Book();
        Assert.Equal(0, b.Id);
        Assert.Equal("", b.NameBook);
        Assert.Empty(b.CategoryList);
        Assert.NotNull(b.Seller);
    }

    [Fact]
    public void Book_FullConstructor_AndSetters_RoundTrip()
    {
        var seller = NewSeller();
        var b = new Book("u", 1, "n", "s", "se", "a", "l", "p", "c", "t", "v", 1f, 2f, new List<string> { "x" }, 10, new DateTime(2020, 1, 1), 5f, "d", seller);
        b.UrlImg = "u2"; b.Subtitle = "s2"; b.Series = "se2"; b.Author = "a2"; b.Language = "l2";
        b.Publisher = "p2"; b.BookCover = "c2"; b.TypeBook = "t2"; b.BookVolume = "v2";
        b.BookHeight = 3f; b.BookWidth = 4f; b.NumPages = 11; b.PublishYear = new DateTime(2021, 1, 1);
        b.Cost = 6f; b.Description = "d2"; b.Seller = seller; b.CategoryList = new List<string> { "y" };
        Assert.Equal("u2", b.UrlImg);
        Assert.Equal("s2", b.Subtitle);
        Assert.Equal("se2", b.Series);
        Assert.Equal("a2", b.Author);
        Assert.Equal("l2", b.Language);
        Assert.Equal("p2", b.Publisher);
        Assert.Equal("c2", b.BookCover);
        Assert.Equal("t2", b.TypeBook);
        Assert.Equal("v2", b.BookVolume);
        Assert.Equal(3f, b.BookHeight);
        Assert.Equal(4f, b.BookWidth);
        Assert.Equal(11, b.NumPages);
        Assert.Equal(6f, b.Cost);
        Assert.Equal("d2", b.Description);
        Assert.Same(seller, b.Seller);
        Assert.Equal("y", b.CategoryList[0]);
    }

    [Fact]
    public void Book_SearchBooks_ExactMatchFirstThenSimilar()
    {
        var all = new List<Book> { MakeBook(1, "Algebra Lineal"), MakeBook(2, "Algebra"), MakeBook(3, "Historia") };
        var result = new Book().SearchBooks(all, "ALGEBRA");
        Assert.Equal(2, result.Count);
        Assert.Equal(2, result[0].Id);
        Assert.Equal(1, result[1].Id);
    }

    [Fact]
    public void Book_SearchBooks_NoMatch_ReturnsEmpty()
    {
        Assert.Empty(new Book().SearchBooks(new List<Book> { MakeBook(1, "Algebra") }, "zzz"));
    }

    [Fact]
    public void Book_LoadBooks_ReadsValidJson()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        File.WriteAllText(path, "[{\"_id\":7,\"_nameBook\":\"Hola\"}]");
        var list = new Book().LoadBooks(path);
        Assert.Single(list);
        Assert.Equal(7, list[0].Id);
        File.Delete(path);
    }

    [Fact]
    public void Book_LoadBooks_InvalidJson_ReturnsEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        File.WriteAllText(path, "{no es json");
        Assert.Empty(new Book().LoadBooks(path));
        File.Delete(path);
    }

    [Fact]
    public void Book_ShowBooks_WritesNames()
    {
        var sw = new StringWriter();
        var old = Console.Out;
        Console.SetOut(sw);
        try { new Book().ShowBooks(new List<Book> { MakeBook(1, "Zeta") }); }
        finally { Console.SetOut(old); }
        Assert.Contains("Zeta", sw.ToString());
    }

    [Fact]
    public void Profile_VerifyPassword_ChecksValue()
    {
        var b = new Buyer("a@b.c", "A", "B", 20, "pw");
        Assert.True(b.verifyPassword("pw"));
        Assert.False(b.verifyPassword("otra"));
        Assert.Throws<ArgumentNullException>(() => b.verifyPassword(null!));
    }

    [Fact]
    public void Profile_ChangePassword_RequiresCurrentPassword()
    {
        var b = new Buyer("a@b.c", "A", "B", 20, "pw");
        Assert.Throws<UnauthorizedAccessException>(() => b.changePassword("mal", "nueva"));
        b.changePassword("pw", "nueva");
        Assert.Equal("nueva", b.Password);
        Assert.Throws<ArgumentNullException>(() => b.changePassword(null!, "x"));
        Assert.Throws<ArgumentNullException>(() => b.changePassword("nueva", null!));
    }

    [Fact]
    public void Profile_Constructor_RejectsNulls()
    {
        Assert.Throws<ArgumentNullException>(() => new Buyer(null!, "A", "B", 1, "p"));
        Assert.Throws<ArgumentNullException>(() => new Buyer("e", null!, "B", 1, "p"));
        Assert.Throws<ArgumentNullException>(() => new Buyer("e", "A", null!, 1, "p"));
        Assert.Throws<ArgumentNullException>(() => new Buyer("e", "A", "B", 1, null!));
    }

    [Fact]
    public void Profile_Setters_RejectNullAndStoreValues()
    {
        var s = new Seller();
        s.Email = "e@x"; s.FirstName = "F"; s.LastName = "L"; s.Age = 40; s.Password = "p";
        Assert.Equal("e@x", s.Email);
        Assert.Equal("F", s.FirstName);
        Assert.Equal("L", s.LastName);
        Assert.Equal(40, s.Age);
        Assert.Throws<ArgumentNullException>(() => s.Email = null!);
        Assert.Throws<ArgumentNullException>(() => s.FirstName = null!);
        Assert.Throws<ArgumentNullException>(() => s.LastName = null!);
        Assert.Throws<ArgumentNullException>(() => s.Password = null!);
    }

    [Fact]
    public void Buyer_AddAndRemovePurchase()
    {
        var buyer = new Buyer("a@b.c", "A", "B", 20, "pw");
        var book = MakeBook(5, "X");
        buyer.AddPurchase(book);
        Assert.Single(buyer.PurchaseHistory);
        Assert.Equal(5, buyer.PurchaseHistory[0].Book.Id);
        buyer.RemovePurchaseByBookId(999);
        Assert.Single(buyer.PurchaseHistory);
        buyer.RemovePurchaseByBookId(5);
        Assert.Empty(buyer.PurchaseHistory);
    }

    [Fact]
    public void BookPurchase_NullBook_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new BookPurchase(null!, DateTime.Now));
        var d = new DateTime(2024, 5, 5);
        var p = new BookPurchase(MakeBook(1, "x"), d);
        Assert.Equal(d, p.PurchaseDate);
    }

    [Fact]
    public void Seller_AddAndRemoveBook_AndSetters()
    {
        var s = NewSeller();
        s.AddBook(MakeBook(3, "L"));
        Assert.Single(s.Catalog);
        s.RemoveBookById(42);
        Assert.Single(s.Catalog);
        s.RemoveBookById(3);
        Assert.Empty(s.Catalog);
        s.BankName = "B"; s.PhoneNumber = "1"; s.Id = 9;
        s.Ratings = new List<float> { 4f };
        s.SalesHistory = new List<BookPurchase>();
        s.Catalog = new List<Book>();
        Assert.Equal("B", s.BankName);
        Assert.Equal("1", s.PhoneNumber);
        Assert.Equal(9, s.Id);
        Assert.Single(s.Ratings);
        Assert.Throws<ArgumentNullException>(() => s.BankName = null!);
        Assert.Throws<ArgumentNullException>(() => s.PhoneNumber = null!);
        Assert.Throws<ArgumentNullException>(() => s.Catalog = null!);
        Assert.Throws<ArgumentNullException>(() => s.Ratings = null!);
        Assert.Throws<ArgumentNullException>(() => s.SalesHistory = null!);
    }

    [Fact]
    public void Venta_PropertiesRoundTrip()
    {
        var d = new DateTime(2025, 1, 1);
        var v = new Venta(1, d, 10.5, 2, 3, 4, false, "s@x", "b@x");
        v.CodigoDeCompra = 8; v.FechaDeVenta = d.AddDays(1); v.MontoTotal = 1; v.LibroId = 9;
        v.CompradorId = 6; v.VendedorId = 7; v.IsDeleted = true; v.SellerEmail = "s2"; v.BuyerEmail = "b2";
        Assert.Equal(8, v.CodigoDeCompra);
        Assert.Equal(d.AddDays(1), v.FechaDeVenta);
        Assert.Equal(1, v.MontoTotal);
        Assert.Equal(9, v.LibroId);
        Assert.Equal(6, v.CompradorId);
        Assert.Equal(7, v.VendedorId);
        Assert.True(v.IsDeleted);
        Assert.Equal("s2", v.SellerEmail);
        Assert.Equal("b2", v.BuyerEmail);
    }

    [Fact]
    public void ProfileFactory_CreatesBuyerAndSeller()
    {
        var b = Factory.CreateBuyer("a@b", "A", "B", 20, "p");
        Assert.IsType<Buyer>(b);
        var s = Factory.CreateSeller("a@b", "A", "B", 20, "p", "bk", 1, "tel", new List<Book>(), new List<float>(), new List<BookPurchase>());
        Assert.Equal("bk", s.BankName);
        Assert.NotNull(Factory.Instance);
    }

    [Fact]
    public void ModelsProfileFactory_CreatesBuyerAndSeller_WithNullListsDefaulted()
    {
        var b = backend.models.ProfileFactory.CreateBuyer("a@b", "A", "B", 20, "p");
        Assert.Equal("a@b", b.Email);
        var s = backend.models.ProfileFactory.CreateSeller("a@b", "A", "B", 20, "p", "bk", 1, "tel", null!, null!, new List<BookPurchase>());
        Assert.Empty(s.Catalog);
        Assert.Empty(s.Ratings);
    }
}
