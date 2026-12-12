using System;
using System.Collections.Generic;
using System.Linq;

namespace LibraryDiagram
{
    public interface IIdentifiable
    {
        string Id { get; }
        string GetDisplayName();
    }

    public interface IFineCalculator
    {
        decimal Calculate(DateTime dueDate, DateTime returnDate);
    }

    public abstract class Person : IIdentifiable
    {
        public string Id { get; }
        public string FullName { get; protected set; }

        protected Person(string id, string fullName)
        {
            Id = id;
            FullName = fullName;
        }

        public abstract string GetDisplayName();
    }

    public class Author : Person
    {
        private readonly HashSet<Book> _books = new();
        public IReadOnlyCollection<Book> Books => _books;

        public Author(string id, string fullName) : base(id, fullName) { }

        public override string GetDisplayName() => $"Author '{FullName}'";

        internal void AddBook(Book book) => _books.Add(book);
    }

    public class Member : Person
    {
        public int MaxActiveLoans { get; set; } = 5;

        public Member(string id, string fullName) : base(id, fullName) { }

        public override string GetDisplayName() => $"Member '{FullName}'";
    }

    public class Book : IIdentifiable
    {
        private readonly List<BookCopy> _copies = new();

        private readonly HashSet<Author> _authors = new();

        public string Id { get; }
        public string Title { get; }

        public Book(string id, string title)
        {
            Id = id;
            Title = title;
        }

        public IReadOnlyCollection<BookCopy> Copies => _copies;
        public IReadOnlyCollection<Author> Authors => _authors;

        public string GetDisplayName() => $"Book '{Title}' [{Id}]";

        public BookCopy AddCopy(string inventoryNumber)
        {
            var copy = new BookCopy(this, inventoryNumber);
            _copies.Add(copy);
            return copy;
        }

        public void AddAuthor(Author author)
        {
            if (_authors.Add(author))
                author.AddBook(this);
        }

        public int AvailableCopiesCount() =>
            _copies.Count(c => !c.IsOnLoan && !c.IsReserved);
    }

    public class BookCopy
    {
        public string InventoryNumber { get; }
        public Book Owner { get; }
        public bool IsOnLoan { get; internal set; }
        public bool IsReserved { get; internal set; }

        internal BookCopy(Book owner, string inventoryNumber)
        {
            Owner = owner ?? throw new ArgumentNullException(nameof(owner));
            InventoryNumber = inventoryNumber;
        }

        public override string ToString() =>
            $"Copy#{InventoryNumber} of '{Owner.Title}'";
    }

    public class Library
    {
        private readonly List<Book> _books = new();
        private readonly List<Member> _members = new();

        public string Name { get; }

        public Library(string name) => Name = name;

        public IReadOnlyCollection<Book> Books => _books;
        public IReadOnlyCollection<Member> Members => _members;

        public void AddBook(Book book) => _books.Add(book);
        public bool RemoveBook(Book book) => _books.Remove(book);

        public void RegisterMember(Member member) => _members.Add(member);

        public IEnumerable<Book> FindByAuthor(Author author) =>
            _books.Where(b => b.Authors.Contains(author));
    }

    public class Loan
    {
        public Member Member { get; }
        public BookCopy Copy { get; }
        public DateTime DueDate { get; }

        public Loan(Member member, BookCopy copy, DateTime dueDate)
        {
            Member = member;
            Copy = copy;
            DueDate = dueDate;
            copy.IsOnLoan = true;
        }

        public decimal CalculateFine(IFineCalculator calculator, DateTime returnDate)
            => calculator.Calculate(DueDate, returnDate);
    }

    public class Reservation
    {
        public Member Member { get; }
        public Book Book { get; }
        public DateTime CreatedAt { get; }
        public DateTime ExpiresAt { get; }

        public Reservation(Member member, Book book, DateTime createdAt, TimeSpan ttl)
        {
            Member = member;
            Book = book;
            CreatedAt = createdAt;
            ExpiresAt = createdAt + ttl;
        }

        public bool IsExpired(DateTime now) => now > ExpiresAt;
    }

    public class StandardFineCalculator : IFineCalculator
    {
        public decimal PerDay { get; init; } = 1.5m;

        public decimal Calculate(DateTime dueDate, DateTime returnDate)
        {
            if (returnDate <= dueDate) return 0m;
            return (returnDate - dueDate).Days * PerDay;
        }
    }

    public static class Program
    {
        public static void Main()
        {
            var library = new Library("Central");

            var tolkien = new Author("A1", "J.R.R. Tolkien");
            var book = new Book("B1", "The Hobbit");
            book.AddAuthor(tolkien);

            library.AddBook(book);

            var copy1 = book.AddCopy("INV-001");
            var copy2 = book.AddCopy("INV-002");

            var alice = new Member("M1", "Alice");
            library.RegisterMember(alice);

            var loan = new Loan(alice, copy1, DateTime.Now.AddDays(14));

            var reservation = new Reservation(alice, book, DateTime.Now, TimeSpan.FromDays(2));

            Console.WriteLine($"Available copies: {book.AvailableCopiesCount()}");

            IFineCalculator calc = new StandardFineCalculator();
            var fine = loan.CalculateFine(calc, DateTime.Now.AddDays(20));
            Console.WriteLine($"Fine: {fine:F2}");

            library.RemoveBook(book);
            Console.WriteLine($"After removal: {book.GetDisplayName()} still exists");
            Console.WriteLine($"Copies still alive: {book.Copies.Count}");

            Console.WriteLine($"Books by {tolkien.FullName}: {library.FindByAuthor(tolkien).Count()}");
            Console.WriteLine($"Reservation expired in 3 days: {reservation.IsExpired(DateTime.Now.AddDays(3))}");
        }
    }
}