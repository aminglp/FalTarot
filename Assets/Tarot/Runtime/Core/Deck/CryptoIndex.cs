using System;
using System.Security.Cryptography;

namespace Tarot.Core
{
    public sealed class CryptoIndex : IRandomIndex, IDisposable
    {
        readonly RandomNumberGenerator source = RandomNumberGenerator.Create();
        readonly byte[] bytes = new byte[4];
        public int Below(int limit)
        {
            if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit));
            // Reject the incomplete final bucket before taking the remainder.
            const long range = 1L << 32;
            long bound = range - range % limit;
            uint n;
            do
            {
                source.GetBytes(bytes);
                n = BitConverter.ToUInt32(bytes, 0);
            } while (n >= bound);
            return (int)(n % limit);
        }
        public void Dispose() => source.Dispose();
    }
}
