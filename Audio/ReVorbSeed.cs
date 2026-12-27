using System.IO.Compression;
using System.Security.Cryptography;

namespace DetroitAudioExtractor
{
    internal static class ReVorbSeed
    {
        private const string ExeSha256 = "065D95AA0681C0FB275216DC20621756F4CBE45B85C1B65B0BDE9C3720CD2374";

        internal static async Task InstallAsync(string destination)
        {
            var assembly = typeof(ReVorbSeed).Assembly;
            using var direct = assembly.GetManifestResourceStream("DetroitAudioExtractor.ReVorb.exe");
            if (direct != null)
            {
                using var content = new MemoryStream();
                await direct.CopyToAsync(content).ConfigureAwait(false);
                await InstallVerifiedAsync(content.ToArray(), destination).ConfigureAwait(false);
                return;
            }
            using var seed = assembly.GetManifestResourceStream("DetroitAudioExtractor.ReVorbSeed.zip")
                ?? throw new InvalidDataException("Bundled ReVorb resource is missing.");
            await InstallVerifiedAsync(ReadSeedExecutable(seed), destination).ConfigureAwait(false);
        }

        internal static byte[] ReadSeedExecutable(Stream seed)
        {
            using var archive = new ZipArchive(seed, ZipArchiveMode.Read, leaveOpen: true);
            var entry = archive.GetEntry("revorb/ReVorb.exe") ?? throw new InvalidDataException("ReVorb is missing from the bundled seed.");
            using var content = new MemoryStream();
            using (var stream = entry.Open()) stream.CopyTo(content);
            return content.ToArray();
        }

        internal static async Task InstallVerifiedAsync(byte[] bytes, string destination)
        {
            if (Convert.ToHexString(SHA256.HashData(bytes)) != ExeSha256)
                throw new InvalidDataException("Bundled ReVorb executable checksum mismatch.");
            var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllBytesAsync(temporary, bytes).ConfigureAwait(false);
                File.Move(temporary, destination, overwrite: false);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
