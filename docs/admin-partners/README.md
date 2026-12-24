# Admin: Field Partners list, Add Field Partner, profile pictures

Nothing here is applied to any database. `01-konnet-admin-partners.sql` is metadata only (PlatformDB draft, idempotent, one transaction, stops if the pages hold something unexpected); `02-revert.sql` undoes it: it puts back what main had (the GetAll list; for the add page paste the BEFORE values that 01 prints), and stops rather than blank a page. **No schema change**: `FieldPartner.ProfilePhoto` already exists.

## API (this PR)
| Endpoint | Who | What |
|---|---|---|
| `POST api/product/fieldpartner/add` | Admin | Name, mobile and city are required; email, PIN, address, vehicle type and a profile photo are optional. The partner is saved Approved. Returns the record and `missingFields` (what the partner still has to give). Same mobile (last 10 digits) twice, a bad number or a photo the Admin didn't upload gives 400. |
| `GET api/product/fieldpartner/list` | Admin | Every partner: id, fullName, mobileNumber, city, vehicleType, approvalStatus, profilePhoto (file id). No documents, no bank details. (`GetAll` still returns whole records to any signed-in user; not changed here.) |
| `GET api/product/profile/me` | any | `{displayName, photoFileId}` for the app header; a field partner has both, anyone else gets nulls (the app shows initials). |
| `GET api/product/files/{id}` | | New: a partner can open the picture saved as their own `ProfilePhoto`. Licences, Aadhaar, PAN and RC book keep the uploader-or-Admin rule. |

## How a partner added by Admin signs in later (no change to sign-in)
1. The Admin types the number; it is stored as digits only (`+91 98765 43210` becomes `919876543210`).
2. The partner opens the app, enters the same number and the OTP, and picks "Field Partner" (a self-registration role today). Sign-in creates their user as for any new number.
3. Every "mine" lookup already compares the last 10 digits. `GET/PATCH fieldpartner/me` compared the whole string; it now compares the last 10 digits too, so a number added as `9876543210` is found when the token says `919876543210`. The partner lands on their Approved record, with the profile completed by the screens that already exist (`missingFields`).
Limits: the Admin is not asked for, and cannot see in the list, any document. If the partner signs up with a different number they get a new, Pending record; the Admin's record stays.

## Run order (dev, after Arul's yes)
Deploy the Product API of this PR, then `01-konnet-admin-partners.sql`, then publish Konnet (Studio). The web PR must be live for the Add Field Partner button and the pictures.
