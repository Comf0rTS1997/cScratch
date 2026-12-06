# Cipher output envelope

Symmetric ciphers (block, stream, AEAD) write their output in one of two layouts, chosen with `CipherRequest.Layout`.

## Envelope (default)

```
salt || iv-or-nonce || ciphertext || tag
```

Then the whole thing is encoded with `CipherRequest.CiphertextFormat` (Base64 by default).

| Part | Present when | Length |
| --- | --- | --- |
| salt | the key comes from a passphrase and `Salt` is empty | `KeyDerivation.SaltSizeBytes` (default 16) |
| IV / nonce | the cipher or mode uses one and `Iv` is empty | the default size of the mode or cipher (`GetIvSizes(mode).DefaultBytes`) |
| ciphertext | always | plaintext length, rounded up to a whole block for ECB/CBC with padding |
| tag | AEAD modes and ciphers | `TagSizeBytes`, or the mode default (16 for GCM, CCM, EAX, OCB, GCM-SIV, ChaCha20-Poly1305) |

The rule is simple: values that were generated are stored, and values the user typed in are not. The layout carries no header or version byte. To decrypt you use the same request settings and the same passphrase or key, and the parser knows from those settings how many salt and IV bytes come first.

Generated salts and IVs come from `RandomNumberGenerator`.

## Raw

```
ciphertext || tag
```

Nothing is generated, so the IV or nonce, and the salt when a passphrase is used, must be given explicitly. `Validate` reports what is missing. Use Raw for interop and for known-answer tests.

## Key derivation defaults

| Function | Defaults |
| --- | --- |
| PBKDF2-HMAC-SHA256 (default) | 600,000 iterations |
| PBKDF2-HMAC-SHA512 / SHA1 | same iteration setting |
| scrypt | N = 32768, r = 8, p = 1 |
| Argon2id (v1.3) | 2 passes, 19 MiB, 1 lane |

The passphrase is encoded as UTF-8. The derived key length is `KeySizeBytes`, or the cipher's default key size if that is not set. Decryption needs the same KDF settings because they are not stored in the envelope.

## Other ciphers

- RSA: plain RSA (no hybrid), so input is limited to `keyBytes - overhead` (OAEP: `2 * hashLength + 2`, PKCS#1 v1.5: 11).
- XOR: repeating key over the plaintext bytes, with output in `CiphertextFormat`.
- Classical (Caesar, ROT13, ROT47, Atbash, Vigenère): text in, text out. ASCII letters are transformed and everything else passes through.
