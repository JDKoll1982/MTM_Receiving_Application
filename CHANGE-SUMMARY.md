# Change summary

The documentation update makes these distinctions explicit:

1. **`.lbl` parsing is not decryption.** The current tool reads supported CFB/OLE2 and TEKLYNX records. It does not decrypt password-protected labels, recover passwords, or bypass protection.
2. **The parser is developer-time only.** It produces evidence for reverse-engineering and native-template work. Runtime printing does not call it.
3. **Runtime printing is native-first.** The six decoded label families have native C# templates; LabelView fallback remains offered only for the five label families whose catalogue flags still allow it. The Receiving label no longer offers the LABELVIEW fallback.
4. **Opening LABELVIEW is separate.** The runtime resolves an existing `.lbl` path and opens it through Windows Shell/LabelView. This action does not decrypt the file.
5. **Settings encryption is separate again.** AES-256/DPAPI protects sensitive settings values; `.lbl` path and executable-path settings are marked non-sensitive and are not decrypted by that service.
6. **Validation is not inferred.** Four dossiers have completed per-file validation; Receiving 1.1 and Receiving Master remain `Not run` until the parser is run with `--validate`.
7. **Output sensitivity is called out.** Parser output may include ODBC connection strings, SQL, paths, and design-time values; treat it as internal and redact before external sharing.

The legacy `docs/labelview/decryption_notes` directory name is preserved to avoid breaking existing paths.
