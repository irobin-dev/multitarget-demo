#if NET10_0_OR_GREATER

namespace MultiTargetDemo;

/// <summary>
/// Demonstrates <b>technique 3</b>: a type that exists only in the net10.0 build of
/// this package.
/// </summary>
/// <remarks>
/// <para>
/// The entire file is wrapped in <c>#if NET10_0_OR_GREATER</c>, so this type is
/// absent from <c>lib/net8.0/</c>. A net8.0 consumer that references it fails to
/// compile with <c>CS0246</c> — the type genuinely is not there.
/// </para>
/// <para>
/// The gate is not artificial. <see cref="System.Threading.Lock"/> was introduced in
/// .NET 9, so this code <i>cannot</i> compile for net8.0. That is the real-world
/// reason multi-targeted packages grow uneven API surfaces: the newer framework
/// offers primitives the older one lacks, and rather than deny them to everyone, you
/// ship them to the targets that can use them.
/// </para>
/// </remarks>
public sealed class FastProcessor
{
    // System.Threading.Lock — new in .NET 9. Dedicated lock object with a
    // faster EnterScope() path than Monitor-on-object. This single line is what
    // makes the type impossible to compile for net8.0.
    private readonly Lock _gate = new();

    private int _processedCount;

    /// <summary>Gets the number of items processed so far. Safe to read concurrently.</summary>
    public int ProcessedCount
    {
        get
        {
            using (_gate.EnterScope())
            {
                return _processedCount;
            }
        }
    }

    /// <summary>
    /// Processes a batch of items, uppercasing each one, and returns the joined result.
    /// </summary>
    /// <param name="items">The items to process. Must not be <see langword="null"/>.</param>
    /// <returns>The processed items, comma separated.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is <see langword="null"/>.</exception>
    public string Process(IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        using (_gate.EnterScope())
        {
            var processed = new string[items.Count];
            for (var i = 0; i < items.Count; i++)
            {
                processed[i] = items[i].ToUpperInvariant();
            }

            _processedCount += items.Count;
            return string.Join(", ", processed);
        }
    }
}

#endif
