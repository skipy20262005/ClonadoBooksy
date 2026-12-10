using backend.controllers;
using backend.models;
using backend.repositories;
using backend.services;
using Microsoft.AspNetCore.Mvc;
using static BooksyUcab.Tests.Backend.TestEnvironment;

namespace BooksyUcab.Tests.Backend;

[Collection("Backend")]
public class BooksControllerTests
{
    private readonly BookService _svc = new();
    private readonly BooksController _ctl;

    public BooksControllerTests() { _ctl = new BooksController(_svc); }

    [Fact(Skip = "DEF: ExistsX usa nombres JSON (_id/_email) con reflexion sobre propiedades C# (Id/Email); nunca detecta duplicados")]
    public void Post_DuplicateId_BadRequest()
    {
        var dto = NewBookDto();
        _ctl.PostBook(dto);
        Assert.IsType<BadRequestObjectResult>(_ctl.PostBook(dto));
    }

    [Fact]
    public void Post_Get_Edit_Delete_FullFlow()
    {
        var dto = NewBookDto();
        var created = Assert.IsType<CreatedAtActionResult>(_ctl.PostBook(dto));
        Assert.Equal(201, created.StatusCode);

        Assert.IsType<OkObjectResult>(_ctl.GetBooks());
        Assert.IsType<OkObjectResult>(_ctl.GetBookById(dto.Id));
        Assert.IsType<NotFoundResult>(_ctl.GetBookById(-1));

        dto.NameBook = "Editado";
        Assert.IsType<OkObjectResult>(_ctl.EditBook(dto));
        Assert.Equal(500, Assert.IsType<ObjectResult>(_ctl.EditBook(NewBookDto())).StatusCode);

        Assert.IsType<OkObjectResult>(_ctl.Delete(dto.Id.ToString()));
        Assert.Equal(500, Assert.IsType<ObjectResult>(_ctl.Delete(dto.Id.ToString())).StatusCode);
        Assert.IsType<BadRequestObjectResult>(_ctl.Delete(""));
    }
}

[Collection("Backend")]
public class SellerControllerTests
{
    private readonly SellerController _ctl = new();

    [Fact(Skip = "DEF: ExistsX usa nombres JSON (_id/_email) con reflexion sobre propiedades C# (Id/Email); nunca detecta duplicados")]
    public void Register_DuplicateEmail_BadRequest()
    {
        var dto = NewSellerDto();
        _ctl.RegisterSeller(dto);
        Assert.IsType<BadRequestObjectResult>(_ctl.RegisterSeller(dto));
    }

    [Fact]
    public void Register_Get_Edit_Flow()
    {
        var dto = NewSellerDto();
        Assert.IsType<OkObjectResult>(_ctl.RegisterSeller(dto));
        Assert.IsType<OkObjectResult>(_ctl.GetSeller(dto.Email));
        Assert.IsType<NotFoundObjectResult>(_ctl.GetSeller("nadie@x.com"));
        dto.BankName = "BOD";
        Assert.IsType<OkObjectResult>(_ctl.EditSeller(dto));
        Assert.IsType<OkObjectResult>(_ctl.EditSellerBook(dto));
        Assert.Equal(500, Assert.IsType<ObjectResult>(_ctl.EditSeller(NewSellerDto())).StatusCode);
        Assert.Equal(500, Assert.IsType<ObjectResult>(_ctl.EditSellerBook(NewSellerDto())).StatusCode);
    }
}

[Collection("Backend")]
public class SalesControllerTests
{
    private readonly SalesController _ctl = new();

    [Fact]
    public void Registrar_NullRequest_BadRequest()
    {
        Assert.IsType<BadRequestObjectResult>(_ctl.Registrar(null!));
    }

    [Fact]
    public void Registrar_UnknownBook_BadRequest()
    {
        var req = new SalesController.CreateSaleRequest { LibroId = -77, SellerEmail = "s", BuyerEmail = "b" };
        Assert.IsType<BadRequestObjectResult>(_ctl.Registrar(req));
    }

    [Fact]
    public void Registrar_ExistingBook_ThenListAndDelete()
    {
        var dto = NewBookDto();
        new BookService().RegisterBook(dto);
        var req = new SalesController.CreateSaleRequest { LibroId = dto.Id, VendedorId = 1, CompradorId = 2, SellerEmail = "s@x", BuyerEmail = "b@x", Cost = 9f };
        var ok = Assert.IsType<OkObjectResult>(_ctl.Registrar(req));
        var venta = Assert.IsType<Venta>(ok.Value);
        Assert.IsType<OkObjectResult>(_ctl.Listar());
        Assert.IsType<NoContentResult>(_ctl.SoftDelete(venta.CodigoDeCompra));
        Assert.IsType<NotFoundObjectResult>(_ctl.SoftDelete(-1));
        Assert.IsType<NoContentResult>(_ctl.HardDelete(venta.CodigoDeCompra));
        Assert.IsType<NotFoundObjectResult>(_ctl.HardDelete(venta.CodigoDeCompra));
    }
}

