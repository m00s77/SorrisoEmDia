using System.Security.Cryptography;
using Android.Content.PM;

namespace SorrisoEmDia.Mobile.Platforms.Android;

/// <summary>
/// SHA-1 of the certificate that signed this APK, as Google expects in X-Android-Cert.
/// Read at run time, so debug and release builds each send their own.
/// </summary>
internal static class SigningCertificate
{
    public static string? Sha1()
    {
        try
        {
            var context = global::Android.App.Application.Context;
            var manager = context.PackageManager!;
            var package = context.PackageName!;

            byte[]? certificate;
            if (OperatingSystem.IsAndroidVersionAtLeast(28))
            {
                var info = manager.GetPackageInfo(package, PackageInfoFlags.SigningCertificates);
                certificate = info?.SigningInfo?.GetApkContentsSigners()?.FirstOrDefault()?.ToByteArray();
            }
            else
            {
#pragma warning disable CA1422, CS0618 // Android 8 has no SigningInfo.
                var info = manager.GetPackageInfo(package, PackageInfoFlags.Signatures);
                certificate = info?.Signatures?.FirstOrDefault()?.ToByteArray();
#pragma warning restore CA1422, CS0618
            }

            return certificate is null ? null : Convert.ToHexString(SHA1.HashData(certificate));
        }
        catch (Exception)
        {
            return null;
        }
    }
}
