# .NET Tips & Tricks Demo

A collection of runnable examples showcasing lesser-known and powerful features of modern .NET / C#.
Built as a companion to a lecture on .NET tips and tricks.

## Topics

### Record Types
Runnable examples covering the `record` keyword and its nuances.

| # | Topic | Key Takeaway |
|---|-------|-------------|
| 1 | Value-based equality | `record` compares by value, `class` by reference |
| 2 | `with`-expressions | Non-destructive mutation — copy with changes |
| 3 | Positional records | One line replaces ~15 lines of boilerplate |
| 4 | `record struct` vs `record class` | `record struct` is mutable by default! |
| 5 | Deconstruction | Free `Deconstruct` for positional records |
| 6 | Inheritance | Equality considers runtime type; `with` preserves it |
| 7 | `ToString` | Automatic pretty-print of all properties |
| 8 | Record as Dictionary key | Value equality makes records ideal keys |
| 9 | Reference type as field | Class fields break value equality and shallow copy |
| 10 | Methods in records | Records can have methods, computed properties, overrides |

### Span\<T\> & ReadOnlySpan\<T\>
Zero-allocation memory access patterns and how they replace `unsafe` code.

| # | Topic | Key Takeaway |
|---|-------|-------------|
| 1 | Span basics | A view into memory — mutating Span mutates the source |
| 2 | `stackalloc` + Span | Stack allocation without GC pressure |
| 3 | Slicing | `Slice()` and ranges `[^3..]` — zero allocations |
| 4 | Parsing without Substring | `int.Parse(ReadOnlySpan<char>)` — no string allocations |
| 5 | `ReadOnlySpan<char>` as parameter | One method accepts `string`, span, and `stackalloc` |
| 6 | Before Span: the `unsafe` way | Side-by-side: `fixed`/pointers vs safe Span |
| 7 | Span limitations | `ref struct` restrictions and `Memory<T>` as alternative |

### Entity Framework Core
Common pitfalls and advanced features with runnable SQLite in-memory examples.

| # | Topic | Key Takeaway |
|---|-------|-------------|
| 1 | Joins | Navigation props vs manual `Join` vs `LeftJoin`/`RightJoin` |
| 2 | N+1 problem | Eager / Explicit / Lazy loading strategies |
| 3 | `AsSplitQuery` | Avoids cartesian explosion with multiple Includes |
| 4 | `AsNoTracking` | Faster reads; `WithIdentityResolution` for deduplication |
| 5 | `ExecuteUpdate` / `ExecuteDelete` | Bulk SQL without loading entities |
| 6 | Query Filters | Global soft-delete / multi-tenancy filters |
| 7 | JSON columns | Store, query, and update JSON fields via EF |
| 8 | Vector Search | pgvector concept: embeddings, indexes, nearest neighbors |

## Getting Started

```bash
# Prerequisites: .NET 10 SDK
dotnet --version  # should be 10.x

# Run
cd Dotnet_tips_demo
dotnet run
```

Switch examples in `Program.cs`:
```csharp
RecordExamples.Run();
// SpanExamples.Run();
// EfCoreExamples.Run();
```

## Tech Stack

- .NET 10 (Preview)
- C# 13
- EF Core 10 + SQLite (in-memory)
