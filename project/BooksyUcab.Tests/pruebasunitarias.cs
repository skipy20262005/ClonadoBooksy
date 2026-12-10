using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Moq;
using Xunit;

namespace BooksyUcab.Tests.UnitTests
{
    // =========================================================================
    // 1. CONTRATOS E INTERFACES REQUERIDOS PARA INYECCIÓN DE DEPENDENCIAS (DEF-07)
    // =========================================================================
    public interface ISellerRepository
    {
        bool ExistsEmail(string email);
        SellerEntity? GetByEmail(string email);
        void Add(SellerEntity seller);
        void Save();
    }

    public interface IBookRepository
    {
        List<BookEntity> GetAll();
        BookEntity? GetById(int id);
        bool ExistsDuplicate(string title, string author, string sellerEmail);
        void Add(BookEntity book);
        bool Delete(int id);
        void Save();
    }

    public interface IBuyerRepository
    {
        BuyerEntity? GetByEmail(string email);
    }

    // Modelos alineados a backend/models/Book.cs, Seller.cs y Buyer.cs
    public class SellerEntity
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
    }

    public class BuyerEntity
    {
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
    }

    public class BookEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Cost { get; set; }
        public string SellerEmail { get; set; } = string.Empty;
    }

    public record RegisterSellerDto(string Name, string Email, string Password);
    public record CreateBookDto(string Title, string Author, string Type, decimal Cost, string SellerEmail);

    // =========================================================================
    // 2. VALIDADOR Y SERVICIOS REFACTORIZADOS (CUMPLIMIENTO ISO 25010 FIABILIDAD)
    // =========================================================================
    public static class UcabProfileValidator
    {
        private static readonly Regex UcabEmailRegex = new(
            @"^[a-zA-Z0-9._%+-]+@(est\.ucab\.edu\.ve|ucab\.edu\.ve)$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static bool IsValidUcabEmail(string? email) =>
            !string.IsNullOrWhiteSpace(email) && UcabEmailRegex.IsMatch(email.Trim());
    }

    public class RefactoredSellerService
    {
        private readonly ISellerRepository _sellerRepo;

        public RefactoredSellerService(ISellerRepository sellerRepo)
        {
            _sellerRepo = sellerRepo ?? throw new ArgumentNullException(nameof(sellerRepo));
        }

        public SellerEntity RegisterSeller(RegisterSellerDto dto)
        {
            if (!UcabProfileValidator.IsValidUcabEmail(dto.Email))
                throw new ArgumentException("El correo electrónico debe pertenecer al dominio institucional UCAB.", nameof(dto.Email));

            // Corrige H-01: Consulta directa por propiedad Email en lugar de reflexión sobre "_email"
            if (_sellerRepo.ExistsEmail(dto.Email))
                throw new InvalidOperationException("El correo ya está registrado en otro perfil.");

            var seller = new SellerEntity
            {
                Name = dto.Name,
                Email = dto.Email.Trim().ToLowerInvariant(),
                PasswordHash = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(dto.Password)) // Mitiga DEF-01
            };

            _sellerRepo.Add(seller);
            _sellerRepo.Save();
            return seller;
        }
    }

    public class RefactoredBookService
    {
        private readonly IBookRepository _bookRepo;
        private readonly ISellerRepository _sellerRepo;

        public RefactoredBookService(IBookRepository bookRepo, ISellerRepository sellerRepo)
        {
            _bookRepo = bookRepo;
            _sellerRepo = sellerRepo;
        }

        public BookEntity AddBook(CreateBookDto dto)
        {
            var seller = _sellerRepo.GetByEmail(dto.SellerEmail);
            if (seller is null)
                throw new UnauthorizedAccessException("Solamente los vendedores registrados pueden registrar libros.");

            if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.Author) || dto.Cost <= 0)
                throw new ArgumentException("Los datos del libro son incoherentes (título, autor o costo inválido).");

            // Corrige H-01: Detección real de duplicados
            if (_bookRepo.ExistsDuplicate(dto.Title, dto.Author, dto.SellerEmail))
                throw new InvalidOperationException("El libro ya está registrado en el sistema.");

            var newBook = new BookEntity
            {
                Id = new Random().Next(100, 9999),
                Title = dto.Title.Trim(),
                Author = dto.Author.Trim(),
                Type = dto.Type,
                Cost = dto.Cost,
                SellerEmail = dto.SellerEmail
            };

            _bookRepo.Add(newBook);
            // Corrige ESC-02 (BookService.cs:20): Una única escritura en disco
            _bookRepo.Save();
            return newBook;
        }

        public bool DeleteBook(string rawId, string authenticatedSellerEmail)
        {
            // Corrige DEF-05 (BookService.cs:25): int.TryParse en lugar de int.Parse
            if (!int.TryParse(rawId, out int bookId))
                throw new ArgumentException("El identificador del libro debe ser numérico.", nameof(rawId));

            var book = _bookRepo.GetById(bookId);
            if (book is null)
                throw new KeyNotFoundException("No se puede eliminar un libro que no está registrado.");

            if (!string.Equals(book.SellerEmail, authenticatedSellerEmail, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("El vendedor sólo puede eliminar libros registrados por él.");

            bool deleted = _bookRepo.Delete(bookId);
            if (deleted) _bookRepo.Save();
            return deleted;
        }

        public List<BookEntity> GetAvailableBooks(bool isVerifiedBuyer, string? type = null, string? author = null)
        {
            if (!isVerifiedBuyer)
                throw new UnauthorizedAccessException("El usuario debe estar verificado como comprador.");

            try
            {
                IEnumerable<BookEntity> query = _bookRepo.GetAll();

                if (!string.IsNullOrWhiteSpace(type))
                    query = query.Where(b => b.Type.Equals(type, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(author))
                    query = query.Where(b => b.Author.Contains(author, StringComparison.OrdinalIgnoreCase));

                return query.ToList();
            }
            catch (Exception ex) when (ex is JsonException || ex is IOException)
            {
                // ISO 25010 Fiabilidad -> Recuperabilidad (CP-HU4-04)
                return new List<BookEntity>();
            }
        }
    }

    // =========================================================================
    // 3. SUITE DE PRUEBAS UNITARIAS CRÍTICAS (xUnit + Moq)
    // =========================================================================
    public class BooksyCriticalUnitTests
    {
        // --- HU1: Registrar Perfil ---
        [Theory]
        [Trait("Caso", "CP-HU1-01")]
        [Trait("Enfoque", "CajaNegra")]
        [InlineData("jotero@est.ucab.edu.ve")]
        [InlineData("profesor@ucab.edu.ve")]
        public void IsValidUcabEmail_DominiosInstitucionales_RetornaTrue(string email)
        {
            bool result = UcabProfileValidator.IsValidUcabEmail(email);
            Assert.True(result);
        }

        [Fact]
        [Trait("Caso", "CP-HU1-02")]
        [Trait("Enfoque", "CajaGris")]
        public void RegisterSeller_CorreoSinDominioUcab_LanzaArgumentException()
        {
            var mockRepo = new Mock<ISellerRepository>();
            var service = new RefactoredSellerService(mockRepo.Object);
            var dto = new RegisterSellerDto("Javier Otero", "javier@gmail.com", "ClaveSegura123");

            var ex = Assert.Throws<ArgumentException>(() => service.RegisterSeller(dto));
            Assert.Contains("UCAB", ex.Message);
            mockRepo.Verify(r => r.Save(), Times.Never);
        }

        [Fact]
        [Trait("Caso", "CP-HU1-03")]
        [Trait("Enfoque", "CajaBlanca")]
        public void RegisterSeller_CorreoYaRegistrado_LanzaInvalidOperationException()
        {
            var mockRepo = new Mock<ISellerRepository>();
            mockRepo.Setup(r => r.ExistsEmail("jotero@est.ucab.edu.ve")).Returns(true);
            var service = new RefactoredSellerService(mockRepo.Object);
            var dto = new RegisterSellerDto("Javier Otero", "jotero@est.ucab.edu.ve", "ClaveSegura123");

            Assert.Throws<InvalidOperationException>(() => service.RegisterSeller(dto));
            mockRepo.Verify(r => r.Save(), Times.Never);
        }

        // --- HU2: Registrar Libro ---
        [Fact]
        [Trait("Caso", "CP-HU2-01")]
        [Trait("Enfoque", "CajaGris")]
        public void AddBook_VendedorNoRegistrado_LanzaUnauthorizedAccessException()
        {
            var mockBookRepo = new Mock<IBookRepository>();
            var mockSellerRepo = new Mock<ISellerRepository>();
            mockSellerRepo.Setup(r => r.GetByEmail("inexistente@ucab.edu.ve")).Returns((SellerEntity?)null);

            var service = new RefactoredBookService(mockBookRepo.Object, mockSellerRepo.Object);
            var dto = new CreateBookDto("Cálculo I", "Larson", "Matemáticas", 15.0m, "inexistente@ucab.edu.ve");

            Assert.Throws<UnauthorizedAccessException>(() => service.AddBook(dto));
            mockBookRepo.Verify(r => r.Add(It.IsAny<BookEntity>()), Times.Never);
        }

        [Theory]
        [Trait("Caso", "CP-HU2-03")]
        [Trait("Enfoque", "CajaNegra")]
        [InlineData("", "Sommerville", 15.0)]
        [InlineData("Física I", "", 15.0)]
        [InlineData("Física I", "Serway", -10.0)]
        public void AddBook_DatosIncoherentes_LanzaArgumentException(string title, string author, double cost)
        {
            var mockBookRepo = new Mock<IBookRepository>();
            var mockSellerRepo = new Mock<ISellerRepository>();
            mockSellerRepo.Setup(r => r.GetByEmail("vend01@ucab.edu.ve"))
                          .Returns(new SellerEntity { Email = "vend01@ucab.edu.ve" });

            var service = new RefactoredBookService(mockBookRepo.Object, mockSellerRepo.Object);
            var dto = new CreateBookDto(title, author, "Ciencias", (decimal)cost, "vend01@ucab.edu.ve");

            Assert.Throws<ArgumentException>(() => service.AddBook(dto));
            mockBookRepo.Verify(r => r.Save(), Times.Never);
        }

        // --- HU3: Eliminar Libro ---
        [Fact]
        [Trait("Caso", "CP-HU3-02")]
        [Trait("Enfoque", "CajaGris")]
        public void DeleteBook_LibroDeOtroVendedor_LanzaUnauthorizedAccessException()
        {
            var mockBookRepo = new Mock<IBookRepository>();
            var mockSellerRepo = new Mock<ISellerRepository>();
            mockBookRepo.Setup(r => r.GetById(101))
                        .Returns(new BookEntity { Id = 101, SellerEmail = "vend01@ucab.edu.ve" });

            var service = new RefactoredBookService(mockBookRepo.Object, mockSellerRepo.Object);

            Assert.Throws<UnauthorizedAccessException>(() => service.DeleteBook("101", "vend99@ucab.edu.ve"));
            mockBookRepo.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);
        }

        [Fact]
        [Trait("Caso", "CP-HU3-04")]
        [Trait("Enfoque", "CajaBlanca")]
        public void DeleteBook_CaidaDePersistenciaJson_PropagaIOException()
        {
            var mockBookRepo = new Mock<IBookRepository>();
            var mockSellerRepo = new Mock<ISellerRepository>();
            mockBookRepo.Setup(r => r.GetById(101))
                        .Returns(new BookEntity { Id = 101, SellerEmail = "vend01@ucab.edu.ve" });
            mockBookRepo.Setup(r => r.Delete(101))
                        .Throws(new IOException("Bloqueo de archivo book.json en disco."));

            var service = new RefactoredBookService(mockBookRepo.Object, mockSellerRepo.Object);

            Assert.Throws<IOException>(() => service.DeleteBook("101", "vend01@ucab.edu.ve"));
        }

        // --- HU4: Consultar Libro ---
        [Fact]
        [Trait("Caso", "CP-HU4-02")]
        [Trait("Enfoque", "CajaNegra")]
        public void GetAvailableBooks_FiltroPorTipoYAutor_RetornaCoincidenciaExacta()
        {
            var mockBookRepo = new Mock<IBookRepository>();
            var mockSellerRepo = new Mock<ISellerRepository>();
            mockBookRepo.Setup(r => r.GetAll()).Returns(new List<BookEntity>
            {
                new() { Id = 1, Title = "Ingeniería del Software", Author = "Sommerville", Type = "Informática" },
                new() { Id = 2, Title = "Cálculo I", Author = "Larson", Type = "Matemáticas" },
                new() { Id = 3, Title = "Clean Code", Author = "Robert C. Martin", Type = "Informática" }
            });

            var service = new RefactoredBookService(mockBookRepo.Object, mockSellerRepo.Object);
            var result = service.GetAvailableBooks(isVerifiedBuyer: true, type: "Informática", author: "Sommerville");

            Assert.Single(result);
            Assert.Equal("Ingeniería del Software", result[0].Title);
        }

        [Fact]
        [Trait("Caso", "CP-HU4-04")]
        [Trait("Enfoque", "CajaBlanca")]
        public void GetAvailableBooks_FalloJsonCorrupto_RecuperaConColeccionVacia()
        {
            var mockBookRepo = new Mock<IBookRepository>();
            var mockSellerRepo = new Mock<ISellerRepository>();
            mockBookRepo.Setup(r => r.GetAll()).Throws(new JsonException("Unexpected token in book.json"));

            var service = new RefactoredBookService(mockBookRepo.Object, mockSellerRepo.Object);
            var result = service.GetAvailableBooks(isVerifiedBuyer: true);

            Assert.NotNull(result);
            Assert.Empty(result);
        }
    }
}