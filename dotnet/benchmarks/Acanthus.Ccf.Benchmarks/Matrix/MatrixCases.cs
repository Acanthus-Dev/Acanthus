using System.Buffers;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Google.Protobuf;
using MessagePack;

namespace Acanthus.Ccf.Benchmarks.Matrix;

public enum Shape { Repetitive, Unique, Numeric, Nulls }

public enum Format { CcfDictionary, CcfPlain, Json, MessagePack, Protobuf }

public enum Codec { Gzip, Brotli }

/// <summary>One data shape at one row count, with an encoder and a decoder for every format.</summary>
public abstract class MatrixCase
{
    /// <summary>The seed of every generated data set. The first n rows are the same whatever the row count.</summary>
    public const int Seed = 20261223;

    /// <summary>The compression level used for every format and both codecs.</summary>
    public const CompressionLevel Level = CompressionLevel.Optimal;

    public abstract CcfSchema Schema { get; }

    /// <summary>Encodes the rows into <paramref name="output"/>.</summary>
    public abstract void Encode(Format format, ArrayBufferWriter<byte> output);

    /// <summary>Decodes into a list of objects (Protobuf: its generated message, which holds the list).</summary>
    public abstract object Decode(Format format, byte[] payload);

    /// <summary>Throws unless the payload decodes to exactly the source rows.</summary>
    public abstract void Verify(Format format, byte[] payload);

    public byte[] Payload(Format format)
    {
        var buffer = new ArrayBufferWriter<byte>();
        Encode(format, buffer);
        return buffer.WrittenSpan.ToArray();
    }

    public static MatrixCase Create(Shape shape, int rows) => shape switch
    {
        Shape.Repetitive => new Case<RepetitiveRow, Proto.RepetitiveList>(
            MatrixData.Repetitive(rows), MatrixJsonContext.Default.ListRepetitiveRow, ProtoMap.ToProto, ProtoMap.FromProto, Proto.RepetitiveList.Parser),
        Shape.Unique => new Case<UniqueRow, Proto.UniqueList>(
            MatrixData.Unique(rows), MatrixJsonContext.Default.ListUniqueRow, ProtoMap.ToProto, ProtoMap.FromProto, Proto.UniqueList.Parser),
        Shape.Numeric => new Case<NumericRow, Proto.NumericList>(
            MatrixData.Numeric(rows), MatrixJsonContext.Default.ListNumericRow, ProtoMap.ToProto, ProtoMap.FromProto, Proto.NumericList.Parser),
        Shape.Nulls => new Case<NullsRow, Proto.NullsList>(
            MatrixData.Nulls(rows), MatrixJsonContext.Default.ListNullsRow, ProtoMap.ToProto, ProtoMap.FromProto, Proto.NullsList.Parser),
        _ => throw new ArgumentOutOfRangeException(nameof(shape)),
    };

    public static byte[] Compress(Codec codec, byte[] data)
    {
        using var ms = new MemoryStream();
        using (Stream z = codec == Codec.Gzip ? new GZipStream(ms, Level, leaveOpen: true) : new BrotliStream(ms, Level, leaveOpen: true))
        {
            z.Write(data);
        }

        return ms.ToArray();
    }

    /// <summary>Decompresses into <paramref name="destination"/> (the uncompressed size is known); returns the byte count.</summary>
    public static int Decompress(Codec codec, byte[] data, byte[] destination)
    {
        using var ms = new MemoryStream(data);
        using Stream z = codec == Codec.Gzip ? new GZipStream(ms, CompressionMode.Decompress) : new BrotliStream(ms, CompressionMode.Decompress);
        return z.ReadAtLeast(destination, destination.Length, throwOnEndOfStream: false);
    }

    private sealed class Case<TRow, TProto> : MatrixCase
        where TRow : class
        where TProto : class, IMessage<TProto>
    {
        private readonly List<TRow> _rows;
        private readonly JsonTypeInfo<List<TRow>> _json;
        private readonly TProto _proto;
        private readonly Func<TProto, List<TRow>> _fromProto;
        private readonly MessageParser<TProto> _parser;
        private readonly CcfEncoder _encoder = new();
        private readonly Utf8JsonWriter _writer = new(Stream.Null);

        public Case(List<TRow> rows, JsonTypeInfo<List<TRow>> json, Func<List<TRow>, TProto> toProto, Func<TProto, List<TRow>> fromProto, MessageParser<TProto> parser)
        {
            if (!CcfSchemaBuilder.TryBuild(typeof(List<TRow>), null, out var schema, out var reason))
            {
                throw new InvalidOperationException(reason);
            }

            Schema = schema;
            _rows = rows;
            _json = json;
            _proto = toProto(rows);
            _fromProto = fromProto;
            _parser = parser;
        }

        public override CcfSchema Schema { get; }

        public override void Encode(Format format, ArrayBufferWriter<byte> output)
        {
            switch (format)
            {
                case Format.CcfDictionary:
                    _encoder.Encode(_rows, Schema, CcfFeatures.Dictionary, output);
                    break;
                case Format.CcfPlain:
                    _encoder.Encode(_rows, Schema, CcfFeatures.None, output);
                    break;
                case Format.Json:
                    _writer.Reset(output);
                    JsonSerializer.Serialize(_writer, _rows, _json);
                    break;
                case Format.MessagePack:
                    MessagePackSerializer.Serialize(output, _rows);
                    break;
                case Format.Protobuf:
                    _proto.WriteTo(output);
                    break;
            }
        }

        public override object Decode(Format format, byte[] payload) => format switch
        {
            Format.CcfDictionary or Format.CcfPlain => CcfDecoder.Decode<List<TRow>>(payload, Schema),
            Format.Json => JsonSerializer.Deserialize(payload, _json)!,
            Format.MessagePack => MessagePackSerializer.Deserialize<List<TRow>>(payload),
            Format.Protobuf => _parser.ParseFrom(payload),
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };

        public override void Verify(Format format, byte[] payload)
        {
            var decoded = Decode(format, payload);
            var rows = decoded as List<TRow> ?? _fromProto((TProto)decoded);
            if (!rows.SequenceEqual(_rows))
            {
                throw new InvalidOperationException($"{format} does not round-trip {typeof(TRow).Name}.");
            }
        }
    }
}
