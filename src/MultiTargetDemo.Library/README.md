# MultiTargetDemo.Library

A teaching library that ships **different code to .NET 8 and .NET 10 consumers from
a single NuGet package**.

## API surface by target framework

| Member | net8.0 | net10.0 |
|---|:---:|:---:|
| `Greeter.Describe(string)` | ✅ different impl | ✅ different impl |
| `PlatformInfo.Report()` | ✅ different impl | ✅ different impl |
| `FastProcessor` | ❌ **absent** | ✅ |

`FastProcessor` is built on `System.Threading.Lock`, which did not exist before
.NET 9. Referencing it from a net8.0 project is a compile error by design.

## Usage

```csharp
using MultiTargetDemo;

Console.WriteLine(Greeter.Describe("world"));
Console.WriteLine(PlatformInfo.Report());

#if NET10_0_OR_GREATER
var processor = new FastProcessor();
Console.WriteLine(processor.Process(["a", "b", "c"]));
#endif
```
