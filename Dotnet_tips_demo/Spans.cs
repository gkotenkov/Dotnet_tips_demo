public static class SpanExamples
{
    public static void Run()
    {
        Console.WriteLine("=== 1. Span — a window into memory without copying ===");
        SpanBasics();

        Console.WriteLine("\n=== 2. stackalloc + Span — data on the stack, no GC ===");
        StackAllocSpan();

        Console.WriteLine("\n=== 3. Slicing — zero-allocation slicing ===");
        Slicing();

        Console.WriteLine("\n=== 4. Parsing strings without Substring (zero allocs) ===");
        ParsingWithoutAllocation();

        Console.WriteLine("\n=== 5. ReadOnlySpan<char> as method parameter ===");
        SpanAsParameter();

        Console.WriteLine("\n=== 6. Before Span: the unsafe way ===");
        UnsafeOldWay();

        Console.WriteLine("\n=== 7. Span limitations — ref struct ===");
        SpanLimitations();
    }

    // -------------------------------------------------------
    // 1. Span — a "window" into existing memory
    // -------------------------------------------------------
    static void SpanBasics()
    {
        int[] array = { 10, 20, 30, 40, 50 };

        // Span is a view, not a copy
        Span<int> span = array.AsSpan();
        span[0] = 99;  // modify through Span

        Console.WriteLine($"array[0] = {array[0]}");  // 99 — original changed!
        Console.WriteLine("Span doesn't own memory, it just points to it.");
    }

    // -------------------------------------------------------
    // 2. stackalloc + Span — stack allocation, no GC
    // -------------------------------------------------------
    static void StackAllocSpan()
    {
        // Allocate on the stack — no GC, no heap
        // Use for small buffers (< 1KB) on hot paths
        Span<int> stack = stackalloc int[5];
        for (int i = 0; i < stack.Length; i++)
            stack[i] = i * 10;

        Console.Write("stackalloc Span: ");
        foreach (var item in stack)
            Console.Write($"{item} ");
        Console.WriteLine();
        Console.WriteLine("Stack memory — automatically freed when method exits.");
    }

    // -------------------------------------------------------
    // 3. Slicing — zero-allocation slicing
    // -------------------------------------------------------
    static void Slicing()
    {
        int[] data = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        Span<int> all = data;

        Span<int> middle = all.Slice(3, 4);     // elements [3..7)
        Span<int> last3 = all[^3..];            // last 3

        Console.Write("middle (Slice(3,4)):  ");
        foreach (var x in middle) Console.Write($"{x} ");

        Console.Write("\nlast3  (all[^3..]):   ");
        foreach (var x in last3) Console.Write($"{x} ");
        Console.WriteLine();

        // Mutating a slice changes the original!
        middle[0] = 999;
        Console.WriteLine($"data[3] after slice mutation = {data[3]}"); // 999
    }

    // -------------------------------------------------------
    // 4. Parsing strings without Substring
    // -------------------------------------------------------
    static void ParsingWithoutAllocation()
    {
        string dateStr = "2026-03-29";

        // Substring — each call allocates a new string on the heap
        // string year = dateStr.Substring(0, 4);   // allocation!

        // ReadOnlySpan<char> — zero allocations
        ReadOnlySpan<char> span = dateStr;
        ReadOnlySpan<char> year = span[..4];
        ReadOnlySpan<char> month = span[5..7];
        ReadOnlySpan<char> day = span[8..];

        // int.Parse accepts ReadOnlySpan<char>!
        int y = int.Parse(year);
        int m = int.Parse(month);
        int d = int.Parse(day);

        Console.WriteLine($"Parsed: year={y}, month={m}, day={d}");
        Console.WriteLine("Zero string allocations during parsing!");
    }

    // -------------------------------------------------------
    // 5. ReadOnlySpan<char> as parameter — more universal than string
    // -------------------------------------------------------
    static int CountVowels(ReadOnlySpan<char> text)
    {
        int count = 0;
        foreach (char c in text)
        {
            if ("aeiouAEIOU".Contains(c))
                count++;
        }
        return count;
    }

    static void SpanAsParameter()
    {
        // Accepts string, span, and slice — no allocations
        string s = "Hello World";
        Console.WriteLine($"Vowels in \"{s}\": {CountVowels(s)}");
        Console.WriteLine($"Vowels in \"World\":  {CountVowels(s.AsSpan(6))}");

        // Can also pass stackalloc
        Span<char> buf = stackalloc char[] { 'T', 'e', 's', 't' };
        Console.WriteLine($"Vowels in stackalloc \"Test\": {CountVowels(buf)}");
    }

    // -------------------------------------------------------
    // 6. Before Span: the unsafe pointer way
    // -------------------------------------------------------
    static void UnsafeOldWay()
    {
        int[] array = { 10, 20, 30, 40, 50 };

        // --- OLD WAY: unsafe pointers (pre-Span) ---
        // Had to pin the array so GC doesn't move it in memory
        unsafe
        {
            fixed (int* ptr = array)
            {
                // Raw pointer arithmetic — no bounds checking!
                *(ptr + 0) = 99;       // array[0] = 99
                *(ptr + 2) = 333;      // array[2] = 333

                // Iterate via pointer
                Console.Write("  unsafe:  ");
                for (int i = 0; i < array.Length; i++)
                    Console.Write($"{*(ptr + i)} ");
                Console.WriteLine();

                // Nothing stops you from going out of bounds:
                // *(ptr + 100) = 666;  // compiles fine, corrupts memory at runtime!
            }
        }

        // --- NEW WAY: Span (safe, same performance) ---
        Span<int> span = array;
        span[0] = 11;
        span[2] = 222;

        Console.Write("  Span:    ");
        foreach (var x in span)
            Console.Write($"{x} ");
        Console.WriteLine();

        // span[100] = 666;  // throws IndexOutOfRangeException — safe!

        // --- OLD WAY: unsafe string manipulation ---
        string original = "Hello, World!";
        unsafe
        {
            fixed (char* p = original)
            {
                // Mutating an immutable string! Undefined behavior.
                p[0] = 'J';
            }
        }
        Console.WriteLine($"  unsafe string mutation: \"{original}\"");  // "Jello, World!"

        // --- NEW WAY: string.Create with Span ---
        string safe = string.Create(original.Length, original, (span, src) =>
        {
            src.AsSpan().CopyTo(span);
            span[0] = 'J';
        });
        Console.WriteLine($"  string.Create:          \"{safe}\"");       // "Jello, World!"

        Console.WriteLine();
        Console.WriteLine("  unsafe: requires 'fixed', no bounds checks, can corrupt memory");
        Console.WriteLine("  Span:   safe, bounds-checked, same performance, no 'unsafe' keyword");
    }

    // -------------------------------------------------------
    // 7. Span limitations — ref struct
    // -------------------------------------------------------
    static void SpanLimitations()
    {
        Console.WriteLine("Span<T> is a ref struct, therefore:");
        Console.WriteLine("  x Cannot be stored in a class field");
        Console.WriteLine("  x Cannot be used in async/await methods");
        Console.WriteLine("  x Cannot be boxed (cast to object)");
        Console.WriteLine("  x Cannot be used in lambdas/closures");
        Console.WriteLine("  v Lives only on the stack — that's what gives it speed");
        Console.WriteLine();

        // If you need to store in a class — use Memory<T>:
        int[] data = { 1, 2, 3 };
        Memory<int> mem = data.AsMemory(0, 2);  // can be stored in fields!
        Span<int> span = mem.Span;              // extract Span when needed
        Console.WriteLine($"Memory<int> → Span: {span[0]}, {span[1]}");
        Console.WriteLine("Memory<T> — a wrapper for cases when Span doesn't fit.");
    }
}
