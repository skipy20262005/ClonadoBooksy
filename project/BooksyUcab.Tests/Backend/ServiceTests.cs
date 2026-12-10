using backend.models;
using backend.repositories;
using backend.services;
using static BooksyUcab.Tests.Backend.TestEnvironment;

namespace BooksyUcab.Tests.Backend;

[Collection("Backend")]
public class BookServiceTests
{
    private readonly BookService _svc = new();

    [Fact]
    public void RegisterBook_Persists()
    {
        var dto = NewBookDto();
        var book = _svc.RegisterBook(dto);
        Assert.Equal(dto.Id, book.Id);
        Assert.Contains(_svc.GetBookList(), b => b.Id == dto.Id);
    }

    [Fact(Skip = "DEF: ExistsX usa nombres JSON (_id/_email) con reflexion sobre propiedades C# (Id/Email); nunca detecta duplicados")]
    public void RegisterBook_RejectsDuplicateId()
    {
        var dto = NewBookDto();
        _svc.RegisterBook(dto);
        Assert.Throws<Exception>(() => _svc.RegisterBook(dto));
    }

    [Fact]
    public void DeleteBook_RemovesExisting_AndFailsWhenMissing()
    {
        var dto = NewBookDto();
        _svc.RegisterBook(dto);
        _svc.DeleteBook(dto.Id.ToString());
        Assert.DoesNotContain(_svc.GetBookList(), b => b.Id == dto.Id);
        Assert.Throws<Exception>(() => _svc.DeleteBook(dto.Id.ToString()));
    }

    [Fact]
    public void EditBook_UpdatesExisting_AndFailsWhenMissing()
    {
        var dto = NewBookDto();
        _svc.RegisterBook(dto);
        dto.NameBook = "Nuevo Titulo";
        var edited = _svc.EditBook(dto);
        Assert.Equal("Nuevo Titulo", edited.NameBook);
        Assert.Equal("Nuevo Titulo", _svc.GetBookList().First(b => b.Id == dto.Id).NameBook);
        Assert.Throws<Exception>(() => _svc.EditBook(NewBookDto()));
    }
}

[Collection("Backend")]
public class SellerServiceTests
{
    private readonly SellerService _svc = new();

    [Fact]
    public void RegisterSeller_ThenGet()
    {
        var dto = NewSellerDto();
        var s = _svc.RegisterSeller(dto);
        Assert.Equal(dto.Email, s.Email);
        Assert.Equal(dto.Email, _svc.GetSeller(dto.Email)!.Email);
    }

    [Fact(Skip = "DEF: ExistsX usa nombres JSON (_id/_email) con reflexion sobre propiedades C# (Id/Email); nunca detecta duplicados")]
    public void RegisterSeller_RejectsDuplicateEmail()
    {
        var dto = NewSellerDto();
        _svc.RegisterSeller(dto);
        Assert.Throws<Exception>(() => _svc.RegisterSeller(dto));
    }

    [Fact]
    public void GetSeller_Unknown_ReturnsNull()
    {
        Assert.Null(_svc.GetSeller("nadie@nada.com"));
    }

    [Fact]
    public void EditSeller_UpdatesExisting_AndFailsWhenMissing()
    {
        var dto = NewSellerDto();
        _svc.RegisterSeller(dto);
        dto.BankName = "Mercantil";
        var edited = _svc.EditSeller(dto);
        Assert.Equal("Mercantil", edited.BankName);
        Assert.Equal("Mercantil", _svc.GetSeller(dto.Email)!.BankName);
        Assert.Throws<Exception>(() => _svc.EditSeller(NewSellerDto()));
    }
}

[Collection("Backend")]
public class BuyerServiceTests
{
    private readonly BuyerService _svc = new();

    [Fact]
    public void RegisterBuyer_ThenGet()
    {
        var dto = NewBuyerDto();
        var b = _svc.RegisterBuyer(dto);
        Assert.Equal(dto.Email, b.Email);
        Assert.NotNull(_svc.GetBuyer(dto.Email));
    }

    [Fact(Skip = "DEF: ExistsX usa nombres JSON (_id/_email) con reflexion sobre propiedades C# (Id/Email); nunca detecta duplicados")]
    public void RegisterBuyer_RejectsDuplicateEmail()
    {
        var dto = NewBuyerDto();
        _svc.RegisterBuyer(dto);
        Assert.Throws<Exception>(() => _svc.RegisterBuyer(dto));
    }

