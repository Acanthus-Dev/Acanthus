using System.Buffers;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using Perfolizer.Horology;

namespace Acanthus.Ccf.Benchmarks.Matrix;

/// <summary>
/// The matrix has several hundred cases, so iterations are shorter than BenchmarkDotNet's 500 ms. The serializers get
/// about 2.5 s of warm-up: with less, the JIT is still optimising them during the first measured iterations.
/// </summary>
public sealed class SerializeConfig : ManualConfig
{
    public SerializeConfig()
    {
        AddJob(Job.Default.WithWarmupCount(10).WithIterationCount(12).WithLaunchCount(1).WithIterationTime(TimeInterval.FromMilliseconds(250)));
        AddExporter(JsonExporter.Brief);
    }
}

/// <summary>Compression runs in native code, which needs no JIT warm-up.</summary>
public sealed class CompressionConfig : ManualConfig
{
    public CompressionConfig()
    {
        AddJob(Job.Default.WithWarmupCount(4).WithIterationCount(12).WithLaunchCount(1).WithIterationTime(TimeInterval.FromMilliseconds(100)));
        AddExporter(JsonExporter.Brief);
    }
}

/// <summary>Encode into a reused buffer and decode from bytes, uncompressed, for every format, shape and row count.</summary>
[MemoryDiagnoser]
[Config(typeof(SerializeConfig))]
public class MatrixSerialize
{
    private readonly ArrayBufferWriter<byte> _buffer = new(1 << 20);
    private MatrixCase _case = null!;
    private byte[] _payload = null!;

    [ParamsAllValues] public Shape Shape { get; set; }

    [Params(1, 10, 1000, 10000)] public int Rows { get; set; }

    [ParamsAllValues] public Format Format { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _case = MatrixCase.Create(Shape, Rows);
        _payload = _case.Payload(Format);
        _case.Verify(Format, _payload); // never time a format that does not round-trip
    }

    [Benchmark]
    public int Encode()
    {
        _buffer.ResetWrittenCount();
        _case.Encode(Format, _buffer);
        return _buffer.WrittenCount;
    }

    [Benchmark]
    public object Decode() => _case.Decode(Format, _payload);
}

/// <summary>Compression and decompression alone, on payloads that are already encoded.</summary>
[MemoryDiagnoser]
[Config(typeof(CompressionConfig))]
public class MatrixCompression
{
    private byte[] _payload = null!;
    private byte[] _compressed = null!;
    private byte[] _destination = null!;

    [ParamsAllValues] public Shape Shape { get; set; }

    [Params(1, 10, 1000, 10000)] public int Rows { get; set; }

    [ParamsAllValues] public Format Format { get; set; }

    [ParamsAllValues] public Codec Codec { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var c = MatrixCase.Create(Shape, Rows);
        _payload = c.Payload(Format);
        _compressed = MatrixCase.Compress(Codec, _payload);
        _destination = new byte[_payload.Length];
        MatrixCase.Decompress(Codec, _compressed, _destination);
        c.Verify(Format, _destination);
    }

    [Benchmark]
    public int Compress() => MatrixCase.Compress(Codec, _payload).Length;

    [Benchmark]
    public int Decompress() => MatrixCase.Decompress(Codec, _compressed, _destination);
}
