# Legacy Fido test fixture

Fido-Legacy-Verified.base64 contains byte-for-byte the Fido.ps1 script from the verified 3.6.17 source, which is also a recognized 3.6.15 legacy sidecar (SHA-256: 07b0844f684b85dae2a7e3ca47a5a3911d9166f1a820a782eca8df27ece59edb). The file is encoded solely to preserve exact bytes across ZIP extraction and Git line-ending policies. The regression test decodes it into its isolated temporary directory; it never executes the fixture. Licensed under GPL-3.0-or-later; see WindowsISODownloader/FIDO-LICENSE.txt and the script header.

Do not regenerate the fixture from the current embedded Fido script when it changes. The test must continue to validate genuinely recognized historical bytes.
