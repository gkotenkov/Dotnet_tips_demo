public static class RecordExamples
{
    public static void Run()
    {
        Console.WriteLine("=== 1. record vs class: value-based equality ===");
        ValueEquality();

        Console.WriteLine("\n=== 2. with-expressions (non-destructive mutation) ===");
        WithExpressions();

        Console.WriteLine("\n=== 3. Positional records (compact syntax) ===");
        PositionalRecords();

        Console.WriteLine("\n=== 4. record struct vs record class ===");
        RecordStructVsClass();

        Console.WriteLine("\n=== 5. Deconstruction ===");
        Deconstruction();

        Console.WriteLine("\n=== 6. Record inheritance ===");
        Inheritance();

        Console.WriteLine("\n=== 7. ToString — automatic pretty print ===");
        AutoToString();

        Console.WriteLine("\n=== 8. record as Dictionary key ===");
        RecordAsDictionaryKey();

        Console.WriteLine("\n=== 9. Reference type (class) as record field ===");
        ReferenceTypeField();

        Console.WriteLine("\n=== 10. Methods in records ===");
        MethodsInRecords();
    }

    // -------------------------------------------------------
    // 1. Value-based equality — the main feature of record
    // -------------------------------------------------------
    record Person(string Name, int Age);

    // Regular class for comparison
    class PersonClass
    {
        public required string Name { get; init; }
        public int Age { get; init; }
    }

    static void ValueEquality()
    {
        var r1 = new Person("Alice", 30);
        var r2 = new Person("Alice", 30);
        Console.WriteLine($"record:  r1 == r2 → {r1 == r2}");   // True

        var c1 = new PersonClass { Name = "Alice", Age = 30 };
        var c2 = new PersonClass { Name = "Alice", Age = 30 };
        Console.WriteLine($"class:   c1 == c2 → {c1 == c2}");   // False
    }

    // -------------------------------------------------------
    // 2. with-expressions — copy with modifications
    // -------------------------------------------------------
    static void WithExpressions()
    {
        var original = new Person("Alice", 30);
        var older = original with { Age = 31 }; // new Person("Alice", 31);

        Console.WriteLine($"original: {original}");
        Console.WriteLine($"older:    {older}");
        Console.WriteLine($"Different objects? {!ReferenceEquals(original, older)}");
    }

    // -------------------------------------------------------
    // 3. Positional records — compact syntax
    // -------------------------------------------------------
    record Point(double X, double Y);

    // Equivalent verbose form:
    // record Point {
    //     public double X { get; init; }
    //     public double Y { get; init; }
    //     public Point(double x, double y) => (X, Y) = (x, y);
    //     public void Deconstruct(out double x, out double y) => (x, y) = (X, Y);
    // }

    static void PositionalRecords()
    {
        var p = new Point(3.0, 4.0);
        Console.WriteLine($"Point: {p}");
        Console.WriteLine($"X = {p.X}, Y = {p.Y}");
    }

    // -------------------------------------------------------
    // 4. record struct vs record class
    // -------------------------------------------------------
    record struct Coordinate(double Lat, double Lon);  // value type, mutable!
    readonly record struct Money(decimal Amount, string Currency); // value type, immutable

    static void RecordStructVsClass()
    {
        var c1 = new Coordinate(55.75, 37.62);
        var c2 = new Coordinate(55.75, 37.62);
        Console.WriteLine($"record struct:          c1 == c2 → {c1 == c2}"); // True

        // record struct is mutable by default!
        c1.Lat = 0;
        Console.WriteLine($"After mutation c1:      {c1}");

        // readonly record struct — immutable
        var m = new Money(100.50m, "RUB");
        // m.Amount = 200; // ← Compile error!
        Console.WriteLine($"readonly record struct: {m}");
    }

    // -------------------------------------------------------
    // 5. Deconstruction — free for positional records
    // -------------------------------------------------------
    static void Deconstruction()
    {
        // Instead of
        // var x = point.x;
        // var y = point.y;
        var point = new Point(3.0, 4.0);
        var (x, y) = point; // automatic Deconstruct
        Console.WriteLine($"Deconstruction: x={x}, y={y}");

        // Convenient in foreach:
        var points = new[] { new Point(1, 2), new Point(3, 4), new Point(5, 6) };
        foreach (var (px, py) in points)
        {
            Console.WriteLine($"  ({px}, {py})");
        }
    }

    // -------------------------------------------------------
    // 6. Record inheritance (record class only)
    // -------------------------------------------------------
    record Animal(string Name);
    record Dog(string Name, string Breed) : Animal(Name);
    record GuideDog(string Name, string Breed, string Owner) : Dog(Name, Breed);

    static void Inheritance()
    {
        Animal a = new Dog("Rex", "Labrador");
        Animal b = new Dog("Rex", "Labrador");
        Animal c = new GuideDog("Rex", "Labrador", "John");

        // Equality considers runtime type!
        Console.WriteLine($"Dog == Dog:      {a == b}"); // True
        Console.WriteLine($"Dog == GuideDog: {a == c}"); // False (different types!)

        // with also works through inheritance
        var rex = new GuideDog("Rex", "Labrador", "John");
        Animal rexAsAnimal = rex;
        var clone = rexAsAnimal with { Name = "Max" }; // preserves runtime type!
        Console.WriteLine($"clone type: {clone.GetType().Name}");   // GuideDog
        Console.WriteLine($"clone:      {clone}");
    }

    // -------------------------------------------------------
    // 7. ToString — automatic pretty print of all properties
    // -------------------------------------------------------
    record Config(string Host, int Port, bool UseSsl);

    static void AutoToString()
    {
        var cfg = new Config("localhost", 5432, true);
        Console.WriteLine(cfg);
        // Config { Host = localhost, Port = 5432, UseSsl = True }
        // No need to write your own ToString()!
    }


    // -------------------------------------------------------
    // 8. Record as Dictionary key (value equality → works!)
    // -------------------------------------------------------
    record CacheKey(string Endpoint, string Method);

    static void RecordAsDictionaryKey()
    {
        var cache = new Dictionary<CacheKey, string>
        {
            [new CacheKey("/api/users", "GET")] = "cached-users-data"
        };

        // New object with same values — found!
        var lookup = new CacheKey("/api/users", "GET");
        Console.WriteLine($"Found in cache: {cache[lookup]}");
    }

    // -------------------------------------------------------
    // 9. Reference type (class) or mutable collection as record field breaks equality
    // -------------------------------------------------------
    record Team(string Name, List<string> Members);

    static void MutableCollectionTrap()
    {
        var team1 = new Team("Dev", new List<string> { "Alice", "Bob" });
        var team2 = new Team("Dev", new List<string> { "Alice", "Bob" });

        // List<T> is compared by reference, not by contents!
        Console.WriteLine($"team1 == team2 → {team1 == team2}"); // False!
        Console.WriteLine("Warning: List inside record is compared by reference.");
        Console.WriteLine("  Use ImmutableArray or override Equals.");
    }

    class Address
    {
        public string City { get; set; }
        public string Street { get; set; }

        public Address(string city, string street)
        {
            City = city;
            Street = street;
        }
    }

    record Student(string Name, Address Address);

    static void ReferenceTypeField()
    {
        var addr = new Address("Moscow", "Tverskaya");
        var s1 = new Student("Ivan", addr);
        var s2 = new Student("Ivan", addr);
        Console.WriteLine($"Same Address object   → s1 == s2: {s1 == s2}"); // True

        // But two different Address objects with same data:
        var s3 = new Student("Ivan", new Address("Moscow", "Tverskaya"));
        Console.WriteLine($"Different Address obj → s1 == s3: {s1 == s3}"); // False!

        // Even worse — record does NOT make a deep copy:
        var copy = s1 with { Name = "Peter" };
        Console.WriteLine($"\ncopy before mutation: {copy.Address.City}"); // Moscow
        addr.City = "Saint-Petersburg";  // mutate the original object
        Console.WriteLine($"copy after mutation:  {copy.Address.City}"); // Saint-Petersburg!
        Console.WriteLine("Warning: 'with' makes a SHALLOW copy — Address is the same object!");
    }

    
    // -------------------------------------------------------
    // 10. Methods in records — records can have methods, properties, etc.
    // -------------------------------------------------------
    record Product(string Name, decimal Price, int Quantity)
    {
        // Computed property
        public decimal Total => Price * Quantity;

        // Instance method
        public string Summary() => $"{Name}: {Quantity} x {Price:C} = {Total:C}";

        // Method with logic
        public Product ApplyDiscount(decimal percent)
            => this with { Price = Price * (1 - percent / 100) };

        // Static method
        public static Product MostExpensive(params Product[] products)
            => products.MaxBy(p => p.Total)!;

        // Override auto-generated ToString
        public override string ToString()
            => $"{Name} ({Quantity} pcs @ {Price:C})";
    }

    static void MethodsInRecords()
    {
        var laptop = new Product("Laptop", 1200m, 2);
        Console.WriteLine($"Product:   {laptop}");
        Console.WriteLine($"Summary:   {laptop.Summary()}");
        Console.WriteLine($"Total:     {laptop.Total:C}");

        var discounted = laptop.ApplyDiscount(10);
        Console.WriteLine($"After 10%: {discounted.Summary()}");

        // Equality still works — methods don't affect it
        var same = new Product("Laptop", 1200m, 2);
        Console.WriteLine($"Equality:  laptop == same → {laptop == same}"); // True

        // Static method
        var mouse = new Product("Mouse", 25m, 10);
        var best = Product.MostExpensive(laptop, mouse);
        Console.WriteLine($"Most expensive: {best.Summary()}");
    }

}