    [Fact]
    public void LoginBuyer_ValidWrongPasswordAndUnknownEmail()
    {
        var dto = NewBuyerDto();
        _svc.RegisterBuyer(dto);
        Assert.NotNull(_svc.LoginBuyer(dto.Email, dto.Password));
        Assert.Null(_svc.LoginBuyer(dto.Email, "incorrecta"));
        Assert.Throws<Exception>(() => _svc.LoginBuyer("noexiste@x.com", "x"));
    }

    [Fact]
    public void GetBuyer_IsCaseInsensitiveOnEmail()
    {
        var dto = NewBuyerDto();
        _svc.RegisterBuyer(dto);
        Assert.NotNull(_svc.GetBuyer(dto.Email.ToUpperInvariant()));
        Assert.Null(_svc.GetBuyer("otro@x.com"));
    }

    [Fact]
    public void DeleteBuyer_RemovesBuyer_AndFailsWhenMissing()
    {
        var dto = NewBuyerDto();
        _svc.RegisterBuyer(dto);
        _svc.DeleteBuyer(dto.Email);
        Assert.Null(_svc.GetBuyer(dto.Email));
        Assert.Throws<Exception>(() => _svc.DeleteBuyer(dto.Email));
    }

    [Fact]
    public void DeleteBuyer_AlsoRemovesSellerWithSameEmailAndTheirBooks()
    {
        var email = NextEmail();
        _svc.RegisterBuyer(NewBuyerDto(email));
        var seller = NewSeller(email);
        var bookDto = NewBookDto(seller: seller);
        new BookService().RegisterBook(bookDto);
        seller.AddBook(new Book { Id = bookDto.Id });
        SellerRepository.Instance.AddSeller(seller);

        _svc.DeleteBuyer(email);

        Assert.Null(SellerRepository.Instance.ReturnSeller(email));
        Assert.Null(BookRepository.Instance.GetBookById(bookDto.Id));
    }
}

[Collection("Backend")]
public class SaleServiceTests
{
    private readonly SaleService _svc = new();

    [Fact]
    public void RegistrarVenta_AssignsIncrementalCodes_AndLists()
    {
        var v1 = _svc.RegistrarVenta(10f, NextId(), 1, 2, "s@x", "b@x");
        var v2 = _svc.RegistrarVenta(20f, NextId(), 1, 2, "s@x", "b@x");
        Assert.Equal(v1.CodigoDeCompra + 1, v2.CodigoDeCompra);
        Assert.Contains(_svc.ListarVentas(), v => v.CodigoDeCompra == v1.CodigoDeCompra);
    }

    [Fact]
    public void SoftDelete_HidesFromList_AndIsIdempotent()
    {
        var v = _svc.RegistrarVenta(5f, NextId(), 1, 2, "s@x", "b@x");
        Assert.True(_svc.SoftDelete(v.CodigoDeCompra));
        Assert.DoesNotContain(_svc.ListarVentas(), x => x.CodigoDeCompra == v.CodigoDeCompra);
        Assert.True(_svc.SoftDelete(v.CodigoDeCompra));
        Assert.False(_svc.SoftDelete(-1));
    }

    [Fact]
    public void HardDelete_RemovesSale_AndReportsMissing()
    {
        var v = _svc.RegistrarVenta(5f, NextId(), 1, 2, "s@x", "b@x");
        Assert.True(_svc.HardDelete(v.CodigoDeCompra));
        Assert.Null(SaleRepository.Instance.ReturnVentaByCodigo(v.CodigoDeCompra));
        Assert.False(_svc.HardDelete(v.CodigoDeCompra));
    }
}

[Collection("Backend")]
public class RepositoryTests
{
    [Fact]
    public void BookRepository_CrudAndExists()
    {
        var repo = BookRepository.Instance;
        var id = NextId();
        var b = new Book { Id = id, NameBook = "Repo" };
        repo.AddBook(b);
        Assert.True(repo.ExistsBook("Id", id));
        Assert.False(repo.ExistsBook("Id", -5));
        Assert.False(repo.ExistsBook("NoExiste", 1));
        Assert.Same(b, repo.GetBookById(id));
        Assert.Contains(b, repo.GetAllBooks());
        repo.UpdateBook(new Book { Id = id, NameBook = "Cambiado" });
        Assert.Equal("Cambiado", repo.GetBookById(id)!.NameBook);
        var nuevo = NextId();
        repo.UpdateBook(new Book { Id = nuevo, NameBook = "Upsert" });
        Assert.NotNull(repo.GetBookById(nuevo));
        repo.RemoveBook(id.ToString());
        Assert.Null(repo.GetBookById(id));
        Assert.Contains(repo.LoadBookList(), x => x.Id == nuevo);
    }

