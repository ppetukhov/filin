using System.Buffers;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using Filin.Storage;

namespace Filin.EventStore.Postgres.Internal;

static class NpgsqlDataReaderExtensions
{
    extension(DbDataReader record)
    {
        internal bool TryGetPayload(int ordinal, Type payloadType, IStorageSerializer serializer, [NotNullWhen(true)] out object? payload)
        {
            const int chunkSize = 4096;

            // https://learn.microsoft.com/en-us/dotnet/api/system.data.idatarecord.getbytes?view=net-10.0#remarks
            // If you pass a buffer that is null, GetBytes returns the length of the row in bytes.
            var payloadBytesCount = (int)record.GetBytes(ordinal, 0, null, 0, 0);

            if (payloadBytesCount == 0)
            {
                payload = null;
                return false;
            }

            var buf = ArrayPool<byte>.Shared.Rent(payloadBytesCount);

            try
            {
                var readBufferSize = Math.Min(chunkSize, payloadBytesCount);
                long bytesRead;
                long offset = 0;

                do
                {
                    bytesRead = record.GetBytes(ordinal, offset, buf, (int)offset, readBufferSize);
                    offset += bytesRead;
                }
                while (bytesRead > 0 && offset < payloadBytesCount);

                var dataSpan = buf.AsSpan()[..payloadBytesCount];

                payload = serializer.Deserialize(payloadType, dataSpan);
                return true;
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buf);
            }
        }
    }
}