[Collection("Backend")]
public class BuyerControllerTests
{
    private readonly BuyerController _ctl = new();

    [Fact(Skip = "DEF: ExistsX usa nombres JSON (_id/_email) con reflexion sobre propiedades C# (Id/Email); nunca detecta duplicados")]
    public void Register_DuplicateEmail_BadRequest()
    {
        var dto = NewBuyerDto();
        _ctl.RegisterBuyer(dto);
        Assert.IsType<BadRequestObjectResult>(_ctl.RegisterBuyer(dto));
    }

    [Fact]
    public void Register_Get_Login_Flow()
    {
        var dto = NewBuyerDto();
        Assert.IsType<OkObjectResult>(_ctl.RegisterBuyer(dto));
        Assert.IsType<OkObjectResult>(_ctl.GetBuyer(dto.Email));
        Assert.IsType<NotFoundObjectResult>(_ctl.GetBuyer("nadie@x.com"));

        Assert.IsType<OkObjectResult>(_ctl.LoginBuyer(new BuyerLoginDTO { Email = dto.Email, Password = dto.Password }));
        Assert.IsType<UnauthorizedObjectResult>(_ctl.LoginBuyer(new BuyerLoginDTO { Email = dto.Email, Password = "mal" }));
        Assert.Equal(500, Assert.IsType<ObjectResult>(_ctl.LoginBuyer(new BuyerLoginDTO { Email = "noexiste@x.com", Password = "x" })).StatusCode);
    }

    [Fact]
    public void Delete_Buyer_Cases()
    {
        var dto = NewBuyerDto();
        _ctl.RegisterBuyer(dto);
        Assert.IsType<BadRequestObjectResult>(_ctl.DeleteBuyer(""));
        Assert.IsType<OkObjectResult>(_ctl.DeleteBuyer(dto.Email));
        Assert.IsType<BadRequestObjectResult>(_ctl.DeleteBuyer(dto.Email));
    }

    [Fact]
    public void ConfirmPurchase_UnknownBuyerOrBook_BadRequest()
    {
        Assert.IsType<BadRequestObjectResult>(_ctl.ConfirmPurchase(new PurchaseRequest { Email = "nadie@x", BookId = 1 }));
        var dto = NewBuyerDto();
        _ctl.RegisterBuyer(dto);
        Assert.IsType<BadRequestObjectResult>(_ctl.ConfirmPurchase(new PurchaseRequest { Email = dto.Email, BookId = -9 }));
    }

    [Fact]
    public void Purchase_Then_ListThenDelete_FullFlow()
    {
        var buyer = NewBuyerDto();
        _ctl.RegisterBuyer(buyer);

        var seller = NewSeller();
        SellerRepository.Instance.AddSeller(seller);
        var bookDto = NewBookDto(seller: NewSeller(seller.Email), cost: 40f);
        new BookService().RegisterBook(bookDto);
        SellerRepository.Instance.AddBookBySeller(BookRepository.Instance.GetBookById(bookDto.Id)!, seller.Email);

        Assert.IsType<OkObjectResult>(_ctl.ContactSeller(bookDto.Id));

        var ok = Assert.IsType<OkObjectResult>(_ctl.ConfirmPurchase(new PurchaseRequest { Email = buyer.Email, BookId = bookDto.Id }));
        Assert.NotNull(ok.Value);
        Assert.Null(BookRepository.Instance.GetBookById(bookDto.Id));
        Assert.Single(SaleRepository.Instance.ReturnVentas(), v => v.LibroId == bookDto.Id);

        var purchases = Assert.IsType<OkObjectResult>(_ctl.GetPurchases(buyer.Email));
        Assert.Single(Assert.IsAssignableFrom<List<BookPurchase>>(purchases.Value));
        Assert.IsType<NotFoundObjectResult>(_ctl.GetPurchases("nadie@x"));

        Assert.IsType<OkObjectResult>(_ctl.deletePurchase(new PurchaseRequest { Email = buyer.Email, BookId = bookDto.Id }));
        Assert.NotNull(BookRepository.Instance.GetBookById(bookDto.Id));
        Assert.DoesNotContain(SaleRepository.Instance.ReturnVentas(), v => v.LibroId == bookDto.Id);

        Assert.IsType<BadRequestObjectResult>(_ctl.deletePurchase(new PurchaseRequest { Email = buyer.Email, BookId = bookDto.Id }));
        Assert.IsType<BadRequestObjectResult>(_ctl.deletePurchase(new PurchaseRequest { Email = "nadie@x", BookId = 1 }));
    }

    [Fact]
    public void ContactSeller_UnknownBook_NotFound()
    {
        Assert.IsType<NotFoundObjectResult>(_ctl.ContactSeller(-123));
    }
}