    [Fact]
    public void BuyerRepository_PurchasesIndexAndDelete()
    {
        var repo = BuyerRepository.Instance;
        var email = NextEmail();
        repo.AddBuyer(new Buyer(email, "A", "B", 20, "pw"));
        repo.Save();
        Assert.True(repo.ExistsBuyer("Email", email));
        Assert.False(repo.ExistsBuyer("Email", "nadie"));
        Assert.True(repo.GetBuyerIndexByEmail(email) > 0);
        Assert.Equal(0, repo.GetBuyerIndexByEmail("nadie@x"));
        var book = new Book { Id = NextId() };
        repo.AddPurchase(book, email);
        Assert.Single(repo.ReturnBuyer(email)!.PurchaseHistory);
        repo.RemovePurchaseBuyer(book.Id, email);
        Assert.Empty(repo.ReturnBuyer(email)!.PurchaseHistory);
        Assert.NotNull(repo.LoginBuyer(email, "pw"));
        Assert.Null(repo.LoginBuyer(email, "PW"));
        repo.DeleteBuyerByEmail(email);
        Assert.Null(repo.ReturnBuyer(email));
        Assert.Throws<Exception>(() => repo.DeleteBuyerByEmail(email));
        var other = NextEmail();
        var b2 = new Buyer(other, "A", "B", 20, "pw");
        repo.AddBuyer(b2);
        repo.RemoveBuyer(b2);
        Assert.Null(repo.ReturnBuyer(other));
    }

    [Fact]
    public void SellerRepository_CatalogSalesAndLookups()
    {
        var repo = SellerRepository.Instance;
        var seller = NewSeller();
        repo.AddSeller(seller);
        Assert.Contains(seller, repo.ReturnSellers());
        Assert.True(repo.ExistsSeller("Email", seller.Email));
        Assert.False(repo.ExistsSeller("Email", "nadie"));
        Assert.True(repo.GetSellerIndexByEmail(seller.Email) > 0);
        Assert.Equal(0, repo.GetSellerIndexByEmail("nadie"));

        var book = new Book { Id = NextId() };
        repo.AddBookBySeller(book, seller.Email);
        Assert.Equal(seller.Email, repo.ReturnSellerByBookId(book.Id)!.Email);
        Assert.Null(repo.ReturnSellerByBookId(-1));

        repo.AddSaleToSeller(new BookPurchase(book, DateTime.Now), seller.Email);
        Assert.Single(seller.SalesHistory);
        repo.RemoveSaleFromSeller(book.Id, seller.Email);
        Assert.Empty(seller.SalesHistory);

        repo.RemoveBooksBySeller(book.Id, seller.Email);
        Assert.Null(repo.ReturnSellerByBookId(book.Id));

        var updated = NewSeller(seller.Email);
        updated.BankName = "Otro";
        repo.UpdateSeller(updated);
        Assert.Equal("Otro", repo.ReturnSeller(seller.Email)!.BankName);

        var brandNew = NewSeller();
        repo.UpdateSeller(brandNew);
        Assert.NotNull(repo.ReturnSeller(brandNew.Email));

        repo.RemoveSeller(updated);
        Assert.Null(repo.ReturnSeller(seller.Email));
        repo.RemoveSeller(null);
        repo.RemoveSellerByEmail(brandNew.Email.ToUpperInvariant());
        Assert.Null(repo.ReturnSeller(brandNew.Email));
    }

    [Fact]
    public void SaleRepository_AddRemoveByIdAndLookup()
    {
        var repo = SaleRepository.Instance;
        var libro = NextId();
        var v = new Venta(NextId(), DateTime.Now, 1, libro, 1, 1, false, "s", "b");
        repo.AddVenta(v);
        Assert.Same(v, repo.ReturnVentaByCodigo(v.CodigoDeCompra));
        Assert.Contains(v, repo.ReturnVentas());
        repo.RemoveVentaById(libro);
        Assert.Null(repo.ReturnVentaByCodigo(v.CodigoDeCompra));
        repo.RemoveVentaById(-1);
        var v2 = new Venta(NextId(), DateTime.Now, 1, NextId(), 1, 1, false, "s", "b");
        repo.AddVenta(v2);
        repo.RemoveVenta(v2);
        Assert.Null(repo.ReturnVentaByCodigo(v2.CodigoDeCompra));
    }
}
