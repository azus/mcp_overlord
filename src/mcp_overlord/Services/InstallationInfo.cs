using Microsoft.Win32;

namespace mcp_overlord.Services
{
    /// <summary>One product code written by the installer, with the folder it belongs to when that was recorded.</summary>
    public readonly struct InstallRegistration
    {
        /// <summary>Creates a registration from registry text. Either value may be missing.</summary>
        /// <param name="productCode">Raw product code, or null.</param>
        /// <param name="installFolder">Raw install folder, or null.</param>
        public InstallRegistration(string? productCode, string? installFolder)
        {
            ProductCode = productCode;
            InstallFolder = installFolder;
        }

        /// <summary>Raw product code text.</summary>
        public string? ProductCode { get; }

        /// <summary>Raw install folder text.</summary>
        public string? InstallFolder { get; }
    }

    /// <summary>Reads the product code the installer wrote for this user, or for an older machine install.</summary>
    public static class InstallationInfo
    {
        /// <summary>Registry key that stores the installed product code.</summary>
        public const string RegistryPath = @"SOFTWARE\MCP Overlord";

        /// <summary>Value name that holds the MSI product code.</summary>
        public const string ProductCodeValueName = "ProductCode";

        /// <summary>Value name that holds the install folder used to choose between two registrations.</summary>
        public const string InstallFolderValueName = "InstallFolder";

        /// <summary>
        /// Reads the product code for the running executable. Missing, unreadable, and invalid values are null.
        /// </summary>
        /// <returns>The product code in <c>{GUID}</c> form, or null.</returns>
        public static string? ReadProductCode()
        {
            string? executableDirectory = Path.GetDirectoryName(Environment.ProcessPath);
            return SelectProductCode(
                executableDirectory,
                ReadRegistration(RegistryHive.CurrentUser),
                ReadRegistration(RegistryHive.LocalMachine));
        }

        /// <summary>
        /// Chooses the product code whose install folder is <paramref name="executableDirectory"/>,
        /// otherwise the per-user code, otherwise a leftover per-machine code.
        /// </summary>
        /// <param name="executableDirectory">Directory of the running executable, or null.</param>
        /// <param name="user">Registration from HKCU.</param>
        /// <param name="machine">Registration from HKLM.</param>
        /// <returns>The product code in <c>{GUID}</c> form, or null.</returns>
        public static string? SelectProductCode(
            string? executableDirectory,
            InstallRegistration user,
            InstallRegistration machine)
        {
            string? userMatch = MatchFolder(executableDirectory, user);
            if (userMatch != null)
            {
                return userMatch;
            }

            string? machineMatch = MatchFolder(executableDirectory, machine);
            if (machineMatch != null)
            {
                return machineMatch;
            }

            return NormalizeProductCode(user.ProductCode) ?? NormalizeProductCode(machine.ProductCode);
        }

        /// <summary>
        /// Returns <paramref name="value"/> as an uppercase <c>{GUID}</c>, or null when it is not a product code.
        /// </summary>
        /// <param name="value">Raw registry text.</param>
        /// <returns>The normalized product code, or null.</returns>
        public static string? NormalizeProductCode(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            if (!Guid.TryParse(value.Trim(), out Guid productCode))
            {
                return null;
            }

            return productCode.ToString("B").ToUpperInvariant();
        }

        /// <summary>Reads one hive. A missing key or a registry failure is an empty registration.</summary>
        /// <param name="hive">HKCU or HKLM.</param>
        /// <returns>The stored text, which may not be a valid product code yet.</returns>
        private static InstallRegistration ReadRegistration(RegistryHive hive)
        {
            try
            {
                using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
                using RegistryKey? key = baseKey.OpenSubKey(RegistryPath);
                if (key == null)
                {
                    return new InstallRegistration(null, null);
                }

                return new InstallRegistration(
                    key.GetValue(ProductCodeValueName) as string,
                    key.GetValue(InstallFolderValueName) as string);
            }
            catch (Exception)
            {
                return new InstallRegistration(null, null);
            }
        }

        /// <summary>Returns the registration's product code when its folder is the executable directory.</summary>
        /// <param name="executableDirectory">Directory of the running executable, or null.</param>
        /// <param name="registration">One hive's registration.</param>
        /// <returns>The normalized product code, or null when the folder does not match.</returns>
        private static string? MatchFolder(string? executableDirectory, InstallRegistration registration)
        {
            string? productCode = NormalizeProductCode(registration.ProductCode);
            if (productCode == null || !SameDirectory(executableDirectory, registration.InstallFolder))
            {
                return null;
            }

            return productCode;
        }

        /// <summary>Compares two directories without requiring them to exist.</summary>
        /// <param name="left">First path.</param>
        /// <param name="right">Second path.</param>
        /// <returns>True when both are set and equal aside from case and a trailing separator.</returns>
        private static bool SameDirectory(string? left, string? right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return false;
            }

            return string.Equals(TrimDirectory(left), TrimDirectory(right), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Removes surrounding whitespace and a trailing separator.</summary>
        /// <param name="path">Directory text.</param>
        /// <returns>The trimmed directory.</returns>
        private static string TrimDirectory(string path)
        {
            return path.Trim().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
    }
}
