// Vendored from LicenseKit. Do not edit here.
//
// Nullable analysis is off for this file: the client also targets .NET
// Framework 4.7.2 and is written without nullable annotations. Leaving it on
// would add scores of warnings to the build of a product that has the feature
// enabled, drowning out warnings that are actually its own.
#nullable disable

// The startup gate. Generic: everything product-specific comes from
// LicensingConfig, which tools/vendor.py generates per product.
//
// Console and server programs use this directly. Desktop programs use GuiGate,
// which adds the dialog and falls back to exactly this behaviour.

using System;

namespace LicenseKit
{
    /// <summary>What the gate decided.</summary>
    public sealed class GateResult
    {
        /// <summary>False when the program must not start.</summary>
        public bool MayRun;

        /// <summary>The discreet countdown line, or null when there is nothing to say.</summary>
        public string Hint;

        public LicenseStatus Status;
    }

    public static class Gate
    {
        private static LicenseClient _client;

        /// <summary>The shared client. Built once, on first use.</summary>
        public static LicenseClient Client
        {
            get
            {
                if (_client == null) _client = new LicenseClient(LicensingConfig.Create());
                return _client;
            }
        }

        /// <summary>
        /// Consume the licensing flags. Returns an exit code when the program
        /// must stop after answering one, or null to carry on. Anything the
        /// module does not recognise comes back in <paramref name="remaining"/>.
        /// </summary>
        public static int? HandleLicensingFlags(string[] args, out string[] remaining)
        {
            LicensingOptions options;
            try
            {
                options = ConsoleFlow.ExtractFlags(args, out remaining);
            }
            catch (ArgumentException exception)
            {
                Console.Error.WriteLine(exception.Message);
                remaining = args;
                return 2;
            }

            if (!options.Any) return null;
            return ConsoleFlow.HandleFlags(Client, LicensingConfig.ProductName, options,
                                           LicensingConfig.SupportEmail);
        }

        /// <summary>
        /// The startup check, printed. Call as early as possible, before any
        /// heavy initialisation.
        /// </summary>
        public static GateResult Run()
        {
            var code = ConsoleFlow.Gate(Client, LicensingConfig.ProductName,
                                        LicensingConfig.ProductUrl,
                                        LicensingConfig.RepositoryUrl,
                                        LicensingConfig.SupportEmail);
            var status = Client.Check();
            return new GateResult
            {
                MayRun = code == null || !LicensingConfig.DemoHardStop,
                Hint = status.State == LicenseState.Trial
                    ? Strings.TrialHintFor(status.DaysLeft, LicensingConfig.ProductName)
                    : null,
                Status = status,
            };
        }
    }
}
