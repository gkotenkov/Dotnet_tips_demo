using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;

public static class EfCoreExamples
{
    public static void Run()
    {
        Console.WriteLine("=== 1. Joins — navigation properties vs manual Join ===");
        JoinsExample();

        Console.WriteLine("\n=== 2. N+1 problem ===");
        NPlusOneExample();

        Console.WriteLine("\n=== 3. AsSplitQuery — fighting cartesian explosion ===");
        AsSplitQueryExample();

        Console.WriteLine("\n=== 4. AsNoTracking — fast reads ===");
        AsNoTrackingExample();

        Console.WriteLine("\n=== 5. ExecuteUpdate / ExecuteDelete — bulk operations ===");
        ExecuteUpdateDeleteExample();

        Console.WriteLine("\n=== 6. Query Filters — global filters ===");
        QueryFiltersExample();

        Console.WriteLine("\n=== 7. JSON columns ===");
        JsonColumnExample();

        Console.WriteLine("\n=== 8. Vector Search (pgvector-style) ===");
        VectorSearchConcept();
    }

    // ============================================================
    //  Models
    // ============================================================

    public class Author
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public bool IsDeleted { get; set; }

        public List<Book> Books { get; set; } = [];
    }

    public class Book
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public int AuthorId { get; set; }
        public decimal Price { get; set; }
        public bool IsDeleted { get; set; }

        public Author Author { get; set; } = null!;
        public List<Tag> Tags { get; set; } = [];
        public List<Review> Reviews { get; set; } = [];

        // JSON column
        public BookMetadata? Metadata { get; set; }
    }

    public class Tag
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public List<Book> Books { get; set; } = [];
    }

    public class Review
    {
        public int Id { get; set; }
        public int BookId { get; set; }
        public string Text { get; set; } = "";
        public int Rating { get; set; }
    }

    // Stored as JSON inside a Book column
    public class BookMetadata
    {
        public string? Isbn { get; set; }
        public int PageCount { get; set; }
        public List<string> Keywords { get; set; } = [];
    }

    // ============================================================
    //  DbContext
    // ============================================================

    public class DemoContext : DbContext
    {
        public DbSet<Author> Authors => Set<Author>();
        public DbSet<Book> Books => Set<Book>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<Review> Reviews => Set<Review>();

        public DemoContext(DbContextOptions<DemoContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Many-to-many Book <-> Tag
            modelBuilder.Entity<Book>()
                .HasMany(b => b.Tags)
                .WithMany(t => t.Books);

            // JSON column
            modelBuilder.Entity<Book>()
                .OwnsOne(b => b.Metadata, b => b.ToJson());
        }
    }

    // Separate context with Query Filters — EF caches model per type,
    // so you can't toggle filters via a flag in a single context type
    public class FilteredDemoContext : DbContext
    {
        public DbSet<Author> Authors => Set<Author>();
        public DbSet<Book> Books => Set<Book>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<Review> Reviews => Set<Review>();

        public FilteredDemoContext(DbContextOptions<FilteredDemoContext> options)
            : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Book>()
                .HasMany(b => b.Tags)
                .WithMany(t => t.Books);

            modelBuilder.Entity<Book>()
                .OwnsOne(b => b.Metadata, b => b.ToJson());

            // Query Filters (soft delete)
            modelBuilder.Entity<Author>().HasQueryFilter(a => !a.IsDeleted);
            modelBuilder.Entity<Book>().HasQueryFilter(b => !b.IsDeleted);
        }
    }

    // ============================================================
    //  Helper: create context with data
    // ============================================================

    static DemoContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<DemoContext>()
            .UseSqlite("DataSource=:memory:")
            .LogTo(sql => { /* silent */ })
            .Options;

        var ctx = new DemoContext(options);
        ctx.Database.OpenConnection();
        ctx.Database.EnsureCreated();
        return ctx;
    }

    

    static void SeedData(DbContext ctx)
    {
        var tagCsharp = new Tag { Name = "C#" };
        var tagPerf = new Tag { Name = "Performance" };
        var tagWeb = new Tag { Name = "Web" };

        var tolkien = new Author
        {
            Name = "Tolkien",
            Books =
            [
                new Book
                {
                    Title = "Lord of the Rings", Price = 599,
                    Tags = [tagCsharp],
                    Reviews =
                    [
                        new Review { Text = "Masterpiece!", Rating = 5 },
                        new Review { Text = "Too long to read", Rating = 3 },
                    ],
                    Metadata = new BookMetadata
                    {
                        Isbn = "978-0-261-10325-4",
                        PageCount = 1200,
                        Keywords = ["fantasy", "epic", "ring"]
                    }
                },
                new Book
                {
                    Title = "The Hobbit", Price = 399,
                    Tags = [tagPerf, tagWeb],
                    Reviews =
                    [
                        new Review { Text = "Great book", Rating = 5 },
                    ],
                    Metadata = new BookMetadata
                    {
                        Isbn = "978-0-261-10295-0",
                        PageCount = 300,
                        Keywords = ["fantasy", "adventure"]
                    }
                },
            ]
        };

        var martin = new Author
        {
            Name = "Martin",
            Books =
            [
                new Book
                {
                    Title = "A Game of Thrones", Price = 499,
                    Tags = [tagCsharp, tagWeb],
                    Reviews =
                    [
                        new Review { Text = "Brutal but brilliant", Rating = 4 },
                    ],
                    Metadata = new BookMetadata
                    {
                        Isbn = "978-0-553-10354-0",
                        PageCount = 800,
                        Keywords = ["fantasy", "politics", "dragons"]
                    }
                },
            ]
        };

        var deletedAuthor = new Author
        {
            Name = "Deleted Author",
            IsDeleted = true,
            Books =
            [
                new Book { Title = "Deleted Book", Price = 100, IsDeleted = true }
            ]
        };

        ctx.Set<Author>().AddRange(tolkien, martin, deletedAuthor);
        ctx.SaveChanges();
    }

    // ============================================================
    //  1. Joins
    // ============================================================

    static void JoinsExample()
    {
        using var ctx = CreateContext();
        SeedData(ctx);

        // --- INNER JOIN ---

        // Include — loads the FULL related entity (all columns)
        // SQL: SELECT b.*, a.* FROM Books b INNER JOIN Authors a ON b.AuthorId = a.Id
        var withInclude = ctx.Books
            .Include(b => b.Author)
            .ToList();

        Console.WriteLine("Include (full Author object loaded):");
        foreach (var b in withInclude)
            Console.WriteLine($"  {b.Title} — {b.Author.Name} (Author.Id={b.Author.Id})");

        // Select (projection) — loads ONLY the specified fields
        // Include is IGNORED when Select is present — Select controls what's loaded
        // SQL: SELECT b.Title, a.Name FROM Books b INNER JOIN Authors a ON b.AuthorId = a.Id
        var nav = ctx.Books
            .Select(b => new { b.Title, Author = b.Author.Name })
            .ToList();

        Console.WriteLine("Select (projection — only needed fields, Include ignored):");
        foreach (var b in nav)
            Console.WriteLine($"  {b.Title} — {b.Author}");

        // Manual Join() — use when there's NO navigation property
        // (e.g. cross-context tables, legacy DB, no FK in model)
        // SQL: same INNER JOIN
        var manual = ctx.Books
            .Join(ctx.Authors,
                book => book.AuthorId,
                author => author.Id,
                (book, author) => new { book.Title, Author = author.Name })
            .ToList();

        Console.WriteLine("INNER JOIN (manual Join — no navigation available):");
        foreach (var b in manual)
            Console.WriteLine($"  {b.Title} — {b.Author}");

        // --- LEFT JOIN (.NET 9+) ---
        // Returns ALL authors, even those without books
        // SQL: SELECT a.Name, b.Title FROM Authors a LEFT JOIN Books b ON a.Id = b.AuthorId
        var left = ctx.Authors
            .LeftJoin(ctx.Books,
                author => author.Id,
                book => book.AuthorId,
                (author, book) => new
                {
                    Author = author.Name,
                    Book = book != null ? book.Title : "(no books)"
                })
            .ToList();

        Console.WriteLine("LEFT JOIN (LeftJoin — .NET 9+):");
        foreach (var r in left)
            Console.WriteLine($"  {r.Author} — {r.Book}");

        // --- RIGHT JOIN (.NET 9+) ---
        // Returns ALL books, even those without an author
        // SQL: SELECT b.Title, a.Name FROM Authors a RIGHT JOIN Books b ON a.Id = b.AuthorId
        var right = ctx.Authors
            .RightJoin(ctx.Books,
                author => author.Id,
                book => book.AuthorId,
                (author, book) => new
                {
                    Book = book.Title,
                    Author = author != null ? author.Name : "(no author)"
                })
            .ToList();

        Console.WriteLine("RIGHT JOIN (RightJoin — .NET 9+):");
        foreach (var r in right)
            Console.WriteLine($"  {r.Book} — {r.Author}");

        // --- When to use what ---
        Console.WriteLine();
        Console.WriteLine("When to use:");
        Console.WriteLine("  Navigation (b.Author.Name)  → default choice, cleanest, EF manages JOINs");
        Console.WriteLine("  Manual Join()               → no navigation property (legacy DB, cross-context)");
        Console.WriteLine("  LeftJoin()                  → need ALL rows from left side, even without match");
        Console.WriteLine("  RightJoin()                 → need ALL rows from right side, even without match");
    }

    // ============================================================
    //  2. N+1 problem
    // ============================================================

    static void NPlusOneExample()
    {
        using var ctx = CreateContext();
        SeedData(ctx);

        // -------------------------------------------------------
        // EF Core has 3 loading strategies for related data:
        //   1. Eager loading  — Include() / ThenInclude()
        //   2. Explicit loading — Entry().Collection().Load()
        //   3. Lazy loading   — auto-load on property access (needs setup)
        //
        // + Projection (Select) — not a "loading strategy" per se,
        //   but often the best choice.
        // -------------------------------------------------------

        // --- Problem: no loading strategy → navigations are empty ---
        Console.WriteLine("No loading strategy (navigations empty):");
        var authors = ctx.Authors.AsNoTracking().ToList();
        foreach (var a in authors)
            Console.WriteLine($"  {a.Name}: books = {a.Books.Count}");  // 0!

        // --- 1. Eager loading — Include (single query with JOIN) ---
        // Loads related data in the SAME query
        // SQL: SELECT a.*, b.* FROM Authors a LEFT JOIN Books b ON a.Id = b.AuthorId
        Console.WriteLine("1. Eager loading (Include):");
        var eager = ctx.Authors
            .Include(a => a.Books)
            .ToList();

        foreach (var a in eager)
            Console.WriteLine($"  {a.Name}: books = {a.Books.Count}");

        // ThenInclude — chain deeper levels
        // SQL: Authors JOIN Books JOIN Reviews (all in one query)
        Console.WriteLine("   Eager loading (Include + ThenInclude):");
        var deep = ctx.Authors
            .Include(a => a.Books)
                .ThenInclude(b => b.Reviews)
            .ToList();

        foreach (var a in deep)
            foreach (var b in a.Books)
                Console.WriteLine($"  {a.Name} → {b.Title}: {b.Reviews.Count} reviews");

        // --- 2. Explicit loading — load on demand, but manually ---
        // Useful when you decide AFTER the initial query what to load
        Console.WriteLine("2. Explicit loading (Entry.Collection.Load):");
        var tolkien = ctx.Authors.First(a => a.Name == "Tolkien");
        // Books are NOT loaded yet
        Console.WriteLine($"  Before Load: {tolkien.Name} books = {tolkien.Books.Count}"); // 0

        // Now explicitly load books for this specific author
        // SQL: SELECT * FROM Books WHERE AuthorId = @id
        ctx.Entry(tolkien).Collection(a => a.Books).Load();
        Console.WriteLine($"  After  Load: {tolkien.Name} books = {tolkien.Books.Count}"); // loaded!

        // Can also filter what you load:
        ctx.Entry(tolkien).Collection(a => a.Books)
            .Query()
            .Where(b => b.Price > 400)
            .Load();

        // --- 3. Lazy loading ---
        // Auto-loads navigations on first access — convenient but dangerous
        // Requires:
        //   1) NuGet: Microsoft.EntityFrameworkCore.Proxies
        //   2) .UseLazyLoadingProxies() in DbContext options
        //   3) Navigation properties must be 'virtual'
        //
        //   public class Author {
        //       public virtual List<Book> Books { get; set; }  // virtual!
        //   }
        //
        //   var options = new DbContextOptionsBuilder<DemoContext>()
        //       .UseLazyLoadingProxies()  // enable proxies
        //       .UseSqlite(connString)
        //       .Options;
        //
        // Then this "just works":
        //   var author = ctx.Authors.First();
        //   var count = author.Books.Count;  // SQL fires HERE, on access!
        //
        // DANGER — N+1 problem:
        //   foreach (var a in ctx.Authors.ToList())   // 1 query
        //       Console.WriteLine(a.Books.Count);      // N queries! (one per author)
        //
        Console.WriteLine("3. Lazy loading — not configured in this demo (needs Proxies package)");
        Console.WriteLine("   Convenient but causes N+1 if used in loops!");

        // --- 4. Projection (Select) — often the best approach ---
        // Not a loading strategy, but avoids the problem entirely
        // Loads ONLY the columns you need — no tracking, no extra data
        // SQL: SELECT a.Name, (SELECT COUNT(*) FROM Books WHERE AuthorId = a.Id), ...
        Console.WriteLine("4. Projection (Select) — only needed data:");
        var projected = ctx.Authors
            .Select(a => new
            {
                a.Name,
                BookCount = a.Books.Count,
                BookTitles = a.Books.Select(b => b.Title).ToList()
            })
            .ToList();

        foreach (var a in projected)
            Console.WriteLine($"  {a.Name}: [{string.Join(", ", a.BookTitles)}]");

        // --- Summary ---
        Console.WriteLine();
        Console.WriteLine("Loading strategies:");
        Console.WriteLine("  Eager   (Include)     → know upfront what you need, single query");
        Console.WriteLine("  Explicit (Load)       → decide later what to load, controlled queries");
        Console.WriteLine("  Lazy    (virtual+Proxy)→ convenient but N+1 trap, avoid in loops");
        Console.WriteLine("  Select  (projection)  → best for read-only: minimal data, no tracking");
    }

    // ============================================================
    //  3. AsSplitQuery
    // ============================================================

    static void AsSplitQueryExample()
    {
        using var ctx = CreateContext();
        SeedData(ctx);

        // Single query (default) — cartesian explosion
        // Book x Tags x Reviews → rows are duplicated!
        //
        // Example: Book has 2 tags and 3 reviews → 2 x 3 = 6 rows instead of 5:
        //
        //   Book              | Tag          | Review
        //   ------------------+--------------+---------------------
        //   Lord of the Rings | C#           | Masterpiece!          ← tag1 x review1
        //   Lord of the Rings | C#           | Too long to read      ← tag1 x review2
        //   Lord of the Rings | C#           | Great                 ← tag1 x review3
        //   Lord of the Rings | Performance  | Masterpiece!          ← tag2 x review1 (duplicate!)
        //   Lord of the Rings | Performance  | Too long to read      ← tag2 x review2 (duplicate!)
        //   Lord of the Rings | Performance  | Great                 ← tag2 x review3 (duplicate!)
        //
        // With 5 tags and 10 reviews → 50 rows instead of 15!
        // EF deduplicates rows in memory — result is correct,
        // but the DB sends a lot of redundant data over the wire.
        // Upside: single query = atomic, data is consistent (snapshot).
        Console.WriteLine("Single query (default):");
        var singleQuery = ctx.Books
            .Include(b => b.Tags)
            .Include(b => b.Reviews)
            .ToList();

        foreach (var b in singleQuery)
            Console.WriteLine($"  {b.Title}: {b.Tags.Count} tags, {b.Reviews.Count} reviews");

        // AsSplitQuery — splits into separate SELECTs, no duplication
        //
        // Query 1 (Books + Tags):          Query 2 (Books + Reviews):
        //   Book              | Tag           Book              | Review
        //   ------------------+----------     ------------------+------------------
        //   Lord of the Rings | C#            Lord of the Rings | Masterpiece!
        //   Lord of the Rings | Performance   Lord of the Rings | Too long to read
        //                                     Lord of the Rings | Great
        //
        // 2 + 3 = 5 rows total instead of 6!
        // EF combines results from separate queries in memory.
        // Downside: data can CHANGE between queries — no atomicity!
        // (e.g. a review is added between Query 1 and Query 2)
        Console.WriteLine("AsSplitQuery (separate queries):");
        var splitQuery = ctx.Books
            .Include(b => b.Tags)
            .Include(b => b.Reviews)
            .AsSplitQuery()
            .ToList();

        foreach (var b in splitQuery)
            Console.WriteLine($"  {b.Title}: {b.Tags.Count} tags, {b.Reviews.Count} reviews");

        Console.WriteLine("When to use AsSplitQuery:");
        Console.WriteLine("  -> Multiple Includes on collections");
        Console.WriteLine("  -> Data starts duplicating (cartesian explosion)");
    }

    // ============================================================
    //  4. AsNoTracking
    // ============================================================

    static void AsNoTrackingExample()
    {
        using var ctx = CreateContext();
        SeedData(ctx);

        // By default EF tracks all loaded entities
        var tracked = ctx.Books.First();
        Console.WriteLine($"Tracked:   IsTracked = {ctx.Entry(tracked).State != EntityState.Detached}");

        // AsNoTracking — EF doesn't track changes
        var untracked = ctx.Books.AsNoTracking().First();
        Console.WriteLine($"Untracked: IsTracked = {ctx.Entry(untracked).State != EntityState.Detached}");

        // AsNoTrackingWithIdentityResolution — no tracking, but deduplicates objects
        var books = ctx.Books
            .Include(b => b.Author)
            .AsNoTrackingWithIdentityResolution()
            .ToList();

        // Two books by the same author → single Author object
        var authors = books.Select(b => b.Author).Distinct().ToList();
        Console.WriteLine($"AsNoTrackingWithIdentityResolution: {books.Count} books, {authors.Count} unique authors");

        Console.WriteLine("When to use:");
        Console.WriteLine("  AsNoTracking             -> read-only queries, APIs, reports");
        Console.WriteLine("  WithIdentityResolution   -> read-only, but need relations without duplicates");
        Console.WriteLine("  Default (tracked)        -> when you'll modify and SaveChanges()");
    }

    // ============================================================
    //  5. ExecuteUpdate / ExecuteDelete
    // ============================================================

    static void ExecuteUpdateDeleteExample()
    {
        using var ctx = CreateContext();
        SeedData(ctx);

        Console.WriteLine($"Books before: {ctx.Books.Count()}");

        // -------------------------------------------------------
        // Traditional way: Load → Modify → SaveChanges
        // -------------------------------------------------------
        // Step 1: SELECT * FROM Books WHERE Price > 400  (loads ALL columns into memory)
        // Step 2: Change Tracker detects modifications
        // Step 3: UPDATE Books SET Price = @p WHERE Id = @id  (one UPDATE per entity!)
        var expensiveBooks = ctx.Books.Where(b => b.Price > 400).ToList();
        foreach (var book in expensiveBooks)
            book.Price *= 1.1m;
        ctx.SaveChanges();

        Console.WriteLine($"Traditional: raised price for {expensiveBooks.Count} books (1 SELECT + {expensiveBooks.Count} UPDATEs)");

        // Step 1: SELECT * FROM Books WHERE Price < 100  (loads into memory)
        // Step 2: ctx.Remove() for each entity
        // Step 3: DELETE FROM Books WHERE Id = @id  (one DELETE per entity!)
        var cheapBooks = ctx.Books.Where(b => b.Price < 100).ToList();
        ctx.RemoveRange(cheapBooks);
        ctx.SaveChanges();

        Console.WriteLine($"Traditional: deleted {cheapBooks.Count} books (1 SELECT + {cheapBooks.Count} DELETEs)");

        // -------------------------------------------------------
        // ExecuteUpdate / ExecuteDelete (.NET 7+) — single SQL, no loading
        // -------------------------------------------------------
        // Single SQL: UPDATE Books SET Price = Price * 1.1 WHERE Price > 400
        // No SELECT, no loading, no Change Tracker — just one UPDATE
        int updated = ctx.Books
            .Where(b => b.Price > 400)
            .ExecuteUpdate(b => b
                .SetProperty(x => x.Price, x => x.Price * 1.1m));

        Console.WriteLine($"ExecuteUpdate: raised price for {updated} books (1 SQL statement)");

        // Single SQL: DELETE FROM Books WHERE Price < 200
        int deleted = ctx.Books
            .Where(b => b.Price < 200)
            .ExecuteDelete();

        Console.WriteLine($"ExecuteDelete: deleted {deleted} books (1 SQL statement)");
        Console.WriteLine($"Books after:  {ctx.Books.Count()}");

        // -------------------------------------------------------
        // Comparison
        // -------------------------------------------------------
        //
        //                     | Traditional (Load+SaveChanges)  | ExecuteUpdate/Delete
        //   ------------------+---------------------------------+-------------------------
        //   SQL queries       | 1 SELECT + N UPDATEs/DELETEs    | 1 single UPDATE/DELETE
        //   Memory            | Loads all entities              | Nothing loaded
        //   Change Tracker    | Used (detects changes)          | Bypassed
        //   Validation/events | SaveChanges events fire         | No events, no interceptors
        //   Navigation fixup  | Yes (related entities updated)  | No (in-memory state stale)
        //   When to use       | Single entity, need validation  | Bulk operations, performance
        //
        Console.WriteLine();
        Console.WriteLine("Traditional: safe, fires events, updates in-memory state");
        Console.WriteLine("ExecuteUpdate/Delete: fast, single SQL, but bypasses Change Tracker");
    }

    // ============================================================
    //  6. Query Filters (global filters)
    // ============================================================

    static FilteredDemoContext CreateFilteredContext()
    {
        var options = new DbContextOptionsBuilder<FilteredDemoContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        var ctx = new FilteredDemoContext(options);
        ctx.Database.OpenConnection();
        ctx.Database.EnsureCreated();
        return ctx;
    }

    static void QueryFiltersExample()
    {
        using var ctx = CreateFilteredContext();
        SeedData(ctx);

        // Query Filter is configured in DbContext.OnModelCreating:
        //
        //   protected override void OnModelCreating(ModelBuilder modelBuilder)
        //   {
        //       modelBuilder.Entity<Author>().HasQueryFilter(a => !a.IsDeleted);
        //       modelBuilder.Entity<Book>().HasQueryFilter(b => !b.IsDeleted);
        //   }
        //
        // After this, EF automatically appends WHERE IsDeleted = 0 to EVERY query.
        // You don't need to remember to add it — it's always there.

        // SQL: SELECT * FROM Authors WHERE IsDeleted = 0
        var authors = ctx.Authors.ToList();
        Console.WriteLine($"Authors (with filter):    {authors.Count}");  // without "Deleted Author"
        foreach (var a in authors)
            Console.WriteLine($"  {a.Name}");

        // IgnoreQueryFilters — disables ALL filters (can't pick which one)
        var allAuthors = ctx.Authors.IgnoreQueryFilters().ToList();
        Console.WriteLine($"Authors (without filter): {allAuthors.Count}");  // all, including deleted
        foreach (var a in allAuthors)
            Console.WriteLine($"  {a.Name}{(a.IsDeleted ? " [DELETED]" : "")}");

        // -------------------------------------------------------
        // EF Core 10: Named Query Filters — toggle filters selectively
        // -------------------------------------------------------
        // Before EF Core 10:
        //   - Only ONE filter per entity (second call replaces first)
        //   - IgnoreQueryFilters() disables ALL filters — can't keep one and disable another
        //
        // EF Core 10 — named filters:
        //
        //   protected override void OnModelCreating(ModelBuilder modelBuilder)
        //   {
        //       modelBuilder.Entity<Author>()
        //           .HasQueryFilter("SoftDelete", a => !a.IsDeleted)
        //           .HasQueryFilter("Tenant", a => a.TenantId == _tenantId);
        //   }
        //
        //   // Disable only soft delete, keep tenant filter active:
        //   ctx.Authors.IgnoreQueryFilter("SoftDelete").ToList();
        //
        //   // Disable only tenant filter:
        //   ctx.Authors.IgnoreQueryFilter("Tenant").ToList();
        //
        //   // Disable all (same as before):
        //   ctx.Authors.IgnoreQueryFilters().ToList();

        Console.WriteLine("Query Filters are ideal for:");
        Console.WriteLine("  -> Soft delete (IsDeleted)");
        Console.WriteLine("  -> Multi-tenancy (TenantId == currentTenant)");
        Console.WriteLine("  -> Row-level security");
        Console.WriteLine("  -> EF Core 10: named filters — disable selectively with IgnoreQueryFilter(\"name\")");
    }

    // ============================================================
    //  7. JSON columns
    // ============================================================

    static void JsonColumnExample()
    {
        using var ctx = CreateContext();
        SeedData(ctx);

        // JSON column — entire Metadata object stored as JSON in a single column
        var books = ctx.Books.ToList();
        Console.WriteLine("Books with JSON metadata:");
        foreach (var b in books.Where(b => b.Metadata != null))
        {
            Console.WriteLine($"  {b.Title}:");
            Console.WriteLine($"    ISBN:     {b.Metadata!.Isbn}");
            Console.WriteLine($"    Pages:    {b.Metadata.PageCount}");
            Console.WriteLine($"    Keywords: [{string.Join(", ", b.Metadata.Keywords)}]");
        }

        // You can filter by JSON fields!
        var bigBooks = ctx.Books
            .Where(b => b.Metadata != null && b.Metadata.PageCount > 500)
            .Select(b => new { b.Title, b.Metadata!.PageCount })
            .ToList();

        Console.WriteLine("Books > 500 pages (filter by JSON field):");
        foreach (var b in bigBooks)
            Console.WriteLine($"  {b.Title}: {b.PageCount} pages");

        // Updating JSON — modify a field, SaveChanges updates the column
        var book = ctx.Books.First(b => b.Metadata != null);
        book.Metadata!.PageCount = 9999;
        ctx.SaveChanges();

        var reloaded = ctx.Books.AsNoTracking().First(b => b.Id == book.Id);
        Console.WriteLine($"After JSON update: {reloaded.Title} -> {reloaded.Metadata!.PageCount} pages");

        Console.WriteLine("JSON columns — when:");
        Console.WriteLine("  -> Semi-structured data (metadata, settings)");
        Console.WriteLine("  -> No need for a separate table");
        Console.WriteLine("  -> PostgreSQL jsonb / SQLite json / SQL Server json");
    }

    // ============================================================
    //  8. Vector Search (concept)
    // ============================================================

    static void VectorSearchConcept()
    {
        // Vector search requires pgvector (PostgreSQL) — showing the concept here
        Console.WriteLine("Vector Search — semantic similarity search");
        Console.WriteLine();
        Console.WriteLine("Setup:");
        Console.WriteLine("  dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL");
        Console.WriteLine("  dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL.NodaTime");
        Console.WriteLine("  -- In PostgreSQL: CREATE EXTENSION vector;");
        Console.WriteLine();

        // Model (what it would look like):
        Console.WriteLine("Model:");
        Console.WriteLine("""
          public class Article
          {
              public int Id { get; set; }
              public string Title { get; set; }
              public string Content { get; set; }
              public Vector Embedding { get; set; } // pgvector type
          }
        """);

        Console.WriteLine("DbContext:");
        Console.WriteLine("""
          modelBuilder.Entity<Article>()
              .Property(a => a.Embedding)
              .HasColumnType("vector(1536)");   // OpenAI ada-002 dimensions

          // Index for fast search
          modelBuilder.HasIndex(a => a.Embedding)
              .HasMethod("ivfflat")              // or hnsw
              .HasOperators("vector_cosine_ops");
        """);

        Console.WriteLine("Query — nearest neighbors:");
        Console.WriteLine("""
          var searchVector = await GetEmbeddingFromOpenAI("C# performance tips");

          var similar = await ctx.Articles
              .OrderBy(a => a.Embedding.CosineDistance(searchVector))
              .Take(5)
              .ToListAsync();

          // SQL: SELECT * FROM articles ORDER BY embedding <=> $1 LIMIT 5
        """);

        Console.WriteLine("Use cases:");
        Console.WriteLine("  -> Semantic search (by meaning, not keywords)");
        Console.WriteLine("  -> RAG (Retrieval-Augmented Generation) for LLMs");
        Console.WriteLine("  -> Similar product/article recommendations");
        Console.WriteLine("  -> Duplicate detection");
    }
}
